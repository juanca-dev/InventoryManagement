using System.Security.Claims;
using InventoryDB.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace InventoryDB.Tests;

// Usa SQLite en memoria (con conexión abierta por test) para soportar
// transacciones reales (BeginTransactionAsync / Commit / Rollback),
// algo que el proveedor EF Core InMemory no soporta.
public sealed class SqliteTestScope : IDisposable
{
    public SqliteConnection Connection { get; }
    public ApplicationDbContext Context { get; }

    public SqliteTestScope()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(Connection)
            .Options;

        Context = new ApplicationDbContext(options);
        Context.Database.EnsureCreated();
    }

    public ApplicationDbContext CreateNewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(Connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    public static ControllerContext BuildControllerContext(string userId, string fullName, params string[] roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, fullName)
        };
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    public void Dispose()
    {
        Context.Dispose();
        Connection.Dispose();
    }
}
