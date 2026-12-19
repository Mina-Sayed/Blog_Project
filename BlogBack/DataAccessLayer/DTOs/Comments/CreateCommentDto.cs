using System.ComponentModel.DataAnnotations;

namespace DataAccessLayer.DTOs.Comments;

public class CreateCommentDto
{
    [Required(ErrorMessage = "Comment content is required")]
    [StringLength(2000, ErrorMessage = "Comment must not exceed 2000 characters")]
    public string Content { get; set; } = string.Empty;
}
