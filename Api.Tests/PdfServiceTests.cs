using Api.DAL;
using Api.Models;
using Api.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;
using Moq;

namespace Api.Tests;

public class PdfServiceTests
{
    // Creates an isolated in-memory DbContext for each test.
    // HttpContext is null — the audit log code handles this gracefully via ?. operators.
    private VesselDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<VesselDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var httpAccessor = new Mock<IHttpContextAccessor>();
        httpAccessor.Setup(x => x.HttpContext).Returns((HttpContext?)null);
        return new VesselDbContext(options, httpAccessor.Object);
    }

    [Fact]
    public void ExportComponentsToPdf_WithComponents_ReturnsBytesStartingWithPdfMagicBytes()
    {
        // Arrange
        using var db = CreateDbContext();
        var company = new Company { Name = "Test Company", LastUpdated = DateTime.UtcNow };
        db.Companies.Add(company);
        db.SaveChanges();

        var vessel = new Vessel
        {
            Name = "Test Vessel",
            ImoNo = "1234567",
            CompanyId = company.Id,
            LastUpdated = DateTime.UtcNow
        };
        db.Vessels.Add(vessel);
        db.SaveChanges();

        var component = new Component
        {
            VesselId = vessel.Id,
            EquipmentName = "Paint System",
            ToBeListedIn = "IHM Part I.1 Paints",
            SDoCSupplierName = "Supplier A",
            ManufacturerName = "Manufacturer A",
            VisualCheck = false,
            HazmatDeclaredInMD = true,
            LastUpdated = DateTime.UtcNow
        };
        db.Components.Add(component);
        db.SaveChanges();

        db.ComponentMaterials.Add(new ComponentMaterial
        {
            ComponentId = component.Id,
            MaterialName = HazardousMaterial.Asbestos,
            Mass = 1.5m,
            Unit = HazardousUnit.Kg,
            PartsWhereUsed = "Hull",
            LastUpdated = DateTime.UtcNow
        });
        db.ComponentLocations.Add(new ComponentLocation
        {
            ComponentId = component.Id,
            LocationName = "Hull",
            Quantity = 2.0m,
            Unit = HazardousUnit.Pcs,
            LastUpdated = DateTime.UtcNow
        });
        db.SaveChanges();

        var service = new PdfService(db);

        // Act
        var result = service.ExportComponentsToPdf("1234567");

        // Assert — all valid PDF files start with the %PDF magic bytes
        result.Should().NotBeEmpty();
        var header = System.Text.Encoding.ASCII.GetString(result, 0, 4);
        header.Should().Be("%PDF", because: "QuestPDF must produce a standards-compliant PDF binary");
    }

    [Fact]
    public void ExportComponentsToPdf_WithNoMatchingVessel_StillReturnsValidPdf()
    {
        // Arrange
        using var db = CreateDbContext();
        var service = new PdfService(db);

        // Act — IMO number that does not exist in the database
        var result = service.ExportComponentsToPdf("9999999");

        // Assert — must not throw and must return a valid PDF
        result.Should().NotBeEmpty();
        var header = System.Text.Encoding.ASCII.GetString(result, 0, 4);
        header.Should().Be("%PDF");
    }

    [Fact]
    public void ExportComponentsToPdf_WithComponentsAcrossMultipleIhmParts_DoesNotThrow()
    {
        // Arrange
        using var db = CreateDbContext();
        var company = new Company { Name = "Test Company", LastUpdated = DateTime.UtcNow };
        db.Companies.Add(company);
        db.SaveChanges();

        var vessel = new Vessel { Name = "MV Test", ImoNo = "7654321", CompanyId = company.Id, LastUpdated = DateTime.UtcNow };
        db.Vessels.Add(vessel);
        db.SaveChanges();

        db.Components.AddRange(
            new Component { VesselId = vessel.Id, EquipmentName = "Paint",  ToBeListedIn = "IHM Part I.1 Paints",                SDoCSupplierName = string.Empty, ManufacturerName = string.Empty, LastUpdated = DateTime.UtcNow },
            new Component { VesselId = vessel.Id, EquipmentName = "Engine", ToBeListedIn = "IHM Part I.2 Machinery & Equipment", SDoCSupplierName = string.Empty, ManufacturerName = string.Empty, LastUpdated = DateTime.UtcNow },
            new Component { VesselId = vessel.Id, EquipmentName = "Pipe",   ToBeListedIn = "IHM Part I.3 Systems",               SDoCSupplierName = string.Empty, ManufacturerName = string.Empty, LastUpdated = DateTime.UtcNow }
        );
        db.SaveChanges();

        var service = new PdfService(db);

        // Act & Assert
        var act = () => service.ExportComponentsToPdf("7654321");
        act.Should().NotThrow(because: "all three regulated IHM sections must be handled without error");
    }
}
