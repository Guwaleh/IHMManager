namespace Api.DTOs;
public class UpdateDocumentsDto
{
    public int ComponentId { get; set; }
    public string? DeletedIds { get; set; } // Received as a JSON string from frontend
    public List<IFormFile>? SdocNew { get; set; }
    public List<IFormFile>? MdNew { get; set; }
    public List<IFormFile>? OtherNew { get; set; }
}