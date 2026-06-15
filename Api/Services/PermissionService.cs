using Api.DAL;
using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    /// <summary>
    /// Resolves the calling user's CompanyRole and gates write access.
    /// Spectators (role == 0) are read-only; Managers and Admins can write.
    /// </summary>
    public class PermissionService
    {
        private readonly VesselDbContext _db;

        public PermissionService(VesselDbContext db)
        {
            _db = db;
        }

        /// <summary>Returns the caller's role within a company, or null if not a member.</summary>
        public async Task<CompanyRole?> GetUserRoleAsync(string zitadelId, int companyId)
        {
            var cu = await _db.CompanyUsers
                .Include(cu => cu.User)
                .FirstOrDefaultAsync(cu =>
                    cu.User!.ZitadelId == zitadelId &&
                    cu.CompanyId == companyId);

            return cu?.Role;
        }

        /// <summary>Returns true if the caller has Manager or Admin role in the company.</summary>
        public async Task<bool> HasWriteAccessAsync(string zitadelId, int companyId)
        {
            var role = await GetUserRoleAsync(zitadelId, companyId);
            return role.HasValue && role.Value >= CompanyRole.Manager;
        }
    }
}
