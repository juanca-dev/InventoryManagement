using System.ComponentModel.DataAnnotations;

namespace InventoryDB.DTOs
{
    public class CustomerCreateDto
    {
        [Required, MaxLength(150)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(30)]
        public string? Phone { get; set; }
    }

    public class CustomerDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public decimal Balance { get; set; }
        public bool IsActive { get; set; }
    }

    public class CustomerPaymentCreateDto
    {
        [Range(0.01, double.MaxValue, ErrorMessage = "El monto debe ser mayor a 0")]
        public decimal Amount { get; set; }

        [MaxLength(300)]
        public string? Note { get; set; }
    }

    public class CustomerTransactionDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty; // "Charge" | "Payment"
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public int? MovementId { get; set; }
        public string? Note { get; set; }
    }
}
