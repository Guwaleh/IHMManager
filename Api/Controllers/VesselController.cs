using Api.Models;
using Api.DAL;
using Api.DTOs;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class VesselController : ControllerBase
    {
        private readonly IVesselRepository _vesselRepository;
        private readonly VesselDbContext _context;
        private readonly ILogger<VesselController> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly DocumentCleanupService _documentCleanupService;
        private readonly PermissionService _permissions;

        public VesselController(
            IVesselRepository vesselRepository,
            VesselDbContext context,
            ILogger<VesselController> logger,
            IHttpClientFactory httpClientFactory,
            DocumentCleanupService documentCleanupService,
            PermissionService permissions)
        {
            _vesselRepository = vesselRepository;
            _context = context;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _documentCleanupService = documentCleanupService;
            _permissions = permissions;
        }

        // GET: api/vessels/GetAll
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAllMyVessels(int companyId)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            var vessels = await _vesselRepository.GetVesselsByCompanyAsync(companyId, zitadelSub);
            return Ok(vessels);
        }

        // GET: api/Vessel/GetById/{id}
        [HttpGet("GetById/{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var vessel = await _vesselRepository.GetVesselById(id);

            if (vessel == null)
            {
                _logger.LogError("[VesselController] Vessel not found for id {Id}", id);
                return NotFound("Vessel not found");
            }

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (await _permissions.GetUserRoleAsync(zitadelSub, vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this vessel.");

            var dto = new VesselDto
            {
                Id = vessel.Id,
                CompanyId = vessel.CompanyId,
                ImoNo = vessel.ImoNo,
                Name = vessel.Name,
                AddedDate = vessel.AddedDate,
                LastUpdated = vessel.LastUpdated
            };

            return Ok(dto);
        }

        // POST: api/Vessel/create
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] VesselDto vesselDto)
        {
            if (vesselDto == null)
                return BadRequest("Vessel data is null.");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            // Spectators cannot create vessels
            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vesselDto.CompanyId))
                return StatusCode(403, "Spectators do not have permission to add vessels.");

            var newVessel = new Vessel
            {
                CompanyId = vesselDto.CompanyId,
                ImoNo = vesselDto.ImoNo,
                Name = vesselDto.Name,
                AddedDate = vesselDto.AddedDate,
                LastUpdated = vesselDto.LastUpdated
            };

            var created = await _vesselRepository.Create(newVessel);
            if (!created)
            {
                _logger.LogError("[VesselController] Failed to create vessel {ImoNo}", vesselDto.ImoNo);
                return StatusCode(500, "A problem happened while handling your request.");
            }

            return Ok("Vessel created successfully");
        }

        [HttpPut("update/{id:int}")]
        public async Task<IActionResult> UpdateVessel(int id, [FromBody] VesselDto dto)
        {
            if (dto == null) return BadRequest("Vessel data cannot be null");
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var existing = await _vesselRepository.GetVesselById(id);
            if (existing == null) return NotFound("Vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            // Spectators cannot update vessels
            if (!await _permissions.HasWriteAccessAsync(zitadelSub, existing.CompanyId))
                return StatusCode(403, "Spectators do not have permission to update vessels.");

            existing.Name = dto.Name;
            existing.AddedDate = dto.AddedDate;
            existing.LastUpdated = DateTime.UtcNow;

            var updated = await _vesselRepository.Update(existing);
            if (!updated)
            {
                _logger.LogWarning("[VesselController] Vessel update failed {@vessel}", existing);
                return StatusCode(500, "Internal server error while updating vessel");
            }

            return Ok(dto);
        }

        // DELETE: api/Vessel/delete/{id}
        [HttpDelete("delete/{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var vessel = await _vesselRepository.GetVesselById(id);
            if (vessel == null) return NotFound("Vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            // Spectators cannot delete vessels
            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to delete vessels.");

            try
            {
                await _documentCleanupService.CleanupAzureBlobsForVesselAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[VesselController] Failed to delete Azure blobs for vessel {Id}", id);
            }

            var deleted = await _vesselRepository.Delete(id);
            if (!deleted)
            {
                _logger.LogError("[VesselController] Vessel deletion failed for id {Id}", id);
                return BadRequest("Vessel deletion failed");
            }

            return NoContent();
        }

        // GET: api/Vessel/SearchGlobal?query=hoegh
        [HttpGet("SearchGlobal")]
        public async Task<IActionResult> SearchGlobal([FromQuery] string query, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length < 3)
                return Ok(new List<VesselSearchResultDto>());

            var sanitizedQuery = query.Replace("\"", "").Replace("\\", "");

            var sparqlQuery = $@"
            SELECT ?vessel ?vesselLabel ?imo WHERE {{
                SERVICE wikibase:mwapi {{
                    bd:serviceParam wikibase:api ""EntitySearch"" .
                    bd:serviceParam wikibase:endpoint ""www.wikidata.org"" .
                    bd:serviceParam mwapi:search ""{sanitizedQuery}"" .
                    bd:serviceParam mwapi:language ""en"" .
                    ?vessel wikibase:apiOutputItem mwapi:item .
                }}
                ?vessel wdt:P458 ?imo.
                SERVICE wikibase:label {{ bd:serviceParam wikibase:language ""en"". }}
            }}
            LIMIT 10";

            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("CalmOceanIHM/1.0 (contact@calmocean.no)");
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/sparql-results+json"));

            var url = $"https://query.wikidata.org/sparql?query={Uri.EscapeDataString(sparqlQuery)}";

            try
            {
                var response = await client.GetAsync(url, cancellationToken);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync(cancellationToken);

                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    var bindings = doc.RootElement.GetProperty("results").GetProperty("bindings");
                    var results = new List<VesselSearchResultDto>();

                    foreach (var item in bindings.EnumerateArray())
                    {
                        var name = item.GetProperty("vesselLabel").GetProperty("value").GetString();
                        var imoString = item.GetProperty("imo").GetProperty("value").GetString();

                        if (!string.IsNullOrEmpty(imoString))
                            results.Add(new VesselSearchResultDto { Name = name ?? string.Empty, ImoNo = imoString });
                    }
                    return Ok(results);
                }
            }
            catch (TaskCanceledException)
            {
                _logger.LogWarning("Wikidata API timed out or request was cancelled for query: {Query}", query);
                return StatusCode(503, "The global vessel registry is currently overloaded. Please wait a moment and try again.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching Wikidata");
                return StatusCode(500, "Error connecting to global vessel registry.");
            }
        }

        // GET: api/Vessel/{vesselId}/locations
        [HttpGet("{vesselId:int}/locations")]
        public async Task<IActionResult> GetVesselLocations(int vesselId)
        {
            var vessel = await _context.Vessels.FindAsync(vesselId);
            if (vessel == null) return NotFound("Vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (await _permissions.GetUserRoleAsync(zitadelSub, vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this vessel.");

            var locations = await _context.VesselLocations
                .Where(vl => vl.VesselId == vesselId)
                .OrderBy(vl => vl.LocationName)
                .Select(vl => vl.LocationName)
                .ToListAsync();

            return Ok(locations);
        }

        // POST: api/Vessel/{vesselId}/locations
        [HttpPost("{vesselId:int}/locations")]
        public async Task<IActionResult> AddVesselLocation(int vesselId, [FromBody] string locationName)
        {
            if (string.IsNullOrWhiteSpace(locationName))
                return BadRequest("Location name cannot be empty");

            // Trim once up front so the duplicate check and the saved value agree
            locationName = locationName.Trim();

            var vessel = await _context.Vessels.FindAsync(vesselId);
            if (vessel == null) return NotFound("Vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to add custom locations.");

            var already = await _context.VesselLocations
                .AnyAsync(vl => vl.VesselId == vesselId && vl.LocationName == locationName);

            if (already) return Ok(locationName);

            var entry = new VesselLocation
            {
                VesselId = vesselId,
                LocationName = locationName,
                LastUpdated = DateTime.UtcNow
            };

            _context.VesselLocations.Add(entry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("[VesselController] Saved custom location '{Name}' for vessel {VesselId}", locationName, vesselId);
            return Ok(locationName);
        }

        // DELETE: api/Vessel/{vesselId}/locations/{locationName}
        [HttpDelete("{vesselId:int}/locations/{locationName}")]
        public async Task<IActionResult> DeleteVesselLocation(int vesselId, string locationName)
        {
            var vessel = await _context.Vessels.FindAsync(vesselId);
            if (vessel == null) return NotFound("Vessel not found");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, vessel.CompanyId))
                return StatusCode(403, "Spectators do not have permission to delete custom locations.");

            var location = await _context.VesselLocations
                .FirstOrDefaultAsync(vl => vl.VesselId == vesselId && vl.LocationName == locationName);

            if (location == null) return NotFound("Location not found");

            _context.VesselLocations.Remove(location);
            await _context.SaveChangesAsync();

            _logger.LogInformation("[VesselController] Deleted custom location '{Name}' for vessel {VesselId}", locationName, vesselId);
            return NoContent();
        }

        // POST: api/Vessel/AddFromGlobal
        [HttpPost("AddFromGlobal")]
        public async Task<IActionResult> AddFromGlobal([FromBody] VesselSearchResultDto dto)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            // Spectators cannot add vessels
            if (!await _permissions.HasWriteAccessAsync(zitadelSub, dto.CompanyId))
                return StatusCode(403, "Spectators do not have permission to add vessels to this company.");

            var existing = await _vesselRepository.GetVesselByImo(dto.ImoNo);
            if (existing != null)
                return BadRequest("Vessel already exists in local database.");

            var newVessel = new Vessel
            {
                CompanyId = dto.CompanyId,
                ImoNo = dto.ImoNo,
                Name = dto.Name,
                AddedDate = DateOnly.FromDateTime(DateTime.UtcNow),
                LastUpdated = DateTime.UtcNow
            };

            await _vesselRepository.Create(newVessel);
            return Ok(newVessel);
        }
    }
}
