using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryDB.Entities
{
    public class MovementDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MovementId { get; set; }
        [ForeignKey(nameof(MovementId))]
        public Movement? Movement { get; set; }

        // Nullable: null for custom one-off POS service lines (e.g. Personalized Details).
        public int? ProductId { get; set; }
        [ForeignKey(nameof(ProductId))]
        public Product? Product { get; set; }

        [MaxLength(200)]
        public string? Description { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a 0")]
        public int Quantity { get; set; }

        // Snapshot of the product's price at the moment of the transaction.
        // Only populated for POS sales (SalesController); null for plain Entry/Exit movements.
        // Keeps historical tickets accurate even if the product's price changes later.
        [Column(TypeName = "decimal(10,2)")]
        public decimal? UnitPrice { get; set; }

        // Snapshot of Product.CostPrice at sale time so daily profit margin stays accurate.
        [Column(TypeName = "decimal(10,2)")]
        public decimal? UnitCost { get; set; }
    }
}
