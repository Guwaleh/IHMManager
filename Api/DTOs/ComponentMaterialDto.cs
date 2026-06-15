using System.ComponentModel.DataAnnotations;
using Api.Models;

namespace Api.DTOs
{
    public class ComponentMaterialDto
    {
        public int Id { get; set; }
        public HazardousMaterial? MaterialName { get; set; }
        public decimal Mass { get; set; }
        public HazardousUnit? Unit { get; set; }
        [MaxLength(150, ErrorMessage = "PartsWhereUsed cannot exceed 150 characters.")]
        public string? PartsWhereUsed { get; set; }
        [MaxLength(150, ErrorMessage = "Remarks cannot exceed 150 characters.")]
        public string? Remarks { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}