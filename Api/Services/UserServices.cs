using Api.Models;
using Api.DAL;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Api.Services;

public class UserServices
{
    private readonly VesselDbContext _dbContext;
    private readonly ILogger<UserServices> _logger;

    public UserServices(VesselDbContext dbContext, ILogger<UserServices> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<User?> GetOrCreateUserAsync(ClaimsPrincipal principal, string? fallbackEmail = null, string? fallbackName = null)
    {
        var authId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(authId))
        {
            throw new UnauthorizedAccessException("User is not authenticated (No AuthID found).");
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.ZitadelId == authId);
        if (user != null) return user;

        // First login: provision a local profile from the JWT claims (JIT provisioning)
        _logger.LogInformation("Creating local profile for new user (ZitadelId: {AuthId})", authId);

        var email = principal.FindFirst(ClaimTypes.Email)?.Value ?? fallbackEmail ?? "unknown@example.com";
        var name = principal.FindFirst(ClaimTypes.Name)?.Value ?? fallbackName ?? "Unknown User";

        user = new User
        {
            ZitadelId = authId,
            Email = email,
            Name = name,
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();
        return user;
    }
}