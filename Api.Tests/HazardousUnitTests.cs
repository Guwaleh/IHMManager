using Api.Models;
using FluentAssertions;

namespace Api.Tests;

// Verifies HazardousUnitExtensions.ToDisplayLabel() — unit symbols appear in
// PDF and Excel exports, so a wrong value ("Kg" vs "kg") ends up in regulatory documents.
public class HazardousUnitTests
{
    [Theory]
    [InlineData(HazardousUnit.MgPerKg, "mg/kg")]
    [InlineData(HazardousUnit.Mg,      "mg")]
    [InlineData(HazardousUnit.G,       "g")]
    [InlineData(HazardousUnit.Kg,      "kg")]
    [InlineData(HazardousUnit.Tonnes,  "tonnes")]
    [InlineData(HazardousUnit.Percent, "%")]
    [InlineData(HazardousUnit.Liter,   "liter")]
    [InlineData(HazardousUnit.Ml,      "ml")]
    [InlineData(HazardousUnit.M2,      "m²")]
    [InlineData(HazardousUnit.M3,      "m³")]
    [InlineData(HazardousUnit.Pcs,     "pcs")]
    public void ToDisplayLabel_ReturnsCorrectSymbolForEachUnit(HazardousUnit unit, string expectedLabel)
    {
        ((HazardousUnit?)unit).ToDisplayLabel().Should().Be(expectedLabel);
    }

    [Fact]
    public void ToDisplayLabel_WhenNull_ReturnsEmptyString()
    {
        ((HazardousUnit?)null).ToDisplayLabel().Should().BeEmpty(
            because: "a null unit must degrade gracefully in PDF/Excel output rather than crash");
    }

    // Guard: if a new unit is added without a label entry, exports silently show an empty string.
    [Fact]
    public void HazardousUnit_HasExactlyElevenValues()
    {
        var count = Enum.GetValues<HazardousUnit>().Length;
        count.Should().Be(11,
            because: "if a new unit is added, ToDisplayLabel must also be updated with its display symbol");
    }
}
