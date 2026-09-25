using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryDB.Entities
{
    // One row per payment method used on a sale. A single sale can have several rows
    // (mixed payment: e.g. part cash, part card) — that's why this isn't just two
    // columns on Movement.
    public class SalePayment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MovementId { get; set; }
        [ForeignKey(nameof(MovementId))]
        public Movement? Movement { get; set; }

        [Required, MaxLength(30)]
        public string Method { get; set; } = string.Empty; // "Efectivo" | "Tarjeta" | "Yape" | "Plin" | ...

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }
    }
}
