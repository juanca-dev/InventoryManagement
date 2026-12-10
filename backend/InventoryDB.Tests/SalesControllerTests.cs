using ClosedXML.Excel;
using InventoryDB.Controllers;
using InventoryDB.Data;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventoryDB.Tests;

public class SalesControllerTests
{
    private static SalesController CreateController(ApplicationDbContext context, string role = "Admin")
    {
        return new SalesController(context)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("user-1", "Juan Admin", role)
        };
    }

    [Fact]
    public async Task CreateSale_InsufficientStock_ReturnsBadRequestAndLeavesStockUnchanged()
    {
        using var scope = new SqliteTestScope();
        var product = new Product { Code = "P001", Name = "Gaseosa", MinimumStock = 2, CurrentStock = 3, Price = 5.00m, IsActive = true };
        scope.Context.Products.Add(product);
        await scope.Context.SaveChangesAsync();

        var controller = CreateController(scope.Context);
        var result = await controller.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = product.Id, Quantity = 5 }],
            Payments = [new() { Method = "Efectivo", Amount = 25.00m }]
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);

        await using var verifyCtx = scope.CreateNewContext();
        var reloaded = await verifyCtx.Products.SingleAsync(p => p.Id == product.Id);
        Assert.Equal(3, reloaded.CurrentStock);
        Assert.Empty(await verifyCtx.Movements.ToListAsync());
    }

    [Fact]
    public async Task CreateSale_InactiveProduct_ReturnsBadRequest()
    {
        using var scope = new SqliteTestScope();
        var product = new Product { Code = "P002", Name = "Producto Inactivo", MinimumStock = 1, CurrentStock = 10, Price = 8.00m, IsActive = false };
        scope.Context.Products.Add(product);
        await scope.Context.SaveChangesAsync();

        var controller = CreateController(scope.Context);
        var result = await controller.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = product.Id, Quantity = 1 }],
            Payments = [new() { Method = "Efectivo", Amount = 8.00m }]
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateSale_MixedPaymentAndChange_CalculatesChangeAndDeductsStock()
    {
        using var scope = new SqliteTestScope();
        var p1 = new Product { Code = "P010", Name = "Arroz 1kg", MinimumStock = 2, CurrentStock = 10, Price = 4.50m, IsActive = true };
        var p2 = new Product { Code = "P011", Name = "Aceite 1L", MinimumStock = 2, CurrentStock = 8, Price = 11.00m, IsActive = true };
        scope.Context.Products.AddRange(p1, p2);
        await scope.Context.SaveChangesAsync();

        // Total = 2 * 4.50 + 1 * 11.00 = 20.00
        // Pago: Yape 10.00 + Efectivo 15.00 => TotalReceived = 25.00, Vuelto = 5.00 (<= Efectivo 15.00)
        var controller = CreateController(scope.Context, "Operator");
        var result = await controller.CreateSale(new SaleCreateDto
        {
            Items =
            [
                new() { ProductId = p1.Id, Quantity = 2 },
                new() { ProductId = p2.Id, Quantity = 1 }
            ],
            Payments =
            [
                new() { Method = "Yape", Amount = 10.00m },
                new() { Method = "Efectivo", Amount = 15.00m }
            ]
        });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var receipt = Assert.IsType<SaleReceiptDto>(ok.Value);
        Assert.Equal(20.00m, receipt.Total);
        Assert.Equal(25.00m, receipt.TotalReceived);
        Assert.Equal(5.00m, receipt.Change);
        Assert.Equal(2, receipt.Payments.Count);

        await using var verifyCtx = scope.CreateNewContext();
        Assert.Equal(8, (await verifyCtx.Products.SingleAsync(p => p.Id == p1.Id)).CurrentStock);
        Assert.Equal(7, (await verifyCtx.Products.SingleAsync(p => p.Id == p2.Id)).CurrentStock);
        Assert.Equal(2, await verifyCtx.SalePayments.CountAsync(sp => sp.MovementId == receipt.MovementId));
    }

    [Fact]
    public async Task CreateSale_ChangeGreaterThanCashReceived_ReturnsBadRequest()
    {
        using var scope = new SqliteTestScope();
        var p1 = new Product { Code = "P012", Name = "Azúcar", MinimumStock = 1, CurrentStock = 10, Price = 10.00m, IsActive = true };
        scope.Context.Products.Add(p1);
        await scope.Context.SaveChangesAsync();

        // Total = 10.00; Yape 15.00 (sin efectivo) => vuelto 5.00 > efectivo 0
        var controller = CreateController(scope.Context);
        var result = await controller.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = p1.Id, Quantity = 1 }],
            Payments = [new() { Method = "Yape", Amount = 15.00m }]
        });

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateSale_Fiado_UpdatesCustomerBalanceAndAddsChargeTransaction()
    {
        using var scope = new SqliteTestScope();
        var product = new Product { Code = "P020", Name = "Leche", MinimumStock = 2, CurrentStock = 10, Price = 6.00m, IsActive = true };
        var customer = new Customer { FullName = "María Vecina", Phone = "999888777", Balance = 10.00m, IsActive = true };
        scope.Context.Products.Add(product);
        scope.Context.Customers.Add(customer);
        await scope.Context.SaveChangesAsync();

        var controller = CreateController(scope.Context);
        var result = await controller.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = product.Id, Quantity = 3 }], // S/ 18.00
            Payments =
            [
                new() { Method = "Efectivo", Amount = 8.00m },
                new() { Method = "Fiado", Amount = 10.00m, CustomerId = customer.Id }
            ]
        });

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var receipt = Assert.IsType<SaleReceiptDto>(ok.Value);

        await using var verifyCtx = scope.CreateNewContext();
        var updatedCustomer = await verifyCtx.Customers.SingleAsync(c => c.Id == customer.Id);
        Assert.Equal(20.00m, updatedCustomer.Balance);

        var charge = await verifyCtx.CustomerTransactions.SingleAsync(t => t.CustomerId == customer.Id);
        Assert.Equal(CustomerTransactionType.Charge, charge.Type);
        Assert.Equal(10.00m, charge.Amount);
        Assert.Equal(receipt.MovementId, charge.MovementId);
    }

    [Fact]
    public async Task VoidSale_RestoresStockRevertsFiadoKeepsPaymentsAndExcludesFromReports()
    {
        using var scope = new SqliteTestScope();
        var product = new Product { Code = "P030", Name = "Detergente", MinimumStock = 2, CurrentStock = 10, Price = 12.00m, IsActive = true };
        var customer = new Customer { FullName = "Carlos Cliente", Balance = 5.00m, IsActive = true };
        scope.Context.Products.Add(product);
        scope.Context.Customers.Add(customer);
        await scope.Context.SaveChangesAsync();

        var salesController = CreateController(scope.Context, "Admin");

        // Crear venta de 2 unidades (S/ 24.00): S/ 10 Efectivo + S/ 14 Fiado
        var createResult = await salesController.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = product.Id, Quantity = 2 }],
            Payments =
            [
                new() { Method = "Efectivo", Amount = 10.00m },
                new() { Method = "Fiado", Amount = 14.00m, CustomerId = customer.Id }
            ]
        });
        var receipt = Assert.IsType<SaleReceiptDto>(Assert.IsType<OkObjectResult>(createResult.Result).Value);

        // Anular la venta
        var voidResult = await salesController.VoidSale(receipt.MovementId, new SaleVoidDto { Reason = "Error en cobro" });
        Assert.IsType<OkObjectResult>(voidResult);

        // No debe permitir anular dos veces
        var secondVoid = await salesController.VoidSale(receipt.MovementId, new SaleVoidDto { Reason = "Otro motivo" });
        Assert.IsType<BadRequestObjectResult>(secondVoid);

        await using var verifyCtx = scope.CreateNewContext();

        // 1) Stock devuelto a 10
        var reloadedProduct = await verifyCtx.Products.SingleAsync(p => p.Id == product.Id);
        Assert.Equal(10, reloadedProduct.CurrentStock);

        // 2) Saldo de fiado revertido al valor original (5.00) y transacción de reversión registrada
        var reloadedCustomer = await verifyCtx.Customers.SingleAsync(c => c.Id == customer.Id);
        Assert.Equal(5.00m, reloadedCustomer.Balance);
        var txs = await verifyCtx.CustomerTransactions.Where(t => t.CustomerId == customer.Id).ToListAsync();
        Assert.Equal(2, txs.Count);
        Assert.Contains(txs, t => t.Type == CustomerTransactionType.Charge && t.Amount == 14.00m);
        Assert.Contains(txs, t => t.Type == CustomerTransactionType.Payment && t.Amount == 14.00m && t.MovementId == receipt.MovementId);

        // 3) SalePayments conservados para auditoría
        var payments = await verifyCtx.SalePayments.Where(sp => sp.MovementId == receipt.MovementId).ToListAsync();
        Assert.Equal(2, payments.Count);

        // 4) Excluida de historial, cierre diario, top productos y Excel
        var verifySales = CreateController(verifyCtx, "Admin");

        var history = Assert.IsType<PagedResult<SaleHistoryItemDto>>(
            Assert.IsType<OkObjectResult>((await verifySales.GetHistory()).Result).Value);
        Assert.Empty(history.Items);

        var summary = Assert.IsType<DailySummaryDto>(
            Assert.IsType<OkObjectResult>((await verifySales.GetDailySummary()).Result).Value);
        Assert.Equal(0, summary.TicketCount);
        Assert.Equal(0m, summary.TotalSales);

        var topProducts = Assert.IsType<List<ProductSalesReportDto>>(
            Assert.IsType<OkObjectResult>((await verifySales.GetTopProducts()).Result).Value);
        Assert.Empty(topProducts);

        var reportsController = new ReportsController(verifyCtx)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("user-1", "Juan Admin", "Admin")
        };
        var excelFile = Assert.IsType<FileContentResult>(await reportsController.ExportSalesExcel(null, null));
        using var wb = new XLWorkbook(new MemoryStream(excelFile.FileContents));
        var ws = wb.Worksheet("Historial de Ventas");
        // Fila 1 = encabezados, Fila 2 = fila TOTAL (sin filas de datos porque la venta está anulada)
        Assert.Equal("TOTAL:", ws.Cell(2, 4).GetString());
        Assert.Equal(0d, ws.Cell(2, 5).GetDouble());

        // 5) Ticket reimpreso muestra la anulación
        var reprinted = Assert.IsType<SaleReceiptDto>(
            Assert.IsType<OkObjectResult>((await verifySales.GetReceipt(receipt.MovementId)).Result).Value);
        Assert.True(reprinted.IsVoided);
        Assert.NotNull(reprinted.VoidedAt);
        Assert.Equal("Error en cobro", reprinted.VoidReason);
    }

    [Fact]
    public async Task VoidSale_EmptyReason_ReturnsBadRequest()
    {
        using var scope = new SqliteTestScope();
        var controller = CreateController(scope.Context, "Admin");

        var result = await controller.VoidSale(1, new SaleVoidDto { Reason = "   " });
        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task DailyCutoff_UtcMinus5_SaleAfter1900PeruCountsInLocalDay()
    {
        using var scope = new SqliteTestScope();
        var product = new Product { Code = "P040", Name = "Galleta", MinimumStock = 1, CurrentStock = 50, Price = 2.50m, IsActive = true };
        scope.Context.Products.Add(product);
        await scope.Context.SaveChangesAsync();

        // Venta 1: 2026-08-09 20:30 hora Perú = 2026-08-10 01:30 UTC (debe caer en 2026-08-09)
        var saleNight = new Movement
        {
            MovementType = MovementType.Exit,
            Date = new DateTime(2026, 8, 10, 1, 30, 0, DateTimeKind.Utc),
            Observation = "Venta mostrador (POS)",
            CreatedByUserId = "user-1",
            Details = [new MovementDetail { ProductId = product.Id, Quantity = 4, UnitPrice = 2.50m }] // S/ 10.00
        };

        // Venta 2: 2026-08-10 00:00 hora Perú = 2026-08-10 05:00 UTC (debe caer en 2026-08-10)
        var saleNextDay = new Movement
        {
            MovementType = MovementType.Exit,
            Date = new DateTime(2026, 8, 10, 5, 0, 0, DateTimeKind.Utc),
            Observation = "Venta mostrador (POS)",
            CreatedByUserId = "user-1",
            Details = [new MovementDetail { ProductId = product.Id, Quantity = 2, UnitPrice = 2.50m }] // S/ 5.00
        };

        scope.Context.Movements.AddRange(saleNight, saleNextDay);
        await scope.Context.SaveChangesAsync();

        var controller = CreateController(scope.Context);

        var summaryAug9 = Assert.IsType<DailySummaryDto>(
            Assert.IsType<OkObjectResult>((await controller.GetDailySummary(new DateOnly(2026, 8, 9))).Result).Value);
        Assert.Equal(1, summaryAug9.TicketCount);
        Assert.Equal(10.00m, summaryAug9.TotalSales);

        var historyAug9 = Assert.IsType<PagedResult<SaleHistoryItemDto>>(
            Assert.IsType<OkObjectResult>((await controller.GetHistory(new DateOnly(2026, 8, 9))).Result).Value);
        Assert.Single(historyAug9.Items);
        Assert.Equal(saleNight.Id, historyAug9.Items[0].MovementId);

        var summaryAug10 = Assert.IsType<DailySummaryDto>(
            Assert.IsType<OkObjectResult>((await controller.GetDailySummary(new DateOnly(2026, 8, 10))).Result).Value);
        Assert.Equal(1, summaryAug10.TicketCount);
        Assert.Equal(5.00m, summaryAug10.TotalSales);
    }

    [Fact]
    public async Task CreateSale_ConcurrencyConflict_Returns409Conflict()
    {
        using var scope = new SqliteTestScope();
        var product = new Product { Code = "P050", Name = "Yogurt", MinimumStock = 1, CurrentStock = 5, Price = 7.00m, IsActive = true };
        scope.Context.Products.Add(product);
        await scope.Context.SaveChangesAsync();

        // Usamos un DbContext que lanza DbUpdateConcurrencyException al persistir cambios de producto
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(scope.Connection)
            .Options;
        await using var conflictCtx = new ConcurrencyThrowingDbContext(options);

        var controller = CreateController(conflictCtx);
        var result = await controller.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = product.Id, Quantity = 1 }],
            Payments = [new() { Method = "Efectivo", Amount = 7.00m }]
        });

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(409, conflict.StatusCode);

        // Confirmar que la transacción hizo rollback y no dejó Movement huérfano
        await using var verifyCtx = scope.CreateNewContext();
        Assert.Empty(await verifyCtx.Movements.ToListAsync());
    }

    private sealed class ConcurrencyThrowingDbContext : ApplicationDbContext
    {
        private int _saveCount;

        public ConcurrencyThrowingDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            _saveCount++;
            // El primer SaveChanges inserta el Movement; el segundo actualiza el stock de Product y dispara el conflicto.
            if (_saveCount == 2)
                throw new DbUpdateConcurrencyException("Simulated concurrency conflict");
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
