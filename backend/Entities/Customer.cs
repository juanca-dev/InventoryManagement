using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryDB.Entities
{
    // A trusted customer who can buy "al fiado" (on credit). Balance is the running
    // total they currently owe — increased by CustomerTransaction.Type == Charge
    // (a fiado sale) and decreased by Type == Payment (an abono).
    public class Customer
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(30)]
        public string? Phone { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Balance { get; set; } = 0;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public bool IsActive { get; set; } = true;

        public ICollection<CustomerTransaction> Transactions { get; set; } = new List<CustomerTransaction>();
    }
}
