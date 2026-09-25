using System.ComponentModel.DataAnnotations;

namespace InventoryDB.DTOs
{
    public class LoginDto
    {
        [Required] public string Email { get; set; } = string.Empty;
        [Required] public string Password { get; set; } = string.Empty;
    }

    public class LoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string FullName { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
    }
    // RegisterDto lived here before — user creation now goes through UsersController
    // (Admin-only, requires login), not an anonymous endpoint.
}
