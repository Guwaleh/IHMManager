using System.ComponentModel.DataAnnotations;
using Api.Models;
namespace Api.DTOs
{
    public class ComponentLocationDto
    {
        public int Id { get; set; }
        public int ComponentId { get; set; }
        [MaxLength(150, ErrorMessage = "Location Name cannot exceed 150 characters.")]
        public string? LocationName { get; set; }
        public decimal Quantity { get; set; }
        public HazardousUnit? Unit { get; set; }
        [MaxLength(150, ErrorMessage = "Remarks cannot exceed 150 characters.")]
        public string? Remarks { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}