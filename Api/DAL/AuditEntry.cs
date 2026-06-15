using Api.Models;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;

namespace Api.DAL
{
    public class AuditEntry
    {
        public AuditEntry(EntityEntry entry)
        {
            Entry = entry;
        }

        public EntityEntry Entry { get; }
        public string? UserId { get; set; }
        public string TableName { get; set; } = string.Empty;
        public Dictionary<string, object?> KeyValues { get; } = new();
        public Dictionary<string, object?> OldValues { get; } = new();
        public Dictionary<string, object?> NewValues { get; } = new();
        public List<string> ChangedColumns { get; } = new();
        public AuditType AuditType { get; set; }
        public string? IpAddress { get; set; }

        // Temporary properties used to hold the state of auto-generated IDs
        public List<PropertyEntry> TemporaryProperties { get; } = new();

        public bool HasTemporaryProperties => TemporaryProperties.Any();

        public int? CompanyId { get; set; }

        public AuditLog ToAuditLog()
        {
            return new AuditLog
            {
                Id = Guid.NewGuid(),
                CompanyId = CompanyId,
                UserId = UserId,
                Type = AuditType.ToString(),
                TableName = TableName,
                Timestamp = DateTime.UtcNow,
                IpAddress = IpAddress,
                PrimaryKey = JsonSerializer.Serialize(KeyValues),
                OldValues = OldValues.Count == 0 ? null : JsonSerializer.Serialize(OldValues),
                NewValues = NewValues.Count == 0 ? null : JsonSerializer.Serialize(NewValues),
                AffectedColumns = ChangedColumns.Count == 0 ? null : JsonSerializer.Serialize(ChangedColumns)
            };
        }
    }
}