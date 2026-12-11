using InventoryDB.Data;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using InventoryDB.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryDB.Controllers
{
    [ApiController]
    [Route("api/products")]
    [Authorize]
    public class ProductsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET /api/products?page=1&pageSize=10&search=&includeInactive=false&category=Abarrotes
        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductDto>>> GetProducts(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] bool includeInactive = false,
            [FromQuery] string? category = null)
        {
            if (page < 1) page = 1;
            if (pageSize is < 1 or > 100) pageSize = 10;

            var query = _context.Products.AsNoTracking().AsQueryable();

            if (!includeInactive)
                query = query.Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(category))
                query = query.Where(p => p.Category == category);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(p => p.Code.ToLower().Contains(term) || p.Name.ToLower().Contains(term));
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderBy(p => p.Code)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => ToDto(p))
                .ToListAsync();

            return Ok(new PagedResult<ProductDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            });
        }

        // GET /api/products/categories
        // Distinct category list, for building the filter dropdown in the UI.
        [HttpGet("categories")]
        public async Task<ActionResult<List<string>>> GetCategories()
        {
            var categories = await _context.Products.AsNoTracking()
                .Where(p => p.IsActive)
                .Select(p => p.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            return Ok(categories);
        }

        // GET /api/products/low-stock
        [HttpGet("low-stock")]
        public async Task<ActionResult<List<ProductDto>>> GetLowStock([FromQuery] int top = 5)
        {
            var items = await _context.Products.AsNoTracking()
                .Where(p => p.IsActive && p.CurrentStock <= p.MinimumStock)
                .OrderBy(p => p.CurrentStock)
                .Take(top)
                .Select(p => ToDto(p))
                .ToListAsync();

            return Ok(items);
        }

        // GET /api/products/expiring-soon?days=7
        // Perishables whose ExpirationDate falls within the next N days (default 7).
        // Products with no expiration date set (ExpirationDate == null) are never included.
        [HttpGet("expiring-soon")]
        public async Task<ActionResult<List<ProductDto>>> GetExpiringSoon([FromQuery] int days = 7)
        {
            var today = PeruTime.Today;
            var cutoff = today.AddDays(days);

            var items = await _context.Products.AsNoTracking()
                .Where(p => p.IsActive && p.ExpirationDate != null && p.ExpirationDate <= cutoff)
                .OrderBy(p => p.ExpirationDate)
                .Select(p => ToDto(p))
                .ToListAsync();

            return Ok(items);
        }

        // GET /api/products/search?q=xxx
        // Used by the Movement wizard and the POS scanner input — only active products.
        [HttpGet("search")]
        public async Task<ActionResult<List<ProductDto>>> Search([FromQuery] string q)
        {
            if (string.IsNullOrWhiteSpace(q)) return Ok(new List<ProductDto>());

            var term = q.Trim().ToLower();
            var items = await _context.Products.AsNoTracking()
                .Where(p => p.IsActive && (p.Code.ToLower().Contains(term) || p.Name.ToLower().Contains(term)))
                .OrderBy(p => p.Code)
                .Take(10)
                .Select(p => ToDto(p))
                .ToListAsync();

            return Ok(items);
        }

        // POST /api/products
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] ProductCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var exists = await _context.Products.AnyAsync(p => p.Code == dto.Code);
            if (exists)
                return BadRequest(new { message = $"Ya existe un producto con el código {dto.Code}" });

            var product = new Product
            {
                Code = dto.Code,
                Name = dto.Name,
                MinimumStock = dto.MinimumStock,
                CurrentStock = dto.CurrentStock,
                Price = dto.Price,
                CostPrice = dto.CostPrice,
                Category = string.IsNullOrWhiteSpace(dto.Category) ? "Otros" : dto.Category,
                ExpirationDate = dto.ExpirationDate
            };
            product.RecalculateStatus();

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProducts), new { }, ToDto(product));
        }

        // PUT /api/products/{id}
        // Edits name, minimum stock, current stock, price, category and expiration date.
        // Code stays fixed (it's the historical lookup key for past movements and sales).
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ProductDto>> UpdateProduct(int id, [FromBody] ProductUpdateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound(new { message = "Producto no encontrado." });

            var stockDiff = dto.CurrentStock - product.CurrentStock;

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                product.Name = dto.Name;
                product.MinimumStock = dto.MinimumStock;
                product.CurrentStock = dto.CurrentStock;
                product.Price = dto.Price;
                product.CostPrice = dto.CostPrice;
                product.Category = string.IsNullOrWhiteSpace(dto.Category) ? "Otros" : dto.Category;
                product.ExpirationDate = dto.ExpirationDate;
                product.RecalculateStatus();

                if (stockDiff != 0)
                {
                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
                    var movement = new Movement
                    {
                        MovementType = stockDiff > 0 ? MovementType.Entry : MovementType.Exit,
                        Date = DateTime.UtcNow,
                        Observation = "Ajuste manual",
                        CreatedByUserId = userId,
                        Details = new List<MovementDetail>
                        {
                            new()
                            {
                                ProductId = product.Id,
                                Quantity = Math.Abs(stockDiff)
                            }
                        }
                    };
                    _context.Movements.Add(movement);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(ToDto(product));
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "Otro usuario modificó este producto al mismo tiempo. Recarga e intenta nuevamente." });
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // DELETE /api/products/{id}
        // Soft delete: marks the product inactive instead of removing the row,
        // so past movements/sales that reference it keep working.
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeactivateProduct(int id)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound(new { message = "Producto no encontrado." });

            product.IsActive = false;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Producto desactivado correctamente." });
        }

        // POST /api/products/{id}/reactivate
        [HttpPost("{id}/reactivate")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ReactivateProduct(int id)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound(new { message = "Producto no encontrado." });

            product.IsActive = true;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Producto reactivado correctamente." });
        }

        private static ProductDto ToDto(Product p) => new()
        {
            Id = p.Id,
            Code = p.Code,
            Name = p.Name,
            MinimumStock = p.MinimumStock,
            CurrentStock = p.CurrentStock,
            Price = p.Price,
            CostPrice = p.CostPrice,
            Status = p.Status.ToString(),
            IsActive = p.IsActive,
            Category = p.Category,
            ExpirationDate = p.ExpirationDate
        };
    }
}
