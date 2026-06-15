using Api.Models;
using Api.DAL;
using Api.DTOs;
using Api.Mappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Api.Services;
using System.Security.Claims;

namespace Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ComponentController : ControllerBase
    {
        private readonly IComponentRepository _componentRepository;
        private readonly IVesselRepository _vesselRepository;
        private readonly ExcelService _excelService;
        private readonly PdfService _pdfService;
        private readonly DocumentCleanupService _documentCleanupService;
        private readonly PermissionService _permissions;
        private readonly ILogger<ComponentController> _logger;

        public ComponentController(
            IComponentRepository componentRepository,
            IVesselRepository vesselRepository,
            ILogger<ComponentController> logger,
            ExcelService excelService,
            PdfService pdfService,
            DocumentCleanupService documentCleanupService,
            PermissionService permissions)
        {
            _componentRepository = componentRepository;
            _vesselRepository = vesselRepository;
            _logger = logger;
            _excelService = excelService;
            _pdfService = pdfService;
            _documentCleanupService = documentCleanupService;
            _permissions = permissions;
        }

        // GET: api/Component/GetAll?companyId=1
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll(int companyId)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();
            var components = await _componentRepository.GetByCompanyAsync(companyId, zitadelSub);
            if (components == null)
            {
                _logger.LogError("[ComponentController] GetAll failed for company {CompanyId}", companyId);
                return NotFound("No components found");
            }
            return Ok(components.Select(c => c.ToDto()).ToList());
        }

        // GET: api/Component/GetByImo/9442093
        [HttpGet("GetByImo/{imoNo}")]
        public async Task<IActionResult> GetByImo(string imoNo, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate,
                [FromQuery] string? location, [FromQuery] string? type, [FromQuery] string? hazmat)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            var vessel = await _vesselRepository.GetVesselByImo(imoNo);
            if (vessel == null) return Ok(new List<ComponentDto>());

            if (await _permissions.GetUserRoleAsync(zitadelSub, vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this vessel.");

            var components = await _componentRepository.GetByVesselImo(imoNo);
            if (components == null || !components.Any())
                return Ok(new List<ComponentDto>());

            // Date filters apply to the component's last-updated timestamp
            if (startDate.HasValue)
            {
                var utcStart = DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc);
                components = components.Where(c => c.LastUpdated >= utcStart);
            }

            if (endDate.HasValue)
            {
                var utcEnd = DateTime.SpecifyKind(endDate.Value.Date.AddDays(1), DateTimeKind.Utc);
                components = components.Where(c => c.LastUpdated < utcEnd);
            }

            if (!string.IsNullOrEmpty(location))
                components = components.Where(c => c.ComponentLocations != null &&
                    c.ComponentLocations.Any(l => l.LocationName != null && l.LocationName.Contains(location, StringComparison.OrdinalIgnoreCase)));
            if (!string.IsNullOrEmpty(type))
                components = components.Where(c => c.ToBeListedIn != null &&
                    c.ToBeListedIn.Contains(type, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(hazmat))
            {
                bool isHazmat = hazmat.Equals("Yes", StringComparison.OrdinalIgnoreCase);
                components = components.Where(c => c.HazmatDeclaredInMD == isHazmat);
            }

            return Ok(components.Select(c => c.ToDto()).ToList());
        }

        // GET: api/Component/GetById/{id}
        [HttpGet("GetById/{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var component = await _componentRepository.GetById(id);
            if (component == null)
            {
                _logger.LogError("[ComponentController] Component not found for id {ComponentId}", id);
                return NotFound("Component not found");
            }

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            var vessel = await _vesselRepository.GetVesselById(component.VesselId);
            if (vessel == null) return NotFound("Associated vessel not found");

            if (await _permissions.GetUserRoleAsync(zitadelSub, vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this component.");

            return Ok(component.ToDto());
        }

        // POST: api/Component/create
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] ComponentDto request)
        {
            if (request == null)
                return BadRequest("Component data is null.");

            // Resolve the vessel to get companyId for permission check
            var vessel = await _vesselRepository.GetVesselById(request.VesselId);
            if (vessel == null)
                return NotFound("Vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to create components.");

            var newComponent = request.ToEntity();
            var createdComponentId = await _componentRepository.Create(newComponent);

            if (createdComponentId == -1)
            {
                _logger.LogError("[ComponentController] Failed to create Component for Vessel {VesselId}", request.VesselId);
                return StatusCode(500, "Failed to create component record.");
            }

            if (request.DocumentIds != null && request.DocumentIds.Any())
                await _componentRepository.LinkDocumentsToComponent(createdComponentId, request.DocumentIds);

            return Ok(new { componentId = createdComponentId });
        }

        // PUT: api/Component/update/{id}
        [HttpPut("update/{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ComponentDto request)
        {
            if (request == null) return BadRequest("Component data cannot be null");
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var existing = await _componentRepository.GetById(id);
            if (existing == null) return NotFound("Component not found");

            // Look up vessel to get companyId
            var vessel = await _vesselRepository.GetVesselById(existing.VesselId);
            if (vessel == null) return NotFound("Associated vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to update components.");

            existing.UpdateFromDto(request);
            var updated = await _componentRepository.Update(existing);

            if (!updated)
            {
                _logger.LogWarning("[ComponentController] Component update failed {@component}", existing);
                return StatusCode(500, "Internal server error while updating Component");
            }

            return Ok(request);
        }

        // DELETE: api/Component/delete/{id}
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var existing = await _componentRepository.GetById(id);
            if (existing == null) return NotFound("Component not found");

            var vessel = await _vesselRepository.GetVesselById(existing.VesselId);
            if (vessel == null) return NotFound("Associated vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to delete components.");

            try
            {
                await _documentCleanupService.CleanupAzureBlobsForComponentAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[ComponentController] Failed to delete Azure blobs for component {Id}", id);
            }

            var deleted = await _componentRepository.Delete(id);
            if (!deleted)
            {
                _logger.LogError("[ComponentController] Component deletion failed for id {ComponentId}", id);
                return BadRequest("Component deletion failed");
            }

            return NoContent();
        }

        // PUT: api/Component/soft-delete/{id}
        [HttpPut("soft-delete/{id}")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            var existing = await _componentRepository.GetById(id);
            if (existing == null) return NotFound("Component not found");

            var vessel = await _vesselRepository.GetVesselById(existing.VesselId);
            if (vessel == null) return NotFound("Associated vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to remove components.");

            existing.IsDeleted = true;
            await _componentRepository.Update(existing);
            return Ok(new { isDeleted = true });
        }

        // PUT: api/Component/restore/{id}
        [HttpPut("restore/{id}")]
        public async Task<IActionResult> Restore(int id)
        {
            var existing = await _componentRepository.GetById(id);
            if (existing == null) return NotFound("Component not found");

            var vessel = await _vesselRepository.GetVesselById(existing.VesselId);
            if (vessel == null) return NotFound("Associated vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to restore components.");

            existing.IsDeleted = false;
            await _componentRepository.Update(existing);
            return Ok(new { isDeleted = false });
        }

        // GET: api/Component/GetByVesselId/5
        [HttpGet("GetByVesselId/{vesselId}")]
        public async Task<IActionResult> GetByVesselId(int vesselId)
        {
            var vessel = await _vesselRepository.GetVesselById(vesselId);
            if (vessel == null) return NotFound("Vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (await _permissions.GetUserRoleAsync(zitadelSub, vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this vessel.");

            IEnumerable<Component>? components = null;

            if (!string.IsNullOrEmpty(vessel.ImoNo))
                components = await _componentRepository.GetByVesselImo(vessel.ImoNo);

            if (components == null || !components.Any())
            {
                var allComponents = await _componentRepository.GetAll();
                if (allComponents != null) components = allComponents.Where(c => c.VesselId == vesselId);
            }

            if (components == null || !components.Any()) return Ok(new List<object>());

            var vesselComponents = components
                .Select(c => new
                {
                    c.Id,
                    c.EquipmentName,
                    c.ToBeListedIn,
                    c.LastUpdated,
                    c.HazmatDeclaredInMD,
                    c.IsDeleted,

                    PrimaryLocation = c.ComponentLocations != null
                        ? c.ComponentLocations.Select(l => new { l.LocationName, l.Quantity, l.Unit }).FirstOrDefault()
                        : null,

                    PrimaryMaterial = c.ComponentMaterials != null
                        ? c.ComponentMaterials.Select(m => new { m.MaterialName, m.Mass, m.Unit, m.PartsWhereUsed, m.Remarks }).FirstOrDefault()
                        : null,

                    HazmatSummary = (c.ComponentMaterials != null && c.ComponentMaterials.Any())
                                    ? string.Join(", ", c.ComponentMaterials.Select(m => m.MaterialName))
                                    : "No hazmat",

                    TotalWeight = (c.ComponentMaterials != null && c.ComponentMaterials.Any() &&
                                   c.ComponentLocations != null && c.ComponentLocations.Any())
                                  ? (c.ComponentMaterials.FirstOrDefault()!.Mass *
                                     c.ComponentLocations.FirstOrDefault()!.Quantity).ToString("0.##")
                                    + " " + c.ComponentMaterials.FirstOrDefault()?.Unit
                                  : "-"
                })
                .ToList();

            return Ok(vesselComponents);
        }

        // GET: api/Component/export/{imoNo}
        [HttpGet("export/{imoNo}")]
        public async Task<IActionResult> ExportToExcel(string imoNo)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            var vessel = await _vesselRepository.GetVesselByImo(imoNo);
            if (vessel == null) return NotFound("Vessel not found");

            if (await _permissions.GetUserRoleAsync(zitadelSub, vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this vessel.");

            try
            {
                var fileContent = _excelService.ExportComponentsToExcel(imoNo);
                return File(fileContent, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"IHM_Export_Vessel_{imoNo}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Excel export failed for IMO {ImoNo}", imoNo);
                return StatusCode(500, new { message = "Excel export failed." });
            }
        }

        // GET: api/Component/export-pdf/{imoNo}
        [HttpGet("export-pdf/{imoNo}")]
        public async Task<IActionResult> ExportToPdf(string imoNo)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            var vessel = await _vesselRepository.GetVesselByImo(imoNo);
            if (vessel == null) return NotFound("Vessel not found");

            if (await _permissions.GetUserRoleAsync(zitadelSub, vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this vessel.");

            try
            {
                var fileContent = _pdfService.ExportComponentsToPdf(imoNo);
                return File(fileContent, "application/pdf", $"IHM_Export_Vessel_{imoNo}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PDF export failed for IMO {ImoNo}", imoNo);
                return StatusCode(500, new { message = "PDF export failed." });
            }
        }

        // POST: api/Component/import/{imoNo}
        [HttpPost("import/{imoNo}")]
        public async Task<IActionResult> ImportFromExcel(string imoNo, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            // Look up vessel to get companyId for permission check
            var vessel = await _vesselRepository.GetVesselByImo(imoNo);
            if (vessel == null) return NotFound("Vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to import components.");

            try
            {
                using var stream = file.OpenReadStream();
                await _excelService.ImportComponentsFromExcelAsync(stream, imoNo);
                return Ok(new { message = "Import successful" });
            }
            catch (Exception ex) when (ex.Message.StartsWith("Import completed with errors"))
            {
                // Row-level validation summary from ExcelService — intended for the user
                _logger.LogWarning("Excel import completed with row errors for IMO {ImoNo}", imoNo);
                return UnprocessableEntity(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Excel import failed for IMO {ImoNo}", imoNo);
                return StatusCode(500, new { message = "Import failed. Check the file format and try again." });
            }
        }
    }
}
