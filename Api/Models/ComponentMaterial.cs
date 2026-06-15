using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    public enum HazardousMaterial
    {
        // Annex I (EU SRR / HKC Appendix 1)
        Asbestos,
        ODS,
        PCB,
        AntiCorrosionOrganotin,
        AntiCorrosionCybutryne,
        PFOS,

        // Annex II (EU SRR / HKC Appendix 2)
        CadmiumCompounds,
        HexavalentChromium,
        LeadCompounds,
        MercuryCompounds,
        PBB,
        PBDE,
        PolychlorinatedNaphthalenes,
        RadioactiveSubstances,
        ShortChainChlorinatedParaffins,
        HBCDD
    }

    public enum HazardousUnit
    {
        MgPerKg,   // mg/kg
        Mg,        // mg
        G,         // g
        Kg,        // kg
        Tonnes,    // tonnes
        Percent,   // %
        Liter,     // liter
        Ml,        // ml
        M2,        // m²
        M3,        // m³
        Pcs        // pcs
    }

    // Mirrors the frontend getUnitLabel() in unitOptions.ts.
    // Converts enum names (e.g. "MgPerKg") to display symbols (e.g. "mg/kg")
    // for use in PDF and Excel exports.
    public static class HazardousUnitExtensions
    {
        public static string ToDisplayLabel(this HazardousUnit? unit) => unit switch
        {
            HazardousUnit.MgPerKg  => "mg/kg",
            HazardousUnit.Mg       => "mg",
            HazardousUnit.G        => "g",
            HazardousUnit.Kg       => "kg",
            HazardousUnit.Tonnes   => "tonnes",
            HazardousUnit.Percent  => "%",
            HazardousUnit.Liter    => "liter",
            HazardousUnit.Ml       => "ml",
            HazardousUnit.M2       => "m²",
            HazardousUnit.M3       => "m³",
            HazardousUnit.Pcs      => "pcs",
            _                      => ""
        };
    }

    [Table("component_materials")]
    public class ComponentMaterial : IAuditable
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("component_id")]
        public int ComponentId { get; set; }

        [ForeignKey("ComponentId")]
        public Component? Component { get; set; }

        [Column("material_name")]
        public HazardousMaterial? MaterialName { get; set; }

        [Column("mass", TypeName = "decimal(10,2)")]
        public decimal Mass { get; set; }

        [Column("unit")]
        [MaxLength(20)]
        public HazardousUnit? Unit { get; set; }

        [Column("parts_where_used")]
        [MaxLength(255)]
        public string? PartsWhereUsed { get; set; }

        [Column("remarks")]
        public string? Remarks { get; set; }

        [Column("last_updated")]
        public DateTime LastUpdated { get; set; }
    }
}