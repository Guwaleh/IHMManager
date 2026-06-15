using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("component_locations")]
    public class ComponentLocation : IAuditable
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("component_id")]
        public int ComponentId { get; set; }

        [ForeignKey("ComponentId")]
        public Component? Component { get; set; }

        [Column("location_name")]
        public string? LocationName { get; set; }

        [Column("quantity", TypeName = "decimal(10,2)")]
        public decimal Quantity { get; set; }

        [Column("unit")]
        [MaxLength(20)]
        public HazardousUnit? Unit { get; set; }

        [Column("remarks")]
        public string? Remarks { get; set; }

        [Column("last_updated")]
        public DateTime LastUpdated { get; set; }
    }
}