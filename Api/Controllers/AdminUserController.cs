using System.Security.Claims;
using Api.DAL;
using Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AdminUserController : ControllerBase
    {
        private readonly VesselDbContext _context;

        public AdminUserController(VesselDbContext context)
        {
            _context = context;
        }

        // System-admin gate used by every endpoint in this controller
        private async Task<bool> IsCallerAdmin()
        {
            var zitadelId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var caller = await _context.Users.FirstOrDefaultAsync(u => u.ZitadelId == zitadelId);
            return caller != null && caller.IsAdmin;
        }

        // GET: api/AdminUser/GetAll
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAllUsers()
        {
            if (!await IsCallerAdmin()) return StatusCode(403, "Access Denied. Admins only.");

            var users = await _context.Users
                .Include(u => u.CompanyUsers)
                .Select(u => new
                {
                    u.Id,
                    u.ZitadelId,
                    u.Name,
                    u.IsAdmin,
                    // Return assigned companies with role so the UI can display and change them
                    AssignedCompanies = u.CompanyUsers.Select(cu => new
                    {
                        companyId = cu.CompanyId,
                        role = cu.Role.ToString()
                    }).ToList()
                })
                .ToListAsync();

            return Ok(users);
        }

        // POST: api/AdminUser/{userId}/assign-company/{companyId}
        // New users are assigned as Spectator (role = 0) by default
        [HttpPost("{userId}/assign-company/{companyId}")]
        public async Task<IActionResult> AssignCompany(int userId, int companyId)
        {
            if (!await IsCallerAdmin()) return StatusCode(403, "Access Denied.");

            var exists = await _context.CompanyUsers.AnyAsync(cu => cu.UserId == userId && cu.CompanyId == companyId);
            if (!exists)
            {
                _context.CompanyUsers.Add(new CompanyUser
                {
                    UserId = userId,
                    CompanyId = companyId,
                    Role = CompanyRole.Spectator   // Explicit: new users start as read-only
                });
                await _context.SaveChangesAsync();
            }
            return Ok();
        }

        // DELETE: api/AdminUser/{userId}/remove-company/{companyId}
        [HttpDelete("{userId:int}/remove-company/{companyId:int}")]
        public async Task<IActionResult> RemoveCompany(int userId, int companyId)
        {
            if (!await IsCallerAdmin()) return StatusCode(403, "Access Denied.");

            var link = await _context.CompanyUsers.FirstOrDefaultAsync(c => c.UserId == userId && c.CompanyId == companyId);
            if (link != null)
            {
                _context.CompanyUsers.Remove(link);
                await _context.SaveChangesAsync();
            }
            return Ok();
        }

        // PUT: api/AdminUser/{userId}/toggle-admin
        [HttpPut("{userId}/toggle-admin")]
        public async Task<IActionResult> ToggleAdmin(int userId)
        {
            var zitadelId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var caller = await _context.Users.FirstOrDefaultAsync(u => u.ZitadelId == zitadelId);

            if (caller == null || !caller.IsAdmin)
                return StatusCode(403, "Access Denied. Admins only.");

            // Self-lockout protection
            if (caller.Id == userId)
                return BadRequest("Safety Protocol: You cannot revoke your own admin privileges.");

            var targetUser = await _context.Users.FindAsync(userId);
            if (targetUser == null) return NotFound("User not found.");

            targetUser.IsAdmin = !targetUser.IsAdmin;
            targetUser.LastUpdated = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { isAdmin = targetUser.IsAdmin });
        }

        // GET: api/AdminUser/check-admin
        [HttpGet("check-admin")]
        public async Task<IActionResult> CheckAdminStatus()
        {
            var isAdmin = await IsCallerAdmin();
            return Ok(new { isAdmin });
        }

        // PUT: api/AdminUser/{userId}/company/{companyId}/role
        // Changes a user's role within a specific company (Spectator / Manager / Admin)
        [HttpPut("{userId:int}/company/{companyId:int}/role")]
        public async Task<IActionResult> SetCompanyRole(int userId, int companyId, [FromBody] string roleName)
        {
            if (!await IsCallerAdmin()) return StatusCode(403, "Access Denied. Admins only.");

            if (!Enum.TryParse<CompanyRole>(roleName, ignoreCase: true, out var newRole))
                return BadRequest($"Invalid role '{roleName}'. Valid values: Spectator, Manager");

            // Admin role can only be assigned directly in the database — not through the API
            if (newRole == CompanyRole.Admin)
                return BadRequest("The Admin role cannot be assigned through the API.");

            var cu = await _context.CompanyUsers
                .FirstOrDefaultAsync(cu => cu.UserId == userId && cu.CompanyId == companyId);

            if (cu == null) return NotFound("User is not assigned to this company.");

            cu.Role = newRole;
            await _context.SaveChangesAsync();

            return Ok(new { role = cu.Role.ToString() });
        }
    }
}
