using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryDB.Entities
{
    public enum ProductStatus
    {
        Available = 0,
        OutOfStock = 1
    }

    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty; // e.g. PR0001

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public int MinimumStock { get; set; }

        [Required]
        public int CurrentStock { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? CostPrice { get; set; }

        [Required]
        public ProductStatus Status { get; set; } = ProductStatus.OutOfStock;

        [Required]
        public bool IsActive { get; set; } = true;

        [Required, MaxLength(50)]
        public string Category { get; set; } = "Otros";

        // Nullable: not every product is perishable. Tracks the current batch's
        // nearest expiration — for a small store managing stock casually, one date
        // per product is enough (doesn't track multiple batches/lots separately).
        public DateOnly? ExpirationDate { get; set; }

        [Timestamp]
        public byte[]? RowVersion { get; set; } // optimistic concurrency

        public ICollection<MovementDetail> MovementDetails { get; set; } = new List<MovementDetail>();

        public void RecalculateStatus()
        {
            // Available only when stock is above the minimum threshold; otherwise flagged Out of stock
            Status = CurrentStock <= 0 || CurrentStock <= MinimumStock
                ? ProductStatus.OutOfStock
                : ProductStatus.Available;
        }
    }
}
