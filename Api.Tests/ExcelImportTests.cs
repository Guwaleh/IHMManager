using Api.DAL;
using Api.Models;
using Api.Services;
using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;
using Moq;

namespace Api.Tests;

// These tests verify the grouping logic inside ImportComponentsFromExcelAsync.
// The core rule: rows that share a SYS_ID belong to the same component and
// should produce one component with N materials, not N components with 1 material.
//
// This logic was introduced to fix a bug where exporting a component with multiple
// hazardous materials and re-importing would lose all materials except the last row.
public class ExcelImportTests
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

    // Builds a minimal valid workbook stream that ImportComponentsFromExcelAsync can read.
    // Column layout matches the real export format (rows 1-3 are headers, data starts at row 4):
    //  1:ToBeListedIn  2:VisualCheck  3:EquipName  4:Location  5:HazMat  6:Mass  7:MatUnit
    //  8:Qty  9:LocUnit  12:PartsWhereUsed  13:SDoC  14:Manufacturer  15:InstallDate
    //  16:HazmatMD  17:LocRemarks  18:MatRemarks  19:SYS_ID
    private Stream BuildWorkbook(Action<IXLWorksheet> populateRows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("IHM");
        ws.Cell(1, 1).Value = "IHM Part";
        ws.Cell(2, 1).Value = "Header row 2";
        ws.Cell(3, 1).Value = "Column headers";
        populateRows(ws);
        var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;
        return ms;
    }

    // Bug reproduction: two rows with the same SYS_ID must update one component, not create two.
    [Fact]
    public async Task Import_TwoRowsWithSameSysId_CreatesOneComponentWithTwoMaterials()
    {
        // Arrange
        using var db = CreateDbContext();
        var vessel = new Vessel { Name = "Test Vessel", ImoNo = "1234567", CompanyId = 1, LastUpdated = DateTime.UtcNow };
        db.Vessels.Add(vessel);
        await db.SaveChangesAsync();

        var existing = new Component { VesselId = vessel.Id, EquipmentName = "Original", SDoCSupplierName = string.Empty, ManufacturerName = string.Empty, LastUpdated = DateTime.UtcNow };
        db.Components.Add(existing);
        await db.SaveChangesAsync();

        var stream = BuildWorkbook(ws =>
        {
            // Row 4: first material for the existing component
            ws.Cell(4, 3).Value = "Paint System";
            ws.Cell(4, 4).Value = "Hull";
            ws.Cell(4, 5).Value = "Asbestos";
            ws.Cell(4, 6).Value = 1.5;
            ws.Cell(4, 7).Value = "Kg";
            ws.Cell(4, 8).Value = 1.0;
            ws.Cell(4, 9).Value = "Pcs";
            ws.Cell(4, 19).Value = existing.Id;

            // Row 5: second material — same SYS_ID, different hazmat
            ws.Cell(5, 3).Value = "Paint System";
            ws.Cell(5, 4).Value = "Hull";
            ws.Cell(5, 5).Value = "PCB";
            ws.Cell(5, 6).Value = 0.5;
            ws.Cell(5, 7).Value = "Kg";
            ws.Cell(5, 8).Value = 1.0;
            ws.Cell(5, 9).Value = "Pcs";
            ws.Cell(5, 19).Value = existing.Id; // same SYS_ID
        });

        var service = new ExcelService(db);

        // Act
        await service.ImportComponentsFromExcelAsync(stream, "1234567");

        // Assert
        var components = db.Components
            .Include(c => c.ComponentMaterials)
            .Where(c => c.VesselId == vessel.Id)
            .ToList();

        components.Should().HaveCount(1,
            because: "both rows share the same SYS_ID and must update the same component");
        components[0].ComponentMaterials.Should().HaveCount(2,
            because: "each row contributes one distinct material");
        components[0].ComponentMaterials.Select(m => m.MaterialName)
            .Should().Contain(HazardousMaterial.Asbestos).And.Contain(HazardousMaterial.PCB);
    }

    [Fact]
    public async Task Import_TwoRowsWithNoSysId_CreatesTwoSeparateComponents()
    {
        // Arrange
        using var db = CreateDbContext();
        var vessel = new Vessel { Name = "Test Vessel", ImoNo = "1234567", CompanyId = 1, LastUpdated = DateTime.UtcNow };
        db.Vessels.Add(vessel);
        await db.SaveChangesAsync();

        var stream = BuildWorkbook(ws =>
        {
            ws.Cell(4, 3).Value = "Equipment Alpha";
            ws.Cell(4, 5).Value = "Asbestos";
            ws.Cell(4, 19).Value = 0; // no SYS_ID

            ws.Cell(5, 3).Value = "Equipment Beta";
            ws.Cell(5, 5).Value = "PCB";
            ws.Cell(5, 19).Value = 0; // no SYS_ID
        });

        var service = new ExcelService(db);

        // Act
        await service.ImportComponentsFromExcelAsync(stream, "1234567");

        // Assert
        var components = db.Components.Where(c => c.VesselId == vessel.Id).ToList();
        components.Should().HaveCount(2,
            because: "each row with no SYS_ID is a brand new component");
        components.Select(c => c.EquipmentName)
            .Should().Contain("Equipment Alpha").And.Contain("Equipment Beta");
    }

    [Fact]
    public async Task Import_NewRowWithoutHiddenMdColumn_InfersHazmatDeclaredInMDFromMaterialPresence()
    {
        // Arrange
        using var db = CreateDbContext();
        var vessel = new Vessel { Name = "Test Vessel", ImoNo = "1234567", CompanyId = 1, LastUpdated = DateTime.UtcNow };
        db.Vessels.Add(vessel);
        await db.SaveChangesAsync();

        var stream = BuildWorkbook(ws =>
        {
            ws.Cell(4, 3).Value = "Equipment Alpha";
            ws.Cell(4, 4).Value = "Hull";
            ws.Cell(4, 5).Value = "Asbestos";
            ws.Cell(4, 6).Value = 1.0;
            ws.Cell(4, 7).Value = "Kg";
            ws.Cell(4, 8).Value = 2.0;
            ws.Cell(4, 9).Value = "Pcs";
            ws.Cell(4, 19).Value = 0; // no SYS_ID
            // Intentionally leave the hidden HazmatDeclaredInMD cell blank.
        });

        var service = new ExcelService(db);

        // Act
        await service.ImportComponentsFromExcelAsync(stream, "1234567");

        // Assert
        var component = db.Components.Include(c => c.ComponentMaterials).First(c => c.VesselId == vessel.Id);
        component.HazmatDeclaredInMD.Should().BeTrue(
            because: "a manually added row with a hazardous material should be treated as MD-declared when the hidden metadata column is empty");
        component.ComponentMaterials.Should().HaveCount(1);
    }

    [Fact]
    public async Task Import_MultipleRowsWithSameSysIdAndSameLocation_DeduplicatesLocations()
    {
        // Arrange
        using var db = CreateDbContext();
        var vessel = new Vessel { Name = "Test Vessel", ImoNo = "1234567", CompanyId = 1, LastUpdated = DateTime.UtcNow };
        db.Vessels.Add(vessel);
        await db.SaveChangesAsync();

        var existing = new Component { VesselId = vessel.Id, EquipmentName = "Test", SDoCSupplierName = string.Empty, ManufacturerName = string.Empty, LastUpdated = DateTime.UtcNow };
        db.Components.Add(existing);
        await db.SaveChangesAsync();

        var stream = BuildWorkbook(ws =>
        {
            // Three rows, same SYS_ID, same location "Hull", three different materials
            foreach (var (row, mat) in new[] { (4, "Asbestos"), (5, "PCB"), (6, "PFOS") })
            {
                ws.Cell(row, 3).Value = "Component";
                ws.Cell(row, 4).Value = "Hull"; // same location every time
                ws.Cell(row, 5).Value = mat;
                ws.Cell(row, 19).Value = existing.Id;
            }
        });

        var service = new ExcelService(db);

        // Act
        await service.ImportComponentsFromExcelAsync(stream, "1234567");

        // Assert
        var component = db.Components
            .Include(c => c.ComponentMaterials)
            .Include(c => c.ComponentLocations)
            .First(c => c.Id == existing.Id);

        component.ComponentMaterials.Should().HaveCount(3,
            because: "all three hazmat rows must be imported");
        component.ComponentLocations.Should().HaveCount(1,
            because: "'Hull' appeared three times but is one physical location — duplicates must be removed");
    }

    [Fact]
    public async Task Import_EmptySheet_DoesNotDeleteExistingComponents()
    {
        // Arrange
        using var db = CreateDbContext();
        var vessel = new Vessel { Name = "Test Vessel", ImoNo = "1234567", CompanyId = 1, LastUpdated = DateTime.UtcNow };
        db.Vessels.Add(vessel);
        await db.SaveChangesAsync();

        db.Components.Add(new Component { VesselId = vessel.Id, EquipmentName = "Existing", SDoCSupplierName = string.Empty, ManufacturerName = string.Empty, LastUpdated = DateTime.UtcNow });
        await db.SaveChangesAsync();

        // A workbook with only header rows and no data rows
        var stream = BuildWorkbook(_ => { });

        var service = new ExcelService(db);

        // Act
        await service.ImportComponentsFromExcelAsync(stream, "1234567");

        // Assert — the existing component must still be there
        db.Components.Count(c => c.VesselId == vessel.Id).Should().Be(1,
            because: "uploading an empty sheet must not wipe existing data");
    }
}
