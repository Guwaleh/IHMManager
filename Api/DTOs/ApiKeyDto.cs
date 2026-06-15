namespace Api.DTOs
{
    public record GenerateApiKeyRequest(
        string ClientName,
        int? CompanyId,
        DateTime? ExpiresAt);
}
