using Api.DAL;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    // Deletes orphaned Azure blobs when a vessel or component is removed
    public class DocumentCleanupService
    {
        private readonly VesselDbContext _db;
        private readonly BlobContainerClient _container;

        public DocumentCleanupService(VesselDbContext db, BlobServiceClient blobService, IConfiguration config)
        {
            _db = db;
            _container = blobService.GetBlobContainerClient(config["AzureBlob:ContainerName"]);
        }

        public async Task CleanupAzureBlobsForVesselAsync(int vesselId)
        {
            var componentIds = await _db.Components
                .Where(c => c.VesselId == vesselId)
                .Select(c => c.Id)
                .ToListAsync();

            if (!componentIds.Any()) return;

            var documents = await _db.Documents
                .Where(d => d.ComponentId.HasValue && componentIds.Contains(d.ComponentId.Value))
                .ToListAsync();

            if (!documents.Any()) return;

            foreach (var doc in documents)
            {
                var blobClient = _container.GetBlobClient(doc.BlobName);
                await blobClient.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots);
            }
        }

        public async Task CleanupAzureBlobsForComponentAsync(int componentId)
        {
            var documents = await _db.Documents
                .Where(d => d.ComponentId == componentId)
                .ToListAsync();

            if (!documents.Any()) return;

            foreach (var doc in documents)
            {
                var blobClient = _container.GetBlobClient(doc.BlobName);
                await blobClient.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots);
            }
        }
    }
}