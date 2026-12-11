using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryDB.Entities
{
    // A published example shown on the public catalog page, so a potential client
    // can see the kind of personalized gift boxes the store makes before ordering.
    public class GalleryItem
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        [MaxLength(100)]
        public string? Occasion { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? StartingPrice { get; set; }

        [Required]
        public string ImagePath { get; set; } = string.Empty; // filename under Uploads/gallery/

        [Required]
        public bool IsActive { get; set; } = true; // soft "unpublish" without losing the record

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
