using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryDB.Entities
{
    public enum CustomOrderStatus
    {
        Pending = 0,
        InProgress = 1,
        Ready = 2,
        Delivered = 3,
        Cancelled = 4
    }

    // A customer's request for a personalized gift box ("detalle personalizado"),
    // submitted through the public catalog page. Tracked separately from
    // Product/Movement on purpose — it's a custom service, not a stocked item,
    // and its price is set later by staff once they quote the client (varies by
    // what's included), not looked up from an inventory price.
    public class CustomOrder
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string CustomerName { get; set; } = string.Empty;

        [Required, MaxLength(30)]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Occasion { get; set; } = string.Empty; // "Cumpleaños", "Día del Niño", "Aniversario", ...

        [MaxLength(1000)]
        public string? Message { get; set; } // what the customer wants written/personalized

        public string? PhotoPath { get; set; } // filename under Uploads/orders/ (see UploadsController note)

        [Required]
        public CustomOrderStatus Status { get; set; } = CustomOrderStatus.Pending;

        [Column(TypeName = "decimal(10,2)")]
        public decimal? Price { get; set; } // set by staff once quoted; null while pending

        public DateTime? DueDate { get; set; }

        [MaxLength(500)]
        public string? StaffNotes { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
