using System.ComponentModel.DataAnnotations;

namespace Api.DTOs
{
    public class ComponentDto
    {
        public int Id { get; set; }
        public int VesselId { get; set; }
        [MaxLength(100)]
        public string SDoCSupplierName { get; set; } = string.Empty;
        public int? SDoCSupplierId { get; set; }
        [MaxLength(150, ErrorMessage = "Manufacturer Name cannot exceed 150 characters.")]
        public string ManufacturerName { get; set; } = string.Empty;
        public int? ManufacturerId { get; set; }
        public bool VisualCheck { get; set; }
        [MaxLength(150, ErrorMessage = "Equipment Name cannot exceed 150 characters.")]
        public string? EquipmentName { get; set; }
        public DateTime? InstallationDate { get; set; }
        public bool HazmatDeclaredInMD { get; set; }
        [MaxLength(150, ErrorMessage = "To be listed in cannot exceed 150 characters.")]
        public string? ToBeListedIn { get; set; }
        public DateTime LastUpdated { get; set; }
        public bool IsDeleted { get; set; }
        public List<ComponentLocationDto> Locations { get; set; } = new();
        public List<ComponentMaterialDto> Materials { get; set; } = new();
        public List<int> DocumentIds { get; set; } = new();
    }
}