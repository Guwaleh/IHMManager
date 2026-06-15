using System.ComponentModel.DataAnnotations;
namespace Api.DTOs
{
    public class VesselDto
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        [Required]
        [MaxLength(20, ErrorMessage = "IMO Number cannot exceed 20 characters.")]
        public string ImoNo { get; set; } = string.Empty;
        [Required]
        [MaxLength(150, ErrorMessage = "Vessel Name cannot exceed 150 characters.")]
        public string Name { get; set; } = string.Empty;
        public DateOnly? AddedDate { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}
