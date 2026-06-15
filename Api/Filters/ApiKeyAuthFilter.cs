using Api.DAL;
using Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Api.Filters
{
    public class ApiKeyAuthFilter : IAsyncActionFilter
    {
        private const string HeaderName = "X-Api-Key";

        private readonly VesselDbContext _db;
        private readonly ILogger<ApiKeyAuthFilter> _logger;

        public ApiKeyAuthFilter(VesselDbContext db, ILogger<ApiKeyAuthFilter> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (!context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var headerValues))
            {
                context.Result = new UnauthorizedObjectResult(new { Error = "API key is missing." });
                return;
            }

            var rawKey = headerValues.ToString();

            // Reject immediately if the key is too short to even contain a valid prefix.
            if (rawKey.Length <= ApiKeyService.PrefixLength)
            {
                context.Result = new UnauthorizedObjectResult(new { Error = "Invalid API key format." });
                return;
            }

            // Use the prefix as an indexed lookup to find the candidate row.
            // This avoids a full table scan while leaking nothing about the secret.
            var prefix = rawKey[..ApiKeyService.PrefixLength];

            var candidate = await _db.ApiKeys
                .Where(k => k.Prefix == prefix
                         && k.IsActive
                         && (k.ExpiresAt == null || k.ExpiresAt > DateTime.UtcNow))
                .FirstOrDefaultAsync();

            // Hash the presented key and compare with FixedTimeEquals to prevent
            // timing attacks — an attacker cannot infer partial matches from response time.
            var incomingHash = Convert.FromHexString(ApiKeyService.HashKey(rawKey));
            var storedHash   = candidate != null ? Convert.FromHexString(candidate.KeyHash) : new byte[32];

            if (candidate == null || !CryptographicOperations.FixedTimeEquals(incomingHash, storedHash))
            {
                _logger.LogWarning(
                    "API key authentication failed — prefix: {Prefix}, path: {Path}",
                    prefix,
                    context.HttpContext.Request.Path);

                context.Result = new UnauthorizedObjectResult(new { Error = "Invalid API key." });
                return;
            }

            // Attach client identity to the request so controllers can use it downstream.
            context.HttpContext.Items["ApiKeyClientName"] = candidate.ClientName;
            context.HttpContext.Items["ApiKeyCompanyId"]  = candidate.CompanyId;

            candidate.LastUsedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            await next();
        }
    }
}
