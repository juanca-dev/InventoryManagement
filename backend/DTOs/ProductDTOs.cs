using System.ComponentModel.DataAnnotations;
using InventoryDB.Entities;

namespace InventoryDB.DTOs
{
    public class ProductCreateDto
    {
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Range(0, int.MaxValue)]
        public int MinimumStock { get; set; }

        [Range(0, int.MaxValue)]
        public int CurrentStock { get; set; } = 0;

        [Range(0, double.MaxValue, ErrorMessage = "El precio debe ser mayor o igual a 0")]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "El costo debe ser mayor o igual a 0")]
        public decimal? CostPrice { get; set; }

        [MaxLength(50)]
        public string Category { get; set; } = "Otros";

        public DateOnly? ExpirationDate { get; set; }
    }

    public class ProductUpdateDto
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Range(0, int.MaxValue)]
        public int MinimumStock { get; set; }

        [Range(0, int.MaxValue)]
        public int CurrentStock { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "El precio debe ser mayor o igual a 0")]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "El costo debe ser mayor o igual a 0")]
        public decimal? CostPrice { get; set; }

        [MaxLength(50)]
        public string Category { get; set; } = "Otros";

        public DateOnly? ExpirationDate { get; set; }
        // Code is intentionally not editable: it's used as the unique lookup key
        // referenced by past movements/sales, so changing it could break history.
    }

    public class ProductDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int MinimumStock { get; set; }
        public int CurrentStock { get; set; }
        public decimal Price { get; set; }
        public decimal? CostPrice { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string Category { get; set; } = string.Empty;
        public DateOnly? ExpirationDate { get; set; }
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}
