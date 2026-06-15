namespace Api.Models
{
    public class ApiKey
    {
        public int Id { get; set; }

        // First 16 chars of the raw key (e.g. "co_live_AbCdEfGh").
        // Stored plain and indexed so the DB can find the candidate row in O(log n)
        // without scanning every hash. Safe to store because it reveals nothing
        // about the secret portion that follows.
        public required string Prefix { get; set; }

        // SHA-256 hex digest of the full raw key. Never the raw key itself.
        public required string KeyHash { get; set; }

        public required string ClientName { get; set; }

        public int? CompanyId { get; set; }
        public Company? Company { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Null = does not expire.
        public DateTime? ExpiresAt { get; set; }

        // Updated on each successful authentication — useful for detecting stale keys.
        public DateTime? LastUsedAt { get; set; }
    }
}
