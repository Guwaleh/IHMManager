using Api.Models;
using Api.DAL;
using Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class DocumentsController : ControllerBase
    {
        private readonly BlobContainerClient _container;
        private readonly VesselDbContext _db;
        private readonly PermissionService _permissions;
        private readonly UserServices _userServices;
        private readonly ILogger<DocumentsController> _logger;

        public DocumentsController(
            BlobServiceClient blobService,
            IConfiguration config,
            VesselDbContext db,
            PermissionService permissions,
            UserServices userServices,
            ILogger<DocumentsController> logger)
        {
            _container = blobService.GetBlobContainerClient(
                config["AzureBlob:ContainerName"]
            );
            _db = db;
            _permissions = permissions;
            _userServices = userServices;
            _logger = logger;
        }

        [HttpGet("get-by-component/{componentId}")]
        public async Task<IActionResult> GetByComponent(int componentId)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            var component = await _db.Components
                .Include(c => c.Vessel)
                .FirstOrDefaultAsync(c => c.Id == componentId);
            if (component?.Vessel == null) return NotFound("Component not found");

            if (await _permissions.GetUserRoleAsync(zitadelSub, component.Vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this component.");

            var docs = await _db.Documents
                .Where(d => d.ComponentId == componentId)
                .Select(d => new {
                    d.Id,
                    d.OriginalFileName,
                    d.Category,
                    Url = $"/api/Documents/view/{d.Id}"
                })
                .ToListAsync();

            return Ok(docs);
        }

        // GET: api/Documents/download/{id}
        [HttpGet("download/{id}")]
        public async Task<IActionResult> Download(int id)
        {
            // Traverse the ownership chain (Document → Component → Vessel) for the access check
            var doc = await _db.Documents
                .Include(d => d.Component)
                    .ThenInclude(c => c!.Vessel)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (doc == null) return NotFound("Document not found in database.");

            if (doc.Component?.Vessel == null)
                return StatusCode(500, "Document has no associated vessel.");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (await _permissions.GetUserRoleAsync(zitadelSub, doc.Component.Vessel.CompanyId) == null)
                return StatusCode(403, "You do not have access to this document.");

            var blobClient = _container.GetBlobClient(doc.BlobName);
            if (!await blobClient.ExistsAsync()) return NotFound("File not found in storage.");

            var stream = await blobClient.OpenReadAsync();
            return File(stream, doc.ContentType ?? "application/octet-stream", doc.OriginalFileName);
        }

        // DELETE: api/Documents/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            // Load document with ownership chain for the access check
            var doc = await _db.Documents
                .Include(d => d.Component)
                    .ThenInclude(c => c!.Vessel)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (doc == null) return NotFound("Document not found.");

            if (doc.Component?.Vessel == null)
                return StatusCode(500, "Document has no associated vessel.");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, doc.Component.Vessel.CompanyId))
                return StatusCode(403, "You do not have permission to delete this document.");

            // Blob deletion and DB deletion happen inside one transaction so a
            // failure cannot leave a dangling DB record pointing at a deleted blob
            using var transaction = await _db.Database.BeginTransactionAsync();

            try
            {
                var blobClient = _container.GetBlobClient(doc.BlobName);
                await blobClient.DeleteIfExistsAsync();

                _db.Documents.Remove(doc);
                await _db.SaveChangesAsync();

                await transaction.CommitAsync();

                return Ok(new { message = "Document deleted successfully" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "[DocumentsController] Failed to delete document {DocumentId}", id);
                return StatusCode(500, new { error = "An error occurred while deleting the file." });
            }
        }

        [HttpGet("get-by-vessel/{imoNo}")]
        public async Task<IActionResult> GetByVessel(
            string imoNo,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] string? category)
        {
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            var query = _db.Documents
                .Include(d => d.Component)
                    .ThenInclude(c => c!.Vessel)
                .Where(d => d.Component!.Vessel!.ImoNo == imoNo);

            // Category filter (sdoc, md or other)
            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(d => d.Category.ToLower() == category.ToLower());
            }

            if (startDate.HasValue)
            {
                var utcStart = DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc);
                query = query.Where(d => d.UploadedAt >= utcStart);
            }
            if (endDate.HasValue)
            {
                var utcEnd = DateTime.SpecifyKind(endDate.Value.Date.AddDays(1), DateTimeKind.Utc);
                query = query.Where(d => d.UploadedAt < utcEnd);
            }

            // Fetch raw fields from the database first, then format in memory —
            // ToUpper() and date formatting cannot be translated to SQL
            var rawDocs = await query.Select(d => new {
                d.Id,
                d.OriginalFileName,
                d.Category,
                d.FileSize,
                d.UploadedAt
            })
            .ToListAsync();

            var docs = rawDocs.Select(d => new {
                id = d.Id,
                fileName = d.OriginalFileName,
                type = d.Category?.ToUpper(),
                fileSize = d.FileSize,
                uploadedDate = d.UploadedAt.ToString("yyyy-MM-dd")
            }).ToList();

            return Ok(docs);
        }

        [HttpGet("view/{id}")]
        public async Task<IActionResult> ViewDocument(int id)
        {
            // Traverse the ownership chain: Document → Component → Vessel → Company
            var doc = await _db.Documents
                .Include(d => d.Component)
                    .ThenInclude(c => c!.Vessel)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (doc == null) return NotFound("Document not found in database.");

            // Guard: if the ownership chain is broken (orphaned document), deny access
            if (doc.Component?.Vessel == null)
                return StatusCode(500, "Document has no associated vessel.");

            // Verify the calling user belongs to the company that owns this
            // document — prevents cross-tenant document access
            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var hasAccess = await _db.CompanyUsers
                .AnyAsync(cu => cu.User!.ZitadelId == zitadelSub && cu.CompanyId == doc.Component!.Vessel!.CompanyId);
            if (!hasAccess) return StatusCode(403, "Access denied.");

            var blobClient = _container.GetBlobClient(doc.BlobName);
            if (!await blobClient.ExistsAsync()) return NotFound("File not found in storage.");

            // Short-lived, read-only SAS URI. ContentDisposition "inline" makes
            // the browser render the file in a tab instead of downloading it.
            var sasBuilder = new Azure.Storage.Sas.BlobSasBuilder
            {
                BlobContainerName = _container.Name,
                BlobName = doc.BlobName,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(10),
                ContentDisposition = $"inline; filename=\"{doc.OriginalFileName}\""
            };
            sasBuilder.SetPermissions(Azure.Storage.Sas.BlobSasPermissions.Read);
            var sasUri = blobClient.GenerateSasUri(sasBuilder);

            return Ok(new { url = sasUri.ToString() });
        }

        // Applies a batch of document changes (deletions + uploads per category)
        // for a component in a single transaction
        [HttpPost("sync")]
        public async Task<IActionResult> Sync([FromForm] int componentId, [FromForm] string? deletedIds,
            List<IFormFile>? sdocFiles, List<IFormFile>? mdFiles, List<IFormFile>? otherFiles)
        {
            // Ownership check: the caller must have write access to the company
            // that owns the component these documents belong to
            var component = await _db.Components
                .Include(c => c.Vessel)
                .FirstOrDefaultAsync(c => c.Id == componentId);
            if (component?.Vessel == null) return NotFound("Component not found.");

            var zitadelSub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(zitadelSub)) return Unauthorized();

            if (!await _permissions.HasWriteAccessAsync(zitadelSub, component.Vessel.CompanyId))
                return StatusCode(403, "You do not have permission to modify documents for this component.");

            var user = await _userServices.GetOrCreateUserAsync(User);
            if (user == null) return Unauthorized();

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                if (!string.IsNullOrEmpty(deletedIds))
                {
                    var ids = System.Text.Json.JsonSerializer.Deserialize<List<int>>(deletedIds);
                    if (ids?.Any() == true)
                    {
                        var toDelete = await _db.Documents
                            .Where(d => ids.Contains(d.Id) && d.ComponentId == componentId)
                            .ToListAsync();

                        foreach (var doc in toDelete)
                        {
                            await _container.GetBlobClient(doc.BlobName).DeleteIfExistsAsync();
                        }
                        _db.Documents.RemoveRange(toDelete);
                    }
                }

                await SaveFiles(sdocFiles, "sdoc", componentId, user.Id);
                await SaveFiles(mdFiles, "md", componentId, user.Id);
                await SaveFiles(otherFiles, "other", componentId, user.Id);

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Sync complete" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "[DocumentsController] Sync failed for component {ComponentId}", componentId);
                return StatusCode(500, "An error occurred while syncing documents.");
            }
        }

        // Uploads each file to blob storage and stages a matching DB record
        private async Task SaveFiles(List<IFormFile>? files, string category, int componentId, int userId)
        {
            if (files == null || files.Count == 0) return;

            foreach (var file in files)
            {
                var blobName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                var blobClient = _container.GetBlobClient(blobName);

                await using var stream = file.OpenReadStream();
                await blobClient.UploadAsync(stream, new BlobHttpHeaders { ContentType = file.ContentType });

                _db.Documents.Add(new Document
                {
                    BlobName = blobName,
                    OriginalFileName = file.FileName,
                    ContentType = file.ContentType,
                    FileSize = file.Length,
                    UserID = userId,
                    Category = category,
                    ComponentId = componentId
                });
            }
        }
    }
}