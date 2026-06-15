using Api.Models;

namespace Api.DAL
{
    public interface IVesselRepository
    {
        Task<IEnumerable<Vessel>> GetAll();
        Task<IEnumerable<Vessel>?> GetVesselsByCompanyAsync(int companyId, string zitadelId);
        Task<IEnumerable<Vessel>> GetVesselsForUserAsync(string zitadelId);
        Task<Vessel?> GetVesselById(int id);
        Task<Vessel?> GetVesselByImo(string imo);
        Task<bool> Create(Vessel vessel);
        Task<bool> Update(Vessel vessel);
        Task<bool> Delete(int id);
    }
}