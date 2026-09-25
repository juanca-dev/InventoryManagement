using System.ComponentModel.DataAnnotations;

namespace InventoryDB.DTOs
{
    public class UserListItemDto
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
        public bool IsActive { get; set; }
    }

    public class UserCreateDto
    {
        [Required, EmailAddress] public string Email { get; set; } = string.Empty;
        [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
        [Required] public string FullName { get; set; } = string.Empty;
        [Required] public string Role { get; set; } = string.Empty; // "Admin" u "Operator"
    }

    public class ResetPasswordDto
    {
        [Required, MinLength(6)] public string NewPassword { get; set; } = string.Empty;
    }
}
