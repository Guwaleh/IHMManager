using Api.Controllers;
using Api.DAL;
using Api.Models;
using Api.Services;
using Azure.Storage.Blobs;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;

namespace Api.Tests;

// These tests verify the cross-tenant ownership check in DocumentsController.ViewDocument.
// This check is the primary security boundary that prevents users from one company
// accessing documents belonging to another company.
public class DocumentOwnershipTests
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

    private DocumentsController CreateController(VesselDbContext db, string zitadelId)
    {
        var mockBlobService = new Mock<BlobServiceClient>();
        var mockContainer = new Mock<BlobContainerClient>();

        // Set up the blob client to report that blobs do not exist in the test environment.
        // This means ViewDocument will return 404 (file not in storage) after the ownership
        // check passes — which is what we want to observe in the "passes ownership" test.
        var mockBlobItem = new Mock<BlobClient>();
        var mockExistsResponse = new Mock<Azure.Response<bool>>();
        mockExistsResponse.SetupGet(r => r.Value).Returns(false);
        mockBlobItem
            .Setup(b => b.ExistsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockExistsResponse.Object);
        mockContainer
            .Setup(c => c.GetBlobClient(It.IsAny<string>()))
            .Returns(mockBlobItem.Object);

        mockBlobService
            .Setup(s => s.GetBlobContainerClient(It.IsAny<string>()))
            .Returns(mockContainer.Object);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AzureBlob:ContainerName"] = "test-container"
            })
            .Build();

        var userServices = new UserServices(db, new Mock<ILogger<UserServices>>().Object);
        var controller = new DocumentsController(
            mockBlobService.Object, config, db, new PermissionService(db),
            userServices, new Mock<ILogger<DocumentsController>>().Object);

        // Inject a fake JWT identity so User.FindFirst(NameIdentifier) returns our test ZitadelId
        var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, zitadelId) };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };

        return controller;
    }

    // Seeds two independent companies, each with a vessel, component, and document.
    // The test user belongs only to Company A.
    // Returns the document IDs for both companies so tests can pick which one to request.
    private async Task<(int docInCompanyA, int docInCompanyB)> SeedTwoCompaniesAsync(
        VesselDbContext db, string userZitadelId)
    {
        var companyA = new Company { Name = "Company A", LastUpdated = DateTime.UtcNow };
        var companyB = new Company { Name = "Company B", LastUpdated = DateTime.UtcNow };
        db.Companies.AddRange(companyA, companyB);
        await db.SaveChangesAsync();

        var vesselA = new Vessel { Name = "Vessel A", ImoNo = "1111111", CompanyId = companyA.Id, LastUpdated = DateTime.UtcNow };
        var vesselB = new Vessel { Name = "Vessel B", ImoNo = "2222222", CompanyId = companyB.Id, LastUpdated = DateTime.UtcNow };
        db.Vessels.AddRange(vesselA, vesselB);
        await db.SaveChangesAsync();

        var componentA = new Component { VesselId = vesselA.Id, EquipmentName = "Comp A", SDoCSupplierName = string.Empty, ManufacturerName = string.Empty, LastUpdated = DateTime.UtcNow };
        var componentB = new Component { VesselId = vesselB.Id, EquipmentName = "Comp B", SDoCSupplierName = string.Empty, ManufacturerName = string.Empty, LastUpdated = DateTime.UtcNow };
        db.Components.AddRange(componentA, componentB);
        await db.SaveChangesAsync();

        var docA = new Document { ComponentId = componentA.Id, BlobName = "a.pdf", OriginalFileName = "a.pdf", ContentType = "application/pdf", FileSize = 100, UserID = 1, Category = "sdoc" };
        var docB = new Document { ComponentId = componentB.Id, BlobName = "b.pdf", OriginalFileName = "b.pdf", ContentType = "application/pdf", FileSize = 100, UserID = 1, Category = "sdoc" };
        db.Documents.AddRange(docA, docB);
        await db.SaveChangesAsync();

        // User is a member of Company A only
        var user = new User { Name = "Test User", ZitadelId = userZitadelId, Email = "test@example.com", LastUpdated = DateTime.UtcNow };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        db.CompanyUsers.Add(new CompanyUser
        {
            UserId = user.Id,
            CompanyId = companyA.Id,
            Role = CompanyRole.Manager,
            JoinedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        return (docA.Id, docB.Id);
    }

    [Fact]
    public async Task ViewDocument_WhenUserRequestsDocumentFromOtherCompany_Returns403()
    {
        // Arrange
        using var db = CreateDbContext();
        const string userZitadelId = "user-company-a";
        var (_, docInCompanyB) = await SeedTwoCompaniesAsync(db, userZitadelId);
        var controller = CreateController(db, userZitadelId);

        // Act — user from Company A tries to access a document belonging to Company B
        var result = await controller.ViewDocument(docInCompanyB);

        // Assert
        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(403, because: "a user must not access documents outside their company");
    }

    [Fact]
    public async Task ViewDocument_WhenUserBelongsToDocumentCompany_PassesOwnershipCheck()
    {
        // Arrange
        using var db = CreateDbContext();
        const string userZitadelId = "user-company-a";
        var (docInCompanyA, _) = await SeedTwoCompaniesAsync(db, userZitadelId);
        var controller = CreateController(db, userZitadelId);

        // Act — user from Company A requests their own company's document
        var result = await controller.ViewDocument(docInCompanyA);

        // Assert — ownership check passed, execution reached the blob lookup.
        // The blob doesn't exist in the test environment, so the controller returns 404
        // (file not found in storage). A 403 would mean ownership was incorrectly denied.
        result.Should().BeOfType<NotFoundObjectResult>(
            because: "user belongs to the correct company — ownership check must pass and reach blob lookup");
    }

    [Fact]
    public async Task ViewDocument_WhenDocumentDoesNotExist_Returns404()
    {
        // Arrange
        using var db = CreateDbContext();
        var controller = CreateController(db, "user-does-not-matter");

        // Act
        var result = await controller.ViewDocument(99999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>(because: "a missing document must return 404, not an unhandled exception");
    }
}
