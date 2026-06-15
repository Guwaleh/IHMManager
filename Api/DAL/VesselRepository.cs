using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.DAL
{
    public class VesselRepository : IVesselRepository
    {
        private readonly VesselDbContext _db;
        private readonly ILogger<VesselRepository> _logger;

        public VesselRepository(VesselDbContext db, ILogger<VesselRepository> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<IEnumerable<Vessel>> GetVesselsForUserAsync(string zitadelId)
        {
            // All vessels belonging to companies the user is a member of
            return await _db.Vessels
                .Where(v => v.Company!.CompanyUsers.Any(cu => cu.User!.ZitadelId == zitadelId))
                .ToListAsync();
        }

        public async Task<IEnumerable<Vessel>?> GetVesselsByCompanyAsync(int companyId, string zitadelId)
        {
            try
            {
                // Vessels for the requested company, but only if the logged-in user
                // is a member of that company
                return await _db.Vessels
                    .Where(v => v.CompanyId == companyId &&
                                v.Company!.CompanyUsers.Any(cu => cu.User!.ZitadelId == zitadelId))
                    .ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[VesselRepository] GetVesselsByCompanyAsync failed: {Error}", e.Message);
                return null;
            }
        }

        public async Task<IEnumerable<Vessel>> GetAll()
        {
            try
            {
                return await _db.Vessels.ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[VesselRepository] GetAll failed: {Error}", e.Message);
                return new List<Vessel>();
            }
        }

        public async Task<Vessel?> GetVesselById(int id)
        {
            try
            {
                return await _db.Vessels.FindAsync(id);
            }
            catch (Exception e)
            {
                _logger.LogError("[VesselRepository] GetVesselById({Id}) failed: {Error}", id, e.Message);
                return null;
            }
        }

        public async Task<Vessel?> GetVesselByImo(string imo)
        {
            try
            {
                return await _db.Vessels.FirstOrDefaultAsync(v => v.ImoNo == imo);
            }
            catch (Exception e)
            {
                _logger.LogError("[VesselRepository] GetVesselByImo({Imo}) failed: {Error}", imo, e.Message);
                return null;
            }
        }

        public async Task<bool> Create(Vessel vessel)
        {
            try
            {
                await _db.Vessels.AddAsync(vessel);
                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception e)
            {
                _logger.LogError("[VesselRepository] Create failed: {Error}", e.Message);
                return false;
            }
        }

        public async Task<bool> Update(Vessel vessel)
        {
            try
            {
                _db.Vessels.Update(vessel);
                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception e)
            {
                _logger.LogError("[VesselRepository] Update({Id}) failed: {Error}", vessel.ImoNo, e.Message);
                return false;
            }
        }

        public async Task<bool> Delete(int id)
        {
            try
            {
                var vessel = await _db.Vessels.FindAsync(id);
                if (vessel == null)
                {
                    _logger.LogWarning("[VesselRepository] Delete({Id}) failed: not found", id);
                    return false;
                }

                _db.Vessels.Remove(vessel);
                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception e)
            {
                _logger.LogError("[VesselRepository] Delete({Id}) failed: {Error}", id, e.Message);
                return false;
            }
        }
    }
}
