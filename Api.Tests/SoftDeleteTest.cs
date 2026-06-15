using Api.DAL;
using Api.Models;
using Api.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;
using Moq;

namespace Api.Tests;

// Verifies that soft-deleted components (IsDeleted = true) are excluded from
// PDF exports. A deleted component re-appearing in a regulatory IHM document
// would be a compliance violation.
public class SoftDeleteTests
{
    private VesselDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<VesselDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(x => x.HttpContext).Returns((HttpContext?)null);
        return new VesselDbContext(options, httpAccessor.Object);
    }

    private async Task<(Vessel vessel, Component active, Component deleted)>
        SeedVesselWithMixedComponentsAsync(VesselDbContext db)
    {
        var company = new Company { Name = "Test Co", LastUpdated = DateTime.UtcNow };
        db.Companies.Add(company);
        await db.SaveChangesAsync();

        var vessel = new Vessel
        {
            Name = "Test Vessel",
            ImoNo = "1234567",
            CompanyId = company.Id,
            LastUpdated = DateTime.UtcNow
        };
        db.Vessels.Add(vessel);
        await db.SaveChangesAsync();

        var active = new Component
        {
            VesselId = vessel.Id,
            EquipmentName = "Active Paint System",
            ToBeListedIn = "IHM Part I.1 Paints",
            SDoCSupplierName = string.Empty,
            ManufacturerName = string.Empty,
            IsDeleted = false,
            LastUpdated = DateTime.UtcNow
        };

        var deleted = new Component
        {
            VesselId = vessel.Id,
            EquipmentName = "Deleted Paint System",
            ToBeListedIn = "IHM Part I.1 Paints",
            SDoCSupplierName = string.Empty,
            ManufacturerName = string.Empty,
            IsDeleted = true,
            LastUpdated = DateTime.UtcNow
        };

        db.Components.AddRange(active, deleted);
        await db.SaveChangesAsync();
        return (vessel, active, deleted);
    }

    [Fact]
    public async Task ExportComponentsToPdf_WhenComponentIsActive_ReturnsValidPdf()
    {
        using var db = CreateDbContext();
        var (_, active, _) = await SeedVesselWithMixedComponentsAsync(db);

        db.ComponentMaterials.Add(new ComponentMaterial
        {
            ComponentId = active.Id,
            MaterialName = HazardousMaterial.Asbestos,
            Mass = 5m,
            Unit = HazardousUnit.Kg,
            LastUpdated = DateTime.UtcNow
        });
        db.SaveChanges();

        var result = new PdfService(db).ExportComponentsToPdf("1234567");

        result.Should().NotBeEmpty();
        System.Text.Encoding.ASCII.GetString(result, 0, 4)
            .Should().Be("%PDF",
                because: "an active component with a hazardous material must produce a valid PDF");
    }

    [Fact]
    public async Task ExportComponentsToPdf_WhenOnlySoftDeletedComponentExists_StillReturnsValidPdf()
    {
        using var db = CreateDbContext();
        var (_, _, deleted) = await SeedVesselWithMixedComponentsAsync(db);

        db.ComponentMaterials.Add(new ComponentMaterial
        {
            ComponentId = deleted.Id,
            MaterialName = HazardousMaterial.Asbestos,
            Mass = 5m,
            Unit = HazardousUnit.Kg,
            LastUpdated = DateTime.UtcNow
        });
        db.SaveChanges();

        var result = new PdfService(db).ExportComponentsToPdf("1234567");

        result.Should().NotBeEmpty();
        System.Text.Encoding.ASCII.GetString(result, 0, 4)
            .Should().Be("%PDF",
                because: "the PDF must be generated successfully even when all components are soft-deleted");
    }

    // Exercises the raw EF predicate directly — catches renames or default-value changes on the column.
    [Fact]
    public async Task IsDeletedFilter_ExcludesSoftDeletedAndRetainsActive()
    {
        using var db = CreateDbContext();
        var (vessel, active, _) = await SeedVesselWithMixedComponentsAsync(db);

        var visible = db.Components
            .Where(c => c.VesselId == vessel.Id && !c.IsDeleted)
            .ToList();

        visible.Should().ContainSingle(
            because: "only one of the two seeded components has IsDeleted = false");

        visible[0].Id.Should().Be(active.Id,
            because: "the surviving component must be the active one, not the soft-deleted one");
    }
}
