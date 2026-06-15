using System.ComponentModel.DataAnnotations;
namespace Api.DTOs
{
    public class VesselSearchResultDto
    {
        [MaxLength(150, ErrorMessage = "Search Name cannot exceed 150 characters.")]
        public string Name { get; set; } = string.Empty;
        public string ImoNo { get; set; } = string.Empty;
        public int CompanyId { get; set; }
    }
}