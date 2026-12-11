using InventoryDB.Data;
using InventoryDB.DTOs;
using InventoryDB.Entities;
using InventoryDB.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryDB.Controllers
{
    // Mixed public/staff controller — deliberately NOT [Authorize] at the class level
    // like the rest of the app's controllers, since the gallery and order form need
    // to work for anonymous visitors. Each staff-only action carries its own
    // [Authorize(Roles = ...)] instead.
    [ApiController]
    [Route("api/catalog")]
    public class CatalogController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxImageBytes = 5 * 1024 * 1024; // 5 MB

        public CatalogController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ============ PUBLIC ============

        // GET /api/catalog/gallery — no login required. Feeds the public catalog page.
        [HttpGet("gallery")]
        public async Task<ActionResult<List<GalleryItemDto>>> GetGallery()
        {
            var items = await _context.GalleryItems.AsNoTracking()
                .Where(g => g.IsActive)
                .OrderByDescending(g => g.CreatedAt)
                .Select(g => new GalleryItemDto
                {
                    Id = g.Id,
                    Title = g.Title,
                    Description = g.Description,
                    Occasion = g.Occasion,
                    StartingPrice = g.StartingPrice,
                    ImageUrl = "/uploads/gallery/" + g.ImagePath
                })
                .ToListAsync();

            return Ok(items);
        }

        // POST /api/catalog/orders — no login required. The public order form submits here.
        [HttpPost("orders")]
        [RequestSizeLimit(6_000_000)]
        public async Task<IActionResult> CreateOrder([FromForm] CustomOrderCreateDto dto, IFormFile? photo)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            string? photoFileName = null;
            if (photo != null)
            {
                photoFileName = SaveUploadedImage(photo, "orders");
                if (photoFileName == null)
                    return BadRequest(new { message = "La foto debe ser JPG, PNG o WEBP y pesar menos de 5MB." });
            }

            var order = new CustomOrder
            {
                CustomerName = dto.CustomerName,
                CustomerPhone = dto.CustomerPhone,
                Occasion = dto.Occasion,
                Message = dto.Message,
                PhotoPath = photoFileName,
                Status = CustomOrderStatus.Pending
            };

            _context.CustomOrders.Add(order);
            await _context.SaveChangesAsync();

            return Ok(new { message = "¡Pedido recibido! Nos pondremos en contacto contigo pronto.", orderId = order.Id });
        }

        // ============ STAFF ONLY ============

        // GET /api/catalog/orders?status=Pending — internal order-management screen.
        [HttpGet("orders")]
        [Authorize(Roles = "Admin,Operator")]
        public async Task<ActionResult<List<CustomOrderDto>>> GetOrders([FromQuery] string? status = null)
        {
            var query = _context.CustomOrders.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CustomOrderStatus>(status, true, out var parsedStatus))
                query = query.Where(o => o.Status == parsedStatus);

            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return Ok(orders.Select(ToDto).ToList());
        }

        // GET /api/catalog/orders/upcoming?days=2 — Dashboard alert for orders due soon (or overdue).
        [HttpGet("orders/upcoming")]
        [Authorize(Roles = "Admin,Operator")]
        public async Task<ActionResult<List<CustomOrderDto>>> GetUpcomingOrders([FromQuery] int days = 2)
        {
            if (days is < 0 or > 30) days = 2;

            var endLocalDate = PeruTime.Today.AddDays(days);
            var (_, cutoffUtc) = PeruTime.ToUtcRange(endLocalDate);

            var orders = await _context.CustomOrders.AsNoTracking()
                .Where(o => o.DueDate != null
                            && o.Status != CustomOrderStatus.Delivered
                            && o.Status != CustomOrderStatus.Cancelled
                            && o.DueDate < cutoffUtc)
                .OrderBy(o => o.DueDate)
                .ToListAsync();

            return Ok(orders.Select(ToDto).ToList());
        }

        // PUT /api/catalog/orders/{id} — move through the workflow, set the quoted price.
        [HttpPut("orders/{id}")]
        [Authorize(Roles = "Admin,Operator")]
        public async Task<ActionResult<CustomOrderDto>> UpdateOrder(int id, [FromBody] CustomOrderUpdateDto dto)
        {
            var order = await _context.CustomOrders.FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound(new { message = "Pedido no encontrado." });

            if (!Enum.TryParse<CustomOrderStatus>(dto.Status, true, out var status))
                return BadRequest(new { message = "Estado inválido." });

            order.Status = status;
            order.Price = dto.Price;
            order.DueDate = dto.DueDate;
            order.StaffNotes = dto.StaffNotes;

            await _context.SaveChangesAsync();
            return Ok(ToDto(order));
        }

        // POST /api/catalog/gallery — Admin adds a new published example.
        [HttpPost("gallery")]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(6_000_000)]
        public async Task<ActionResult<GalleryItemDto>> AddGalleryItem(
            [FromForm] string title,
            [FromForm] string? description,
            [FromForm] string? occasion,
            [FromForm] decimal? startingPrice,
            IFormFile photo)
        {
            var savedName = SaveUploadedImage(photo, "gallery");
            if (savedName == null)
                return BadRequest(new { message = "La foto debe ser JPG, PNG o WEBP y pesar menos de 5MB." });

            var item = new GalleryItem
            {
                Title = title,
                Description = description,
                Occasion = string.IsNullOrWhiteSpace(occasion) ? null : occasion.Trim(),
                StartingPrice = startingPrice,
                ImagePath = savedName
            };
            _context.GalleryItems.Add(item);
            await _context.SaveChangesAsync();

            return Ok(new GalleryItemDto
            {
                Id = item.Id,
                Title = item.Title,
                Description = item.Description,
                Occasion = item.Occasion,
                StartingPrice = item.StartingPrice,
                ImageUrl = "/uploads/gallery/" + item.ImagePath
            });
        }

        // DELETE /api/catalog/gallery/{id} — soft delete (unpublish), keeps the record.
        [HttpDelete("gallery/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeactivateGalleryItem(int id)
        {
            var item = await _context.GalleryItems.FirstOrDefaultAsync(g => g.Id == id);
            if (item == null) return NotFound(new { message = "Ejemplo no encontrado." });

            item.IsActive = false;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Ejemplo quitado del catálogo." });
        }

        // ============ helpers ============

        // Saved OUTSIDE wwwroot on purpose — see Program.cs: a future `dotnet publish`
        // only overwrites the app's own output folder, so keeping uploads in a
        // separate "Uploads/" folder next to it means customer photos survive
        // every redeploy without needing a special backup step.
        private string? SaveUploadedImage(IFormFile file, string subfolder)
        {
            if (file == null || file.Length == 0 || file.Length > MaxImageBytes) return null;

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(ext)) return null;

            // GUID filename: avoids collisions and blocks any path-traversal trick
            // hidden in the original uploaded filename.
            var fileName = $"{Guid.NewGuid()}{ext}";
            var folder = Path.Combine(_env.ContentRootPath, "Uploads", subfolder);
            Directory.CreateDirectory(folder);

            var fullPath = Path.Combine(folder, fileName);
            using var stream = new FileStream(fullPath, FileMode.Create);
            file.CopyTo(stream);

            return fileName;
        }

        private static CustomOrderDto ToDto(CustomOrder o) => new()
        {
            Id = o.Id,
            CustomerName = o.CustomerName,
            CustomerPhone = o.CustomerPhone,
            Occasion = o.Occasion,
            Message = o.Message,
            PhotoUrl = o.PhotoPath != null ? "/uploads/orders/" + o.PhotoPath : null,
            Status = o.Status.ToString(),
            Price = o.Price,
            DueDate = o.DueDate,
            StaffNotes = o.StaffNotes,
            CreatedAt = o.CreatedAt
        };
    }
}
