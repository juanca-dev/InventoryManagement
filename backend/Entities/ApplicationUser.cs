using Microsoft.AspNetCore.Identity;

namespace InventoryDB.Entities
{
    // Extends IdentityUser; roles "Admin" and "Operator" are seeded separately
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
    }
}
