using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("vessel_locations")]
    public class VesselLocation : IAuditable
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("vessel_id")]
        public int VesselId { get; set; }

        [ForeignKey("VesselId")]
        public Vessel? Vessel { get; set; }

        [Column("location_name")]
        [MaxLength(255)]
        public string LocationName { get; set; } = string.Empty;

        [Column("last_updated")]
        public DateTime LastUpdated { get; set; }
    }
}
