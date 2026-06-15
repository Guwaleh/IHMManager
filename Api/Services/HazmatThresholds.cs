using Api.Models;

namespace Api.Services;

// Regulatory thresholds for hazardous materials per EU SRR / HKC.
// Mirrors materialOptions.ts in the frontend — keep the two in sync.
public static class HazmatThresholds
{
    // null threshold = no safe level; any presence is flagged
    public static readonly Dictionary<HazardousMaterial, (double? Threshold, HazardousUnit? Unit)> Thresholds = new()
    {
        [HazardousMaterial.Asbestos] = (0.1, HazardousUnit.Percent),
        [HazardousMaterial.ODS] = (null, null),
        [HazardousMaterial.PCB] = (50, HazardousUnit.MgPerKg),
        [HazardousMaterial.AntiCorrosionOrganotin] = (2500, HazardousUnit.MgPerKg),
        [HazardousMaterial.AntiCorrosionCybutryne] = (1000, HazardousUnit.MgPerKg),
        [HazardousMaterial.PFOS] = (10, HazardousUnit.MgPerKg),
        [HazardousMaterial.CadmiumCompounds] = (100, HazardousUnit.MgPerKg),
        [HazardousMaterial.HexavalentChromium] = (1000, HazardousUnit.MgPerKg),
        [HazardousMaterial.LeadCompounds] = (1000, HazardousUnit.MgPerKg),
        [HazardousMaterial.MercuryCompounds] = (1000, HazardousUnit.MgPerKg),
        [HazardousMaterial.PBB] = (50, HazardousUnit.MgPerKg),
        [HazardousMaterial.PBDE] = (1000, HazardousUnit.MgPerKg),
        [HazardousMaterial.PolychlorinatedNaphthalenes] = (50, HazardousUnit.MgPerKg),
        [HazardousMaterial.RadioactiveSubstances] = (null, null),
        [HazardousMaterial.ShortChainChlorinatedParaffins] = (1, HazardousUnit.Percent),
        [HazardousMaterial.HBCDD] = (100, HazardousUnit.MgPerKg),
    };

    public static bool IsViolation(ComponentMaterial m)
    {
        if (!m.MaterialName.HasValue) return false;
        if (!Thresholds.TryGetValue(m.MaterialName.Value, out var t)) return false;
        if (t.Threshold == null) return true;
        if (m.Mass <= 0) return false;
        return m.Unit == t.Unit && (double)m.Mass > t.Threshold;
    }
}
