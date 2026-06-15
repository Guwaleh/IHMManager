using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("documents")]
    public class Document
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("blob_name")]
        public string BlobName { get; set; } = null!;

        [Required]
        [Column("original_file_name")]
        public string OriginalFileName { get; set; } = null!;

        [Required]
        [Column("content_type")]
        public string ContentType { get; set; } = null!;

        [Column("file_size")]
        public long FileSize { get; set; }

        [Column("uploaded_at")]
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        [Column("user_id")]
        public int UserID { get; set; }

        [Column("category")]
        public string Category { get; set; } = "General"; // e.g. "md", "sdoc"

        // Nullable so documents can be uploaded before they are linked to a component
        [Column("component_id")]
        public int? ComponentId { get; set; }

        [ForeignKey("ComponentId")]
        public Component? Component { get; set; }
    }
}
