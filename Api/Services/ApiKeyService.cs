using Api.DAL;
using Api.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Api.Services
{
    public class ApiKeyService
    {
        // "co_live_" prefix makes leaked keys instantly recognisable in logs or
        // source code, following the convention used by Stripe, GitHub, etc.
        private const string KeyPrefix = "co_live_";

        // Length of the prefix stored in the DB for fast indexed lookup:
        // "co_live_" (8) + first 8 random chars = 16 chars total.
        private const int StoredPrefixLength = 16;

        private readonly VesselDbContext _db;

        public ApiKeyService(VesselDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Generates a new API key, persists its SHA-256 hash, and returns the
        /// raw key exactly once. The caller must deliver it to the client — it
        /// cannot be recovered afterwards.
        /// </summary>
        public async Task<string> CreateAsync(string clientName, int? companyId = null, DateTime? expiresAt = null)
        {
            // 32 bytes = 256 bits of CSPRNG entropy — brute force is infeasible
            // regardless of whether the hash is ever obtained by an attacker.
            var randomBytes = RandomNumberGenerator.GetBytes(32);

            // URL-safe base64 (no padding) so the key survives HTTP headers and logs.
            var token = Convert.ToBase64String(randomBytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

            var rawKey = $"{KeyPrefix}{token}";
            var prefix = rawKey[..StoredPrefixLength];
            var keyHash = HashKey(rawKey);

            _db.ApiKeys.Add(new ApiKey
            {
                Prefix = prefix,
                KeyHash = keyHash,
                ClientName = clientName,
                CompanyId = companyId,
                ExpiresAt = expiresAt,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            });

            await _db.SaveChangesAsync();

            return rawKey;
        }

        public async Task<bool> RevokeAsync(int id)
        {
            var key = await _db.ApiKeys.FindAsync(id);
            if (key == null) return false;

            key.IsActive = false;
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<IReadOnlyList<ApiKeySummary>> ListAsync()
        {
            return await _db.ApiKeys
                .OrderByDescending(k => k.CreatedAt)
                .Select(k => new ApiKeySummary(k.Id, k.Prefix, k.ClientName, k.CompanyId, k.IsActive, k.CreatedAt, k.ExpiresAt, k.LastUsedAt))
                .ToListAsync();
        }

        internal static string HashKey(string rawKey) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey)));

        internal static int PrefixLength => 16;
    }

    // Read-only projection — never exposes KeyHash or the raw key.
    public record ApiKeySummary(
        int Id,
        string Prefix,
        string ClientName,
        int? CompanyId,
        bool IsActive,
        DateTime CreatedAt,
        DateTime? ExpiresAt,
        DateTime? LastUsedAt);
}
