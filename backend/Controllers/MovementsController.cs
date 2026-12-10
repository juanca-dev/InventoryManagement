using InventoryDB.Data;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryDB.Controllers
{
    [ApiController]
    [Route("api/movements")]
    [Authorize]
    public class MovementsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public MovementsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST /api/movements
        // Registers Movement + MovementDetail and atomically adjusts Product.CurrentStock.
        [HttpPost]
        [Authorize(Roles = "Admin,Operator")]
        public async Task<IActionResult> CreateMovement([FromBody] MovementCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (!Enum.TryParse<MovementType>(dto.MovementType, true, out var movementType))
                return BadRequest(new { message = "MovementType inválido. Use 'Entry' o 'Exit'." });

            if (dto.Details == null || dto.Details.Count == 0)
                return BadRequest(new { message = "Debe registrar al menos un producto en el movimiento." });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";

            // Use an explicit transaction so Movement + Details + Stock updates commit or fail together.
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var productIds = dto.Details.Select(d => d.ProductId).Distinct().ToList();
                var products = await _context.Products
                    .Where(p => productIds.Contains(p.Id) && p.IsActive)
                    .ToDictionaryAsync(p => p.Id);

                // Validate all products exist and are active
                var missing = productIds.Where(id => !products.ContainsKey(id)).ToList();
                if (missing.Any())
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { message = "Algunos productos no existen o están inactivos.", productIds = missing });
                }

                // Validate stock for Exit movements BEFORE applying any change
                if (movementType == MovementType.Exit)
                {
                    var insufficient = new List<InsufficientStockItem>();
                    // aggregate quantities per product in case the same product appears twice in the request
                    var requestedByProduct = dto.Details
                        .GroupBy(d => d.ProductId)
                        .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

                    foreach (var (productId, requestedQty) in requestedByProduct)
                    {
                        var product = products[productId];
                        if (product.CurrentStock < requestedQty)
                        {
                            insufficient.Add(new InsufficientStockItem
                            {
                                ProductId = product.Id,
                                ProductCode = product.Code,
                                Requested = requestedQty,
                                Available = product.CurrentStock
                            });
                        }
                    }

                    if (insufficient.Any())
                    {
                        await transaction.RollbackAsync();
                        return BadRequest(new
                        {
                            message = "Stock insuficiente para uno o más productos.",
                            items = insufficient
                        });
                    }
                }

                var movement = new Movement
                {
                    MovementType = movementType,
                    Date = dto.Date,
                    Observation = dto.Observation,
                    CreatedByUserId = userId
                };
                _context.Movements.Add(movement);
                await _context.SaveChangesAsync(); // to get movement.Id

                foreach (var detailDto in dto.Details)
                {
                    var product = products[detailDto.ProductId];

                    _context.MovementDetails.Add(new MovementDetail
                    {
                        MovementId = movement.Id,
                        ProductId = product.Id,
                        Quantity = detailDto.Quantity
                    });

                    product.CurrentStock += movementType == MovementType.Entry
                        ? detailDto.Quantity
                        : -detailDto.Quantity;

                    product.RecalculateStatus();
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Movimiento registrado correctamente.", movementId = movement.Id });
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "Otro usuario modificó el stock de uno de los productos al mismo tiempo. Intenta nuevamente." });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // GET /api/movements/summary?startDate=&endDate=
        [HttpGet("summary")]
        public async Task<ActionResult<List<MovementSummaryDto>>> GetSummary(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var query = _context.Movements.AsNoTracking()
                .Where(m => !m.IsVoided)
                .AsQueryable();

            if (startDate.HasValue) query = query.Where(m => m.Date >= startDate.Value);
            if (endDate.HasValue) query = query.Where(m => m.Date <= endDate.Value);

            var raw = await query
                .GroupBy(m => new { m.Date.Date, m.MovementType })
                .Select(g => new
                {
                    Date = g.Key.Date,
                    g.Key.MovementType,
                    // sum quantities across details of movements in this group
                    Total = g.SelectMany(m => m.Details).Sum(d => d.Quantity)
                })
                .ToListAsync();

            var summary = raw
                .GroupBy(r => DateOnly.FromDateTime(r.Date))
                .Select(g => new MovementSummaryDto
                {
                    Date = g.Key,
                    Entries = g.Where(x => x.MovementType == MovementType.Entry).Sum(x => x.Total),
                    Exits = g.Where(x => x.MovementType == MovementType.Exit).Sum(x => x.Total)
                })
                .OrderBy(s => s.Date)
                .ToList();

            return Ok(summary);
        }
    }
}
