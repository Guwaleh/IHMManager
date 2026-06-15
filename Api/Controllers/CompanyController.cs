using System.Security.Claims;
using Api.DAL;
using Api.DTOs;
using Api.Filters;
using Api.Mappers;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CompanyController : ControllerBase
    {
        private readonly ICompanyRepository _companyRepository;
        private readonly UserServices _userServices;
        private readonly VesselDbContext _context;
        private readonly ILogger<CompanyController> _logger;

        public CompanyController(
            ICompanyRepository companyRepository,
            VesselDbContext context,
            ILogger<CompanyController> logger,
            UserServices userServices)
        {
            _companyRepository = companyRepository;
            _context = context;
            _logger = logger;
            _userServices = userServices;
        }

        // POST: api/Company/create
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] CompanyDto request)
        {
            var authId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (authId == null) return Unauthorized();

            var user = await _userServices.GetOrCreateUserAsync(User);
            if (user == null) return Unauthorized();

            if (request == null)
            {
                return BadRequest("Company data is null.");
            }

            var newCompany = request.ToEntity();

            var createdCompany = await _companyRepository.Create(newCompany, user.Id);

            if (createdCompany == null)
            {
                _logger.LogError("[CompanyController] Failed to create Company");
                return StatusCode(500, "Failed to create company record.");
            }

            return CreatedAtAction(nameof(GetCompanyById), new { id = createdCompany.Id }, createdCompany.ToDto());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetCompanyById(int id)
        {
            var company = await _companyRepository.GetCompanyById(id);
            if (company == null)
            {
                return NotFound();
            }
            return Ok(company.ToDto());
        }

        // DELETE: api/Company/delete/5
        [HttpDelete("delete/{id}")]
        [RequireCompanyAdmin]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _companyRepository.Delete(id);
            if (!deleted)
            {
                _logger.LogError("[CompanyController] Company deletion failed for id {CompanyId}", id);
                return BadRequest("Company deletion failed");
            }

            return NoContent();
        }

        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAllCompanies()
        {
            var authId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (authId == null) return Unauthorized();

            var user = await _userServices.GetOrCreateUserAsync(User);
            if (user == null) return Unauthorized();

            // Return companies with the caller's role per company so the frontend can gate write actions
            var companiesWithRole = await _context.CompanyUsers
                .Where(cu => cu.User!.ZitadelId == authId)
                .Include(cu => cu.Company)
                .Select(cu => new
                {
                    id = cu.Company!.Id,
                    name = cu.Company.Name,
                    role = cu.Role.ToString()   // "Spectator" | "Manager" | "Admin"
                })
                .ToListAsync();

            return Ok(companiesWithRole);
        }

        // GET: api/Company/GetAllForAdmin
        [HttpGet("GetAllForAdmin")]
        public async Task<IActionResult> GetAllForAdmin()
        {
            var user = await _userServices.GetOrCreateUserAsync(User);
            if (user == null || !user.IsAdmin)
            {
                return StatusCode(403, "Access Denied. System Admins only.");
            }

            // Safe to use GetAll() here because we verified they are an Admin!
            var companies = await _companyRepository.GetAll();

            if (companies == null) return NotFound("No companies found.");

            return Ok(companies.Select(c => c.ToDto()));
        }

        // GET: api/Company/{id}/dashboard
        [HttpGet("{id}/dashboard")]
        public async Task<IActionResult> GetDashboard(int id)
        {
            // 1. All vessel IDs for this company
            var vesselIds = await _context.Vessels
                .Where(v => v.CompanyId == id)
                .Select(v => v.Id)
                .ToListAsync();

            var totalVessels = vesselIds.Count;

            // 2. All component IDs for those vessels
            var componentInfo = await _context.Components
                .Where(c => vesselIds.Contains(c.VesselId))
                .Select(c => new { c.Id, c.VesselId, c.HazmatDeclaredInMD })
                .ToListAsync();

            var componentIds = componentInfo.Select(c => c.Id).ToList();

            // 3. Vessels with at least one component (IHM started)
            var vesselsWithIhm = componentInfo.Select(c => c.VesselId).Distinct().Count();

            // 4. All materials for those components
            var materials = await _context.ComponentMaterials
                .Where(m => componentIds.Contains(m.ComponentId))
                .ToListAsync();

            // 5. Documents — only category is needed
            var docs = await _context.Documents
                .Where(d => d.ComponentId.HasValue && componentIds.Contains(d.ComponentId.Value))
                .Select(d => new { d.ComponentId, d.Category })
                .ToListAsync();

            var idsWithSdoc = docs.Where(d => d.Category == "sdoc")
                                  .Select(d => d.ComponentId).ToHashSet();
            var idsWithMd = docs.Where(d => d.Category == "md")
                                  .Select(d => d.ComponentId).ToHashSet();

            var missingSdoc = componentIds.Count(cid => !idsWithSdoc.Contains(cid));

            // Only flag missing MD when hazmat was actually declared
            var hazmatComponentIds = componentInfo
                .Where(c => c.HazmatDeclaredInMD)
                .Select(c => c.Id)
                .ToList();
            var missingMd = hazmatComponentIds.Count(cid => !idsWithMd.Contains(cid));

            // 6. Threshold violations — count distinct components with at least one violation
            var violatingComponentIds = materials
                .Where(HazmatThresholds.IsViolation)
                .Select(m => m.ComponentId)
                .Distinct()
                .Count();

            // 7. Top 5 most frequently used materials
            var topMaterials = materials
                .Where(m => m.MaterialName.HasValue)
                .GroupBy(m => m.MaterialName!.Value.ToString())
                .Select(g => new MaterialFrequencyDto { MaterialName = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToList();

            return Ok(new DashboardDto
            {
                TotalVessels = totalVessels,
                TotalComponents = componentIds.Count,
                TotalHazmatDeclarations = materials.Count,
                VesselsWithIhm = vesselsWithIhm,
                VesselsWithoutIhm = totalVessels - vesselsWithIhm,
                ComponentsMissingSdoc = missingSdoc,
                ComponentsMissingMd = missingMd,
                ComponentsWithThresholdViolations = violatingComponentIds,
                TopMaterials = topMaterials,
            });
        }
    }
}