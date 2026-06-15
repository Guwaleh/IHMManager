using Api.Models;

namespace Api.DAL
{
    public interface ICompanyRepository
    {
        Task<IEnumerable<Company>?> GetAll();
        Task<Company?> GetCompanyById(int id);
        Task<IEnumerable<Company>?> GetCompaniesByUserIdAsync(string zitadelId);
        Task<Company?> Create(Company company, int localUserId);
        Task<bool> Update(Company company);
        Task<bool> Delete(int id);
    }
}