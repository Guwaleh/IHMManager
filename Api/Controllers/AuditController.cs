using Api.DAL;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class AuditController : ControllerBase
    {
        private readonly VesselDbContext _context;
        private readonly PermissionService _permissions;

        public AuditController(VesselDbContext context, PermissionService permissions)
        {
            _context = context;
            _permissions = permissions;
        }

        [HttpGet("company/{companyId:int}")]
        public async Task<IActionResult> GetCompanyAuditLogs(int companyId, [FromQuery] int page, [FromQuery] int pageSize)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (await _permissions.GetUserRoleAsync(zitadelSub, companyId) == null)
                return StatusCode(403, "You do not have access to this company's audit logs.");

            // Clamp paging values: negative values would throw in EF's Skip/Take,
            // and an unbounded page size invites abuse
            page = Math.Max(page, 0);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.AuditLogs.Where(a => a.CompanyId == companyId);

            var totalCount = await query.CountAsync();

            var logs = await query
                .OrderByDescending(a => a.Timestamp)
                .Skip(page * pageSize)
                .Take(pageSize)
                .Select(a => new {
                    a.Id,
                    a.UserId,
                    a.Type,
                    a.TableName,
                    a.PrimaryKey,
                    a.OldValues,
                    a.NewValues,
                    a.Timestamp
                })
                .ToListAsync();

            return Ok(new { totalCount, logs });
        }
    }
}
