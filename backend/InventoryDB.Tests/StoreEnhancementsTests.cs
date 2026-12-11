using InventoryDB.Controllers;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventoryDB.Tests;

public class StoreEnhancementsTests
{
    [Fact]
    public async Task DailySummary_ComputesPaymentBreakdownNetCashVoidedAndMargin()
    {
        using var scope = new SqliteTestScope();
        var product = new Product
        {
            Code = "P100",
            Name = "Café",
            MinimumStock = 2,
            CurrentStock = 20,
            Price = 15.00m,
            CostPrice = 9.00m,
            IsActive = true
        };
        scope.Context.Products.Add(product);
        await scope.Context.SaveChangesAsync();

        var controller = new SalesController(scope.Context)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("admin-1", "Juan Admin", "Admin")
        };

        // Venta 1: 2 unidades = S/ 30.00 (costo S/ 18.00) -> Yape S/ 10 + Efectivo S/ 50 (vuelto S/ 30 => Efectivo neto S/ 20)
        var s1 = await controller.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = product.Id, Quantity = 2 }],
            Payments =
            [
                new() { Method = "Yape", Amount = 10.00m },
                new() { Method = "Efectivo", Amount = 50.00m }
            ]
        });
        Assert.IsType<OkObjectResult>(s1.Result);

        // Venta 2 (anulada): 1 unidad = S/ 15.00
        var s2 = await controller.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = product.Id, Quantity = 1 }],
            Payments = [new() { Method = "Efectivo", Amount = 15.00m }]
        });
        var s2Receipt = Assert.IsType<SaleReceiptDto>(Assert.IsType<OkObjectResult>(s2.Result).Value);
        await controller.VoidSale(s2Receipt.MovementId, new SaleVoidDto { Reason = "Cliente cambió de opinión" });

        var summary = Assert.IsType<DailySummaryDto>(
            Assert.IsType<OkObjectResult>((await controller.GetDailySummary()).Result).Value);

        Assert.Equal(1, summary.TicketCount);
        Assert.Equal(30.00m, summary.TotalSales);
        Assert.Equal(20.00m, summary.ExpectedCash);
        Assert.Equal(30.00m, summary.TotalChange);
        Assert.Equal(1, summary.VoidedTicketCount);
        Assert.Equal(15.00m, summary.VoidedTotal);
        Assert.True(summary.HasCostData);
        Assert.Equal(18.00m, summary.EstimatedCost);
        Assert.Equal(12.00m, summary.EstimatedProfit);
        Assert.Contains(summary.PaymentBreakdown, p => p.Method == "Efectivo" && p.Amount == 20.00m);
        Assert.Contains(summary.PaymentBreakdown, p => p.Method == "Yape" && p.Amount == 10.00m);
    }

    [Fact]
    public async Task CreateSale_CustomLine_WorksWithoutProductAndExcludedFromTopProducts()
    {
        using var scope = new SqliteTestScope();
        var user = new ApplicationUser { Id = "cashier-1", UserName = "ana@tienda.com", Email = "ana@tienda.com", FullName = "Ana Cajera" };
        scope.Context.Users.Add(user);
        await scope.Context.SaveChangesAsync();

        var controller = new SalesController(scope.Context)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("cashier-1", "Ana Cajera", "Operator")
        };

        var createResult = await controller.CreateSale(new SaleCreateDto
        {
            Items = [new() { CustomDescription = "Detalle: Cumpleaños — Luis", CustomUnitPrice = 45.00m, Quantity = 1 }],
            Payments = [new() { Method = "Plin", Amount = 45.00m }]
        });

        var receipt = Assert.IsType<SaleReceiptDto>(Assert.IsType<OkObjectResult>(createResult.Result).Value);
        Assert.Equal(45.00m, receipt.Total);
        Assert.Equal("PERSONALIZADO", receipt.Items[0].ProductCode);
        Assert.Equal("Detalle: Cumpleaños — Luis", receipt.Items[0].ProductName);

        // Reimpresión resuelve el cajero real y mantiene la línea personalizada
        var reprinted = Assert.IsType<SaleReceiptDto>(
            Assert.IsType<OkObjectResult>((await controller.GetReceipt(receipt.MovementId)).Result).Value);
        Assert.Equal("Ana Cajera", reprinted.Cajero);
        Assert.Equal("PERSONALIZADO", reprinted.Items[0].ProductCode);
        Assert.Equal("Detalle: Cumpleaños — Luis", reprinted.Items[0].ProductName);

        // GetTopProducts excluye líneas con ProductId == null
        var topProducts = Assert.IsType<List<ProductSalesReportDto>>(
            Assert.IsType<OkObjectResult>((await controller.GetTopProducts()).Result).Value);
        Assert.Empty(topProducts);
    }

    [Fact]
    public async Task CustomerStatementPdf_AndMovementPdf_GenerateValidPdfBytes()
    {
        using var scope = new SqliteTestScope();
        var customer = new Customer { FullName = "Rosa Pérez", Phone = "987654321", Balance = 25.00m, IsActive = true };
        var product = new Product { Code = "P200", Name = "Galleta", MinimumStock = 1, CurrentStock = 10, Price = 5.00m, IsActive = true };
        scope.Context.Customers.Add(customer);
        scope.Context.Products.Add(product);
        await scope.Context.SaveChangesAsync();

        var salesController = new SalesController(scope.Context)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("admin-1", "Juan Admin", "Admin")
        };
        var saleRes = await salesController.CreateSale(new SaleCreateDto
        {
            Items = [new() { ProductId = product.Id, Quantity = 5 }],
            Payments = [new() { Method = "Fiado", Amount = 25.00m, CustomerId = customer.Id }]
        });
        var receipt = Assert.IsType<SaleReceiptDto>(Assert.IsType<OkObjectResult>(saleRes.Result).Value);

        var customersController = new CustomersController(scope.Context)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("admin-1", "Juan Admin", "Admin")
        };
        var stmtFile = Assert.IsType<FileContentResult>(await customersController.ExportStatementPdf(customer.Id));
        Assert.Equal("application/pdf", stmtFile.ContentType);
        Assert.True(stmtFile.FileContents.Length > 100);
        // Header PDF comienza con "%PDF"
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(stmtFile.FileContents, 0, 4));

        var reportsController = new ReportsController(scope.Context)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("admin-1", "Juan Admin", "Admin")
        };
        var movPdf = Assert.IsType<FileContentResult>(await reportsController.ExportMovementPdf(receipt.MovementId));
        Assert.Equal("application/pdf", movPdf.ContentType);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(movPdf.FileContents, 0, 4));
    }

    [Fact]
    public async Task GetUpcomingOrders_ReturnsOnlyPendingOrInProgressDueSoon()
    {
        using var scope = new SqliteTestScope();
        scope.Context.CustomOrders.AddRange(
            new CustomOrder { CustomerName = "Hoy", CustomerPhone = "999111222", Occasion = "Cumpleaños", Status = CustomOrderStatus.Pending, DueDate = DateTime.UtcNow.AddHours(4) },
            new CustomOrder { CustomerName = "Entregado", CustomerPhone = "999111223", Occasion = "Aniversario", Status = CustomOrderStatus.Delivered, DueDate = DateTime.UtcNow.AddHours(2) },
            new CustomOrder { CustomerName = "Lejano", CustomerPhone = "999111224", Occasion = "Otro", Status = CustomOrderStatus.Pending, DueDate = DateTime.UtcNow.AddDays(10) }
        );
        await scope.Context.SaveChangesAsync();

        var controller = new CatalogController(scope.Context, null!)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("admin-1", "Juan Admin", "Admin")
        };

        var upcoming = Assert.IsType<List<CustomOrderDto>>(
            Assert.IsType<OkObjectResult>((await controller.GetUpcomingOrders(2)).Result).Value);

        var only = Assert.Single(upcoming);
        Assert.Equal("Hoy", only.CustomerName);
    }
}
