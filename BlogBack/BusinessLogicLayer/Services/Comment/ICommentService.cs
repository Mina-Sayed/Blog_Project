using System.Threading.Tasks;
using DataAccessLayer.DTOs.Comments;
using DataAccessLayer.DTOs.Pagenation;

namespace BusinessLogicLayer.Services.Comment;

public interface ICommentService
{
    /// <summary>Oldest-first thread page for a post. Throws when the post does not exist.</summary>
    Task<PagedResult<CommentResponseDto>> GetCommentsAsync(int postId, PaginationParams pagination);

    Task<CommentResponseDto> CreateCommentAsync(int postId, CreateCommentDto dto);

    /// <summary>Only the comment author may edit. Returns null when post/comment is missing.</summary>
    Task<CommentResponseDto?> UpdateCommentAsync(int postId, int commentId, UpdateCommentDto dto);

    /// <summary>Comment author or an Admin may delete. False when post/comment is missing.</summary>
    Task<bool> DeleteCommentAsync(int postId, int commentId);
}
