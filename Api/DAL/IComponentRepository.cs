using Api.Models;

namespace Api.DAL
{
    public interface IComponentRepository
    {
        Task<IEnumerable<Component>?> GetAll();
        Task<Component?> GetById(int id);
        Task<IEnumerable<Component>?> GetByVesselImo(string vesselImo);
        Task<IEnumerable<Component>?> GetByCompanyAsync(int companyId, string zitadelId);
        Task<int> Create(Component component);
        Task LinkDocumentsToComponent(int componentId, List<int> documentIds);
        Task<bool> Update(Component component);
        Task<bool> Delete(int id);
    }
}