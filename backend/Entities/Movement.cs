using System.ComponentModel.DataAnnotations;

namespace InventoryDB.Entities
{
    public enum MovementType
    {
        Entry = 0,
        Exit = 1
    }

    public class Movement
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public MovementType MovementType { get; set; }

        [Required]
        public DateTime Date { get; set; } = DateTime.UtcNow;

        [MaxLength(500)]
        public string? Observation { get; set; }

        [Required, MaxLength(450)]
        public string CreatedByUserId { get; set; } = string.Empty;

        public bool IsVoided { get; set; } = false;

        public DateTime? VoidedAt { get; set; }

        [MaxLength(450)]
        public string? VoidedByUserId { get; set; }

        [MaxLength(500)]
        public string? VoidReason { get; set; }

        public ICollection<MovementDetail> Details { get; set; } = new List<MovementDetail>();
    }
}
