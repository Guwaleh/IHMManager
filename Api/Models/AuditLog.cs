using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("audit_logs")]
    public class AuditLog
    {
        [Key]
        [Column("id")]
        public Guid Id { get; set; }

        [Column("user_id")]
        public string? UserId { get; set; } // WHO

        [Column("type")]
        public string Type { get; set; } = string.Empty; // WHAT

        [Column("table_name")]
        public string TableName { get; set; } = string.Empty;

        [Column("primary_key")]
        public string PrimaryKey { get; set; } = string.Empty;

        [Column("old_values")]
        public string? OldValues { get; set; } // JSON DATA

        [Column("new_values")]
        public string? NewValues { get; set; } // JSON DATA

        [Column("affected_columns")]
        public string? AffectedColumns { get; set; } // JSON DATA

        [Column("timestamp")]
        public DateTime Timestamp { get; set; } // WHEN (Strictly UTC)

        [Column("ip_address")]
        public string? IpAddress { get; set; } // WHERE

        [Column("company_id")]
        public int? CompanyId { get; set; } // The Multi-Tenant identifier
    }
}