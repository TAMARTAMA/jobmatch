namespace JobMatch.Api.Models;

public class DocumentEmbedding
{
    public int Id { get; set; }
    public string SourceType { get; set; } = "";   // "Job" או "Resume"
    public int SourceId { get; set; }
    public string Model { get; set; } = "";
    public string ContentHash { get; set; } = "";  // כדי לדעת אם הטקסט השתנה
    public byte[] Vector { get; set; } = [];
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}