using InventoryDB.DTOs;
using InventoryDB.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace InventoryDB.Controllers
{
    // Employee management, Admin-only. Replaces the temporary /api/auth/register-temp
    // endpoint — that one was reachable by anyone with no login at all, which was fine
    // for the very first setup but not safe to leave open once the store is live.
    [ApiController]
    [Route("api/users")]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UsersController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        // GET /api/users
        [HttpGet]
        public async Task<ActionResult<List<UserListItemDto>>> GetUsers()
        {
            var users = _userManager.Users.ToList();
            var result = new List<UserListItemDto>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var isLockedOut = await _userManager.IsLockedOutAsync(user);

                result.Add(new UserListItemDto
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FullName = user.FullName,
                    Roles = roles.ToList(),
                    IsActive = !isLockedOut
                });
            }

            return Ok(result.OrderBy(u => u.FullName));
        }

        // POST /api/users
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] UserCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (dto.Role != "Admin" && dto.Role != "Operator")
                return BadRequest(new { message = "Rol inválido. Use 'Admin' u 'Operator'." });

            var existing = await _userManager.FindByEmailAsync(dto.Email);
            if (existing != null)
                return BadRequest(new { message = "Ya existe un usuario con ese email." });

            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName,
                LockoutEnabled = true // required so Deactivate (lockout-based) works later
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded) return BadRequest(result.Errors);

            await _userManager.AddToRoleAsync(user, dto.Role);
            return Ok(new { message = "Usuario creado correctamente." });
        }

        // POST /api/users/{id}/reset-password
        // Admin sets a new password directly — no email flow needed for a small in-store team.
        [HttpPost("{id}/reset-password")]
        public async Task<IActionResult> ResetPassword(string id, [FromBody] ResetPasswordDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound(new { message = "Usuario no encontrado." });

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);
            if (!result.Succeeded) return BadRequest(result.Errors);

            return Ok(new { message = "Contraseña actualizada correctamente." });
        }

        // POST /api/users/{id}/deactivate
        // Uses ASP.NET Identity's built-in lockout instead of a custom flag — locks the
        // account far into the future so Login rejects it, without deleting any history.
        [HttpPost("{id}/deactivate")]
        public async Task<IActionResult> Deactivate(string id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (currentUserId == id)
                return BadRequest(new { message = "No puedes desactivar tu propia cuenta." });

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound(new { message = "Usuario no encontrado." });

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            return Ok(new { message = "Usuario desactivado correctamente." });
        }

        // POST /api/users/{id}/reactivate
        [HttpPost("{id}/reactivate")]
        public async Task<IActionResult> Reactivate(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound(new { message = "Usuario no encontrado." });

            await _userManager.SetLockoutEndDateAsync(user, null);
            return Ok(new { message = "Usuario reactivado correctamente." });
        }
    }
}
