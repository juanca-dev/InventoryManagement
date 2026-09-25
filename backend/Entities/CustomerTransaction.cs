using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryDB.Entities
{
    public enum CustomerTransactionType
    {
        Charge = 0,  // a fiado sale — increases the balance owed
        Payment = 1  // an abono — decreases the balance owed
    }

    public class CustomerTransaction
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer? Customer { get; set; }

        [Required]
        public CustomerTransactionType Type { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }

        [Required]
        public DateTime Date { get; set; } = DateTime.UtcNow;

        // Links back to the sale that created this charge (null for a plain payment/abono).
        public int? MovementId { get; set; }
        [ForeignKey(nameof(MovementId))]
        public Movement? Movement { get; set; }

        [MaxLength(300)]
        public string? Note { get; set; }
    }
}
