using Api.DAL;
using Api.Models;
using Api.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;
using Moq;

namespace Api.Tests;

// Tests for PermissionService.HasWriteAccessAsync.
// Covers all three roles, a non-member, and cross-company isolation.
public class PermissionServiceTests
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

    private async Task<(User user, Company company)> SeedUserInCompanyAsync(
        VesselDbContext db, string zitadelId, CompanyRole role)
    {
        var company = new Company { Name = "Test Company", LastUpdated = DateTime.UtcNow };
        db.Companies.Add(company);
        await db.SaveChangesAsync();

        var user = new User
        {
            Name = "Test User",
            ZitadelId = zitadelId,
            Email = $"{zitadelId}@example.com",
            LastUpdated = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        db.CompanyUsers.Add(new CompanyUser
        {
            UserId = user.Id,
            CompanyId = company.Id,
            Role = role,
            JoinedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        return (user, company);
    }

    [Fact]
    public async Task HasWriteAccess_WhenUserIsSpectator_ReturnsFalse()
    {
        using var db = CreateDbContext();
        var (_, company) = await SeedUserInCompanyAsync(db, "spectator-1", CompanyRole.Spectator);

        var result = await new PermissionService(db).HasWriteAccessAsync("spectator-1", company.Id);

        result.Should().BeFalse(
            because: "Spectators have read-only access and must be denied all write operations");
    }

    [Fact]
    public async Task HasWriteAccess_WhenUserIsManager_ReturnsTrue()
    {
        using var db = CreateDbContext();
        var (_, company) = await SeedUserInCompanyAsync(db, "manager-1", CompanyRole.Manager);

        var result = await new PermissionService(db).HasWriteAccessAsync("manager-1", company.Id);

        result.Should().BeTrue(
            because: "Managers have full write access within their company");
    }

    [Fact]
    public async Task HasWriteAccess_WhenUserIsAdmin_ReturnsTrue()
    {
        using var db = CreateDbContext();
        var (_, company) = await SeedUserInCompanyAsync(db, "admin-1", CompanyRole.Admin);

        var result = await new PermissionService(db).HasWriteAccessAsync("admin-1", company.Id);

        result.Should().BeTrue(
            because: "Admins hold the highest privilege and must always have write access");
    }

    [Fact]
    public async Task HasWriteAccess_WhenUserHasNoMembershipInCompany_ReturnsFalse()
    {
        using var db = CreateDbContext();
        var company = new Company { Name = "Locked Company", LastUpdated = DateTime.UtcNow };
        db.Companies.Add(company);
        var user = new User
        {
            Name = "Outsider",
            ZitadelId = "outsider-1",
            Email = "out@example.com",
            LastUpdated = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var result = await new PermissionService(db).HasWriteAccessAsync("outsider-1", company.Id);

        result.Should().BeFalse(
            because: "A user with no CompanyUser record has no rights within that company");
    }

    // Permission check must be scoped to the specific companyId — a role in Company A grants nothing in Company B.
    [Fact]
    public async Task HasWriteAccess_WhenManagerOfDifferentCompany_ReturnsFalse()
    {
        using var db = CreateDbContext();
        var companyA = new Company { Name = "Company A", LastUpdated = DateTime.UtcNow };
        var companyB = new Company { Name = "Company B", LastUpdated = DateTime.UtcNow };
        db.Companies.AddRange(companyA, companyB);
        await db.SaveChangesAsync();

        var user = new User
        {
            Name = "Manager A",
            ZitadelId = "mgr-company-a",
            Email = "a@example.com",
            LastUpdated = DateTime.UtcNow
        };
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

        var result = await new PermissionService(db).HasWriteAccessAsync("mgr-company-a", companyB.Id);

        result.Should().BeFalse(
            because: "write access is scoped to a specific company — a role in Company A grants nothing in Company B");
    }
}
