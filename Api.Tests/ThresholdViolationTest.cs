using Api.Models;
using Api.Services;
using FluentAssertions;

namespace Api.Tests;

// Tests for HazmatThresholds.IsViolation — the pure function that determines
// whether a component material exceeds its regulatory limit (EU SRR / HKC).
// Decision branches: null material (A), no threshold / always-violation (C),
// zero mass (D), unit mismatch (E), below threshold (F), above threshold (G).
public class ThresholdViolationTests
{
    private static ComponentMaterial Mat(
        HazardousMaterial? material,
        decimal mass,
        HazardousUnit unit) => new ComponentMaterial
    {
        MaterialName = material,
        Mass = mass,
        Unit = unit,
        LastUpdated = DateTime.UtcNow
    };

    [Fact]
    public void IsViolation_WhenMaterialNameIsNull_ReturnsFalse()
    {
        var m = Mat(null, 999, HazardousUnit.Kg);
        HazmatThresholds.IsViolation(m).Should().BeFalse(
            because: "a material with no name cannot be evaluated against any threshold");
    }

    // ODS and RadioactiveSubstances have no safe threshold — any presence is a violation.
    [Theory]
    [InlineData(HazardousMaterial.ODS)]
    [InlineData(HazardousMaterial.RadioactiveSubstances)]
    public void IsViolation_WhenMaterialHasNoThreshold_AlwaysReturnsTrue(HazardousMaterial material)
    {
        var m = Mat(material, 0.001m, HazardousUnit.Kg);
        HazmatThresholds.IsViolation(m).Should().BeTrue(
            because: "materials with no defined threshold are always violations regardless of quantity");
    }

    [Fact]
    public void IsViolation_WhenMassIsZero_ReturnsFalse()
    {
        var m = Mat(HazardousMaterial.Asbestos, 0m, HazardousUnit.Percent);
        HazmatThresholds.IsViolation(m).Should().BeFalse(
            because: "zero mass cannot constitute a threshold violation");
    }

    [Fact]
    public void IsViolation_WhenUnitDoesNotMatchThresholdUnit_ReturnsFalse()
    {
        // Asbestos threshold is 0.1 %, but mass is given in Kg — incompatible units
        var m = Mat(HazardousMaterial.Asbestos, 999m, HazardousUnit.Kg);
        HazmatThresholds.IsViolation(m).Should().BeFalse(
            because: "a mass in the wrong unit cannot be compared against the threshold");
    }

    [Fact]
    public void IsViolation_WhenMassBelowThreshold_ReturnsFalse()
    {
        // Asbestos threshold: 0.1 %. 0.09 % is just under.
        var m = Mat(HazardousMaterial.Asbestos, 0.09m, HazardousUnit.Percent);
        HazmatThresholds.IsViolation(m).Should().BeFalse(
            because: "0.09 % asbestos is below the 0.1 % regulatory threshold");
    }

    [Fact]
    public void IsViolation_WhenMassAboveThreshold_ReturnsTrue()
    {
        // Asbestos threshold: 0.1 %. 0.2 % is a clear violation.
        var m = Mat(HazardousMaterial.Asbestos, 0.2m, HazardousUnit.Percent);
        HazmatThresholds.IsViolation(m).Should().BeTrue(
            because: "0.2 % asbestos exceeds the 0.1 % regulatory threshold");
    }

    [Fact]
    public void IsViolation_WhenPcbExceedsThreshold_ReturnsTrue()
    {
        // PCB threshold: 50 mg/kg
        var m = Mat(HazardousMaterial.PCB, 51m, HazardousUnit.MgPerKg);
        HazmatThresholds.IsViolation(m).Should().BeTrue(
            because: "51 mg/kg PCB exceeds the 50 mg/kg regulatory threshold");
    }

    // Guard: if a new material is added to the enum without a threshold entry, this fails immediately.
    [Fact]
    public void ThresholdMap_CoversAllHazardousMaterials()
    {
        var allMaterials = Enum.GetValues<HazardousMaterial>();
        foreach (var material in allMaterials)
        {
            HazmatThresholds.Thresholds.Should().ContainKey(material,
                because: $"{material} must have an entry in the threshold map");
        }
    }
}
