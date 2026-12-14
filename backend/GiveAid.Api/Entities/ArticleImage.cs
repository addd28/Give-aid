namespace GiveAid.Api.Entities;

// Unbound uploads belong to their admin until a campaign save atomically attaches them.
public sealed class ArticleImage
{
    public int Id { get; set; }
    public string ImageUrl { get; set; } = "";
    public int? ProgrammeId { get; set; }
    public int? EditorialPostId { get; set; }
    public int UploadedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Programme? Programme { get; set; }
}
