using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.DAL
{
    public class CompanyRepository : ICompanyRepository
    {
        private readonly VesselDbContext _db;
        private readonly ILogger<CompanyRepository> _logger;

        public CompanyRepository(VesselDbContext db, ILogger<CompanyRepository> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<IEnumerable<Company>?> GetAll()
        {
            try
            {
                return await _db.Companies.ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[CompanyRepository] GetAll failed: {Error}", e.Message);
                return null;
            }
        }

        public async Task<Company?> GetCompanyById(int id)
        {
            try
            {
                return await _db.Companies.FindAsync(id);
            }
            catch (Exception e)
            {
                _logger.LogError("[CompanyRepository] GetCompanyById({Id}) failed: {Error}", id, e.Message);
                return null;
            }
        }

        public async Task<IEnumerable<Company>?> GetCompaniesByUserIdAsync(string zitadelId)
        {
            try
            {
                return await _db.Companies
                    .Where(c => c.CompanyUsers.Any(cu => cu.User!.ZitadelId == zitadelId))
                    .ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[CompanyRepository] GetCompaniesByUserIdAsync failed: {Error}", e.Message);
                return null;
            }
        }

        public async Task<Company?> Create(Company company, int localUserId)
        {
            try
            {
                // The creating user automatically becomes the company's admin
                var companyUser = new CompanyUser
                {
                    Company = company,
                    UserId = localUserId,
                    Role = CompanyRole.Admin
                };

                await _db.Companies.AddAsync(company);
                await _db.CompanyUsers.AddAsync(companyUser);

                await _db.SaveChangesAsync();
                return company;
            }
            catch (Exception e)
            {
                _logger.LogError("[CompanyRepository] Create failed: {Error}", e.Message);
                return null;
            }
        }

        public async Task<bool> Update(Company company)
        {
            try
            {
                _db.Companies.Update(company);
                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception e)
            {
                _logger.LogError("[CompanyRepository] Update({Id}) failed: {Error}", company.Id, e.Message);
                return false;
            }
        }

        public async Task<bool> Delete(int id)
        {
            try
            {
                var company = await _db.Companies.FindAsync(id);
                if (company == null)
                {
                    _logger.LogWarning("[CompanyRepository] Delete({Id}) failed: not found", id);
                    return false;
                }

                _db.Companies.Remove(company);
                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception e)
            {
                _logger.LogError("[CompanyRepository] Delete({Id}) failed: {Error}", id, e.Message);
                return false;
            }
        }
    }
}