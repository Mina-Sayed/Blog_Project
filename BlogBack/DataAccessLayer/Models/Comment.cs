using System;

namespace DataAccessLayer.Models;

public class Comment
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public string AuthorId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Post Post { get; set; } = null!;
    public ApplicationUser Author { get; set; } = null!;
}
