using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BusinessLogicLayer.Services.Authorization;
using DataAccessLayer.Context;
using DataAccessLayer.DTOs.Comments;
using DataAccessLayer.DTOs.Pagenation;
using DataAccessLayer.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SharedLayer;

namespace BusinessLogicLayer.Services.Comment;

public class CommentService : ICommentService
{
    private readonly BlogDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CommentService(BlogDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<PagedResult<CommentResponseDto>> GetCommentsAsync(int postId, PaginationParams pagination)
    {
        await EnsurePostVisibleAsync(postId);

        var query = _context.Comments
            .AsNoTracking()
            .Where(c => c.PostId == postId);

        var totalCount = await query.CountAsync();

        // Oldest first so the thread reads top-to-bottom like a conversation.
        var comments = await query
            .Include(c => c.Author)
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Skip((pagination.PageNumber - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync();

        return new PagedResult<CommentResponseDto>
        {
            PageNumber = pagination.PageNumber,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
            Items = comments.Select(MapToDto).ToList(),
        };
    }

    public async Task<CommentResponseDto> CreateCommentAsync(int postId, CreateCommentDto dto)
    {
        var authorId = PostAccess.GetUserId(_httpContextAccessor.HttpContext?.User);
        if (string.IsNullOrEmpty(authorId))
            throw new UnauthorizedAccessException("Authentication is required.");

        await EnsurePostVisibleAsync(postId);

        var comment = new DataAccessLayer.Models.Comment
        {
            PostId = postId,
            AuthorId = authorId,
            Content = dto.Content.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

        await _context.Comments.AddAsync(comment);
        await _context.SaveChangesAsync();

        comment.Author = await _context.Users.FindAsync(authorId)
            ?? new ApplicationUser { Id = authorId };
        return MapToDto(comment);
    }

    public async Task<CommentResponseDto?> UpdateCommentAsync(int postId, int commentId, UpdateCommentDto dto)
    {
        var comment = await _context.Comments
            .Include(c => c.Author)
            .FirstOrDefaultAsync(c => c.Id == commentId && c.PostId == postId);
        if (comment == null)
            return null;

        // Editing is author-only; Admins moderate by deleting, not rewriting.
        var userId = PostAccess.GetUserId(_httpContextAccessor.HttpContext?.User);
        if (string.IsNullOrEmpty(userId) || comment.AuthorId != userId)
            throw new UnauthorizedAccessException("You can only edit your own comments.");

        comment.Content = dto.Content.Trim();
        comment.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return MapToDto(comment);
    }

    public async Task<bool> DeleteCommentAsync(int postId, int commentId)
    {
        var comment = await _context.Comments
            .FirstOrDefaultAsync(c => c.Id == commentId && c.PostId == postId);
        if (comment == null)
            return false;

        var user = _httpContextAccessor.HttpContext?.User;
        var userId = PostAccess.GetUserId(user);
        if (string.IsNullOrEmpty(userId)
            || (comment.AuthorId != userId && user?.IsInRole(AppRoles.Admin) != true))
            throw new UnauthorizedAccessException("You can only delete your own comments.");

        _context.Comments.Remove(comment);
        await _context.SaveChangesAsync();
        return true;
    }


    // Drafts are invisible to everyone except the post author and Admins
    // (same rule as PostService.CanView). A draft the caller cannot view is
    // reported as not found so its existence and thread do not leak.
    // Update/delete keep their existing author/Admin authz: editing or
    // deleting your own comment on a since-unpublished post stays allowed.
    private async Task EnsurePostVisibleAsync(int postId)
    {
        var post = await _context.Posts
            .AsNoTracking()
            .Where(p => p.Id == postId)
            .Select(p => new { p.Status, p.AuthorId })
            .FirstOrDefaultAsync();

        if (post == null || !CanView(post.Status, post.AuthorId))
            throw new KeyNotFoundException("Post not found.");
    }

    private bool CanView(PostStatus status, string? authorId)
    {
        if (status == PostStatus.Published)
            return true;

        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.IsInRole(AppRoles.Admin) == true)
            return true;

        var userId = PostAccess.GetUserId(user);
        return userId != null && authorId == userId;
    }

    private static CommentResponseDto MapToDto(DataAccessLayer.Models.Comment comment)
    {
        return new CommentResponseDto
        {
            Id = comment.Id,
            PostId = comment.PostId,
            AuthorId = comment.AuthorId,
            AuthorName = DisplayName(comment.Author),
            Content = comment.Content,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt,
        };
    }

    // UserName holds the email address in this app, so it must never be
    // exposed as a display name.
    private static string DisplayName(ApplicationUser? author)
    {
        var fullName = string.Join(" ", new[] { author?.FirstName, author?.LastName }
            .Where(part => !string.IsNullOrWhiteSpace(part))).Trim();
        if (!string.IsNullOrEmpty(fullName))
            return fullName;

        var userName = author?.UserName;
        if (!string.IsNullOrWhiteSpace(userName) && !userName.Contains('@'))
            return userName;

        return "Reader";
    }
}
