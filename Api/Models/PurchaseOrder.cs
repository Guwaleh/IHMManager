using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("purchase_orders")]
    public class PurchaseOrder : IAuditable
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("po_number")]
        public string PoNumber { get; set; } = string.Empty;

        [Column("vessel_id")]
        public int VesselId { get; set; }

        [ForeignKey("VesselId")]
        public Vessel? Vessel { get; set; }

        [Column("supplier_id")]
        public int? SupplierId { get; set; }

        [ForeignKey("SupplierId")]
        public Supplier? Supplier { get; set; }

        // True when an order line matched a hazardous-material keyword
        [Column("requires_review")]
        public bool RequiresReview { get; set; }

        [Column("status")]
        public string Status { get; set; } = "Pending"; // Pending, Cleared or Flagged

        // Order lines stored as JSON instead of a separate PurchaseOrderItem table
        [Column("items_json")]
        public string ItemsJson { get; set; } = string.Empty;

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}