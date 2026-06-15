using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("components")]
    public class Component : IAuditable
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("vessel_id")]
        public int VesselId { get; set; }

        [ForeignKey("VesselId")]
        public Vessel? Vessel { get; set; }

        // SDoC issuer (Supplier's Declaration of Conformity)
        [Column("sdoc_supplier_name")]
        public string SDoCSupplierName { get; set; } = string.Empty;

        [Column("sdoc_supplier_id")]
        public int? SDoCSupplierId { get; set; }

        [ForeignKey("SDoCSupplierId")]
        public Supplier? SDoCSupplier { get; set; }

        // Manufacturer / MD issuer (Material Declaration)
        [Column("manufacturer_name")]
        public string ManufacturerName { get; set; } = string.Empty;

        [Column("manufacturer_id")]
        public int? ManufacturerId { get; set; }

        [ForeignKey("ManufacturerId")]
        public Supplier? Manufacturer { get; set; }

        [Column("visual_check")]
        public bool VisualCheck { get; set; }

        [Column("equipment_name")]
        [MaxLength(255)]
        public string? EquipmentName { get; set; }

        [Column("installation_date")]
        public DateTime? InstallationDate { get; set; }

        [Column("hazmat_declared_in_md")]
        public bool HazmatDeclaredInMD { get; set; }

        [Column("to_be_listed_in")]
        public string? ToBeListedIn { get; set; } = string.Empty;

        [Column("last_updated")]
        public DateTime LastUpdated { get; set; }

        [Column("is_deleted")]
        public bool IsDeleted { get; set; } = false;

        public ICollection<ComponentMaterial> ComponentMaterials { get; set; } = new List<ComponentMaterial>();

        public ICollection<ComponentLocation> ComponentLocations { get; set; } = new List<ComponentLocation>();

        public ICollection<Document> Documents { get; set; } = new List<Document>();
    }
}
