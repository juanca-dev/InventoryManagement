using System.ComponentModel.DataAnnotations;

namespace InventoryDB.DTOs
{
    public class MovementDetailCreateDto
    {
        [Required]
        public int ProductId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a 0")]
        public int Quantity { get; set; }
    }

    public class MovementCreateDto
    {
        [Required]
        public string MovementType { get; set; } = string.Empty; // "Entry" | "Exit"

        [Required]
        public DateTime Date { get; set; }

        [MaxLength(500)]
        public string? Observation { get; set; }

        [MinLength(1, ErrorMessage = "Debe registrar al menos un producto")]
        public List<MovementDetailCreateDto> Details { get; set; } = new();
    }

    public class MovementSummaryDto
    {
        public DateOnly Date { get; set; }
        public int Entries { get; set; }
        public int Exits { get; set; }
    }

    public class InsufficientStockItem
    {
        public int ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public int Requested { get; set; }
        public int Available { get; set; }
    }
}
