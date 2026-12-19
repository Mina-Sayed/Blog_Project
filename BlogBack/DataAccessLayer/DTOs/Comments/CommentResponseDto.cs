using System;

namespace DataAccessLayer.DTOs.Comments;

public class CommentResponseDto
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public string AuthorId { get; set; } = string.Empty;

    /// <summary>Display name only — never the author's email address.</summary>
    public string AuthorName { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
