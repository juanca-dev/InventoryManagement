using System.ComponentModel.DataAnnotations;

namespace InventoryDB.DTOs
{
    public class GalleryItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Occasion { get; set; }
        public decimal? StartingPrice { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
    }

    // Submitted from the PUBLIC order form — no auth, so keep it to only what a
    // stranger on the internet should be able to set. Status/price/notes are staff-only.
    public class CustomOrderCreateDto
    {
        [Required, MaxLength(150)]
        public string CustomerName { get; set; } = string.Empty;

        [Required, MaxLength(30)]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Occasion { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Message { get; set; }
        // The photo travels alongside this DTO as multipart/form-data, not as a field here.
    }

    public class CustomOrderDto
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string Occasion { get; set; } = string.Empty;
        public string? Message { get; set; }
        public string? PhotoUrl { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal? Price { get; set; }
        public DateTime? DueDate { get; set; }
        public string? StaffNotes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Staff-only: moving an order through the workflow and setting its price.
    public class CustomOrderUpdateDto
    {
        [Required]
        public string Status { get; set; } = string.Empty;

        public decimal? Price { get; set; }

        public DateTime? DueDate { get; set; }

        [MaxLength(500)]
        public string? StaffNotes { get; set; }
    }
}
