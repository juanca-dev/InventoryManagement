using InventoryDB.Controllers;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventoryDB.Tests;

public class ProductsAndMovementsTests
{
    [Fact]
    public async Task UpdateProduct_WhenStockChanges_CreatesManualAdjustmentMovement()
    {
        using var scope = new SqliteTestScope();
        var product = new Product { Code = "PR100", Name = "Fideos", MinimumStock = 3, CurrentStock = 10, Price = 3.50m, IsActive = true };
        scope.Context.Products.Add(product);
        await scope.Context.SaveChangesAsync();

        var controller = new ProductsController(scope.Context)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("admin-1", "Dueño", "Admin")
        };

        // Aumenta stock de 10 -> 15 (+5 Entry)
        var resUp = await controller.UpdateProduct(product.Id, new ProductUpdateDto
        {
            Name = product.Name,
            MinimumStock = product.MinimumStock,
            CurrentStock = 15,
            Price = product.Price,
            Category = product.Category
        });
        Assert.IsType<OkObjectResult>(resUp.Result);

        // Disminuye stock de 15 -> 12 (-3 Exit)
        var resDown = await controller.UpdateProduct(product.Id, new ProductUpdateDto
        {
            Name = product.Name,
            MinimumStock = product.MinimumStock,
            CurrentStock = 12,
            Price = product.Price,
            Category = product.Category
        });
        Assert.IsType<OkObjectResult>(resDown.Result);

        // Edita solo precio sin cambiar stock => no crea movimiento adicional
        var resSame = await controller.UpdateProduct(product.Id, new ProductUpdateDto
        {
            Name = product.Name,
            MinimumStock = product.MinimumStock,
            CurrentStock = 12,
            Price = 4.00m,
            Category = product.Category
        });
        Assert.IsType<OkObjectResult>(resSame.Result);

        await using var verifyCtx = scope.CreateNewContext();
        var movements = await verifyCtx.Movements
            .Include(m => m.Details)
            .OrderBy(m => m.Id)
            .ToListAsync();

        Assert.Equal(2, movements.Count);

        Assert.Equal(MovementType.Entry, movements[0].MovementType);
        Assert.Equal("Ajuste manual", movements[0].Observation);
        Assert.Equal(5, Assert.Single(movements[0].Details).Quantity);

        Assert.Equal(MovementType.Exit, movements[1].MovementType);
        Assert.Equal("Ajuste manual", movements[1].Observation);
        Assert.Equal(3, Assert.Single(movements[1].Details).Quantity);
    }

    [Fact]
    public async Task CreateMovement_InactiveProduct_ReturnsBadRequest()
    {
        using var scope = new SqliteTestScope();
        var product = new Product { Code = "PR200", Name = "Descontinuado", MinimumStock = 1, CurrentStock = 5, Price = 10m, IsActive = false };
        scope.Context.Products.Add(product);
        await scope.Context.SaveChangesAsync();

        var controller = new MovementsController(scope.Context)
        {
            ControllerContext = SqliteTestScope.BuildControllerContext("admin-1", "Dueño", "Admin")
        };

        var result = await controller.CreateMovement(new MovementCreateDto
        {
            MovementType = "Entry",
            Date = DateTime.UtcNow,
            Observation = "Ingreso",
            Details = [new() { ProductId = product.Id, Quantity = 2 }]
        });

        Assert.IsType<BadRequestObjectResult>(result);
    }
}
