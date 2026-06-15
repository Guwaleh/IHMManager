using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.DAL
{
    public class ComponentRepository : IComponentRepository
    {
        private readonly VesselDbContext _db;
        private readonly ILogger<ComponentRepository> _logger;

        public ComponentRepository(VesselDbContext db, ILogger<ComponentRepository> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<IEnumerable<Component>?> GetAll()
        {
            try
            {
                return await _db.Components.ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[ComponentRepo] GetAll failed: {Error}", e.Message);
                return null;
            }
        }

        public async Task<Component?> GetById(int id)
        {
            try
            {
                return await _db.Components
                    .Include(c => c.ComponentLocations)
                    .Include(c => c.ComponentMaterials)
                    .FirstOrDefaultAsync(c => c.Id == id);
            }
            catch (Exception e)
            {
                _logger.LogError("[ComponentRepo] GetById({Id}) failed: {Error}", id, e.Message);
                return null;
            }
        }

        public async Task<IEnumerable<Component>?> GetByVesselImo(string vesselImo)
        {
            try
            {
                return await _db.Components
                                .Include(c => c.ComponentLocations)
                                .Include(c => c.ComponentMaterials)
                                .Where(c => c.Vessel!.ImoNo == vesselImo)
                                .ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[ComponentRepo] GetByVesselImo({Imo}) failed: {Error}", vesselImo, e.Message);
                return null;
            }
        }

        public async Task<IEnumerable<Component>?> GetByCompanyAsync(int companyId, string zitadelId)
        {
            try
            {
                return await _db.Components
                    .Include(c => c.ComponentLocations)
                    .Include(c => c.ComponentMaterials)
                    .Where(c => c.Vessel!.CompanyId == companyId &&
                                c.Vessel!.Company!.CompanyUsers.Any(cu => cu.User!.ZitadelId == zitadelId))
                    .ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[ComponentRepo] GetByCompanyAsync({Id}) failed: {Error}", companyId, e.Message);
                return null;
            }
        }

        public async Task<int> Create(Component component)
        {
            try
            {
                await _db.Components.AddAsync(component);
                await _db.SaveChangesAsync();
                return component.Id;
            }
            catch (Exception e)
            {
                _logger.LogError("[ComponentRepo] Create failed: {Error}", e.Message);
                return -1; // -1 signals failure; success returns the new component's ID
            }
        }

        public async Task LinkDocumentsToComponent(int componentId, List<int> documentIds)
        {
            try
            {
                var docs = await _db.Documents.Where(d => documentIds.Contains(d.Id)).ToListAsync();
                foreach (var doc in docs)
                {
                    doc.ComponentId = componentId;
                }
                await _db.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[ComponentRepo] LinkDocuments failed: {Error}", e.Message);
            }
        }

        public async Task<bool> Update(Component component)
        {
            try
            {
                _db.Components.Update(component);
                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception e)
            {
                _logger.LogError("[ComponentRepo] Update({Id}) failed: {Error}", component.Id, e.Message);
                return false;
            }
        }

        public async Task<bool> Delete(int id)
        {
            try
            {
                var component = await _db.Components.FindAsync(id);
                if (component == null)
                {
                    _logger.LogWarning("[ComponentRepo] Delete({Id}) failed: not found", id);
                    return false;
                }

                _db.Components.Remove(component);
                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception e)
            {
                _logger.LogError("[ComponentRepo] Delete({Id}) failed: {Error}", id, e.Message);
                return false;
            }
        }
    }
}