using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("vessels")]
    public class Vessel : IAuditable
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("company_id")]
        public int CompanyId { get; set; }

        [ForeignKey("CompanyId")]
        public Company? Company { get; set; }

        [Column("imo_no")]
        public string ImoNo { get; set; } = string.Empty;

        [Required]
        [Column("name")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Column("added_date")]
        public DateOnly? AddedDate { get; set; }

        [Column("last_updated")]
        public DateTime LastUpdated { get; set; }

        public ICollection<Component> Components { get; set; } = new List<Component>();

        // Custom onboard locations saved per vessel
        public ICollection<VesselLocation> VesselLocations { get; set; } = new List<VesselLocation>();
    }
}