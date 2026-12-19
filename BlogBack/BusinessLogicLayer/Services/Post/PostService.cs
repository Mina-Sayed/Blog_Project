using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BusinessLogicLayer.Services.Authorization;
using BusinessLogicLayer.Services.Upload;
using DataAccessLayer.Context;
using DataAccessLayer.DTOs.Medias;
using DataAccessLayer.DTOs.Pagenation;
using DataAccessLayer.DTOs.Posts;
using DataAccessLayer.Models;
using SharedLayer;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SharedLayer.Helpers;

namespace BusinessLogicLayer.Services.Post;

public class PostService : IPostService
{
    private readonly BlogDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUploadService _uploadService;

    public PostService(BlogDbContext context, IHttpContextAccessor httpContextAccessor, IUploadService uploadService)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _uploadService = uploadService;
    }

    public async Task<PostResponseDto> CreatePostAsync(CreatePostDto dto)
    {
        var authorId = PostAccess.GetUserId(_httpContextAccessor.HttpContext?.User);
        if (string.IsNullOrEmpty(authorId))
            throw new UnauthorizedAccessException("Authentication is required.");

        if (!await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            throw new InvalidOperationException("The selected category does not exist.");

        var slugBase = SlugHelper.Slugify(dto.Title);
        var post = new DataAccessLayer.Models.Post
        {
            Title = dto.Title,
            // Titles that slugify to nothing (e.g. Arabic-only) get a GUID
            // temp slug — never a shared literal — replaced with post-{id}
            // below once the id exists.
            Slug = string.IsNullOrEmpty(slugBase)
                ? TemporarySlug()
                : await EnsureUniqueSlugAsync(slugBase),
            Status = dto.Status,
            Content = dto.Content,
            CreatedAt = DateTime.UtcNow,
            CategoryId = dto.CategoryId,
            AuthorId = authorId,
            Medias = dto.Medias.Select(m => new DataAccessLayer.Models.Media
            {
                Url = m.Url,
                MediaType = m.MediaType
            }).ToList()
        };

        await _context.Posts.AddAsync(post);
        await SaveWithSlugRetryAsync(post, async () => string.IsNullOrEmpty(slugBase)
            ? TemporarySlug()
            : await EnsureUniqueSlugAsync(slugBase, post.Id));

        if (string.IsNullOrEmpty(slugBase))
        {
            post.Slug = await EnsureUniqueSlugAsync($"post-{post.Id}", post.Id);
            await SaveWithSlugRetryAsync(post,
                () => EnsureUniqueSlugAsync($"post-{post.Id}", post.Id));
        }

        var request = _httpContextAccessor.HttpContext?.Request;
        var baseUrl = $"{request?.Scheme}://{request?.Host}";
        var categoryName = await GetCategoryNameAsync(post.CategoryId);

        return MapToPostResponseDto(post, baseUrl, categoryName);
    }

    public async Task<PagedResult<PostResponseDto>> GetAllPostsAsync(GetPostsDto dto)
    {
        var query = VisiblePosts();

        if (dto.Status.HasValue) query = query.Where(e => e.Status == dto.Status.Value);

        if (dto.CategoryId.HasValue) query = query.Where(e => e.CategoryId == dto.CategoryId);

        var title = dto.Title?.Trim();
        if (!string.IsNullOrWhiteSpace(title))
        {
            var term = title.ToLower();
            query = query.Where(e => e.Title.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();

        var posts = await query
            .Include(p => p.Medias)
            .Include(p => p.Category)
            .OrderByDescending(p => p.CreatedAt)
            .Skip((dto.PageNumber - 1) * dto.PageSize)
            .Take(dto.PageSize)
            .ToListAsync();

        var request = _httpContextAccessor.HttpContext?.Request;
        var baseUrl = $"{request?.Scheme}://{request?.Host}";

        var postDtos = posts
            .Select(p => MapToPostResponseDto(p, baseUrl, p.Category?.Name))
            .ToList();

        return new PagedResult<PostResponseDto>
        {
            PageNumber = dto.PageNumber,
            PageSize = dto.PageSize,
            TotalCount = totalCount,
            Items = postDtos,
        };
    }

    public async Task<IReadOnlyList<string>> GetPublishedPostSlugsAsync()
    {
        return await _context.Posts
            .Where(p => p.Status == PostStatus.Published)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => p.Slug)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<PostResponseDto>> GetLatestPostsAsync(int count)
    {
        // Published only: drafts must never leak into the public RSS feed,
        // regardless of who (if anyone) is signed in.
        var posts = await _context.Posts
            .Where(p => p.Status == PostStatus.Published)
            .Include(p => p.Category)
            .OrderByDescending(p => p.CreatedAt)
            .Take(Math.Clamp(count, 1, 50))
            .ToListAsync();

        return posts
            .Select(p => new PostResponseDto
            {
                Id = p.Id,
                CategoryId = p.CategoryId,
                CategoryName = p.Category?.Name,
                AuthorId = p.AuthorId,
                Title = p.Title,
                Slug = p.Slug,
                Status = p.Status,
                Content = p.Content,
                CreatedAt = p.CreatedAt,
            })
            .ToList();
    }

    public async Task<PostResponseDto?> GetPostByIdAsync(int id)
    {
        var post = await _context.Posts
            .Include(p => p.Medias)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);

        // Drafts are invisible to everyone except their author and admins;
        // report them as not found so their existence does not leak.
        if (post == null || !CanView(post))
            return null;

        var request = _httpContextAccessor.HttpContext?.Request;
        var baseUrl = $"{request?.Scheme}://{request?.Host}";

        return MapToPostResponseDto(post, baseUrl, post.Category?.Name);
    }

    public async Task<PostResponseDto?> GetPostBySlugAsync(string slug)
    {
        var normalized = slug?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalized))
            return null;

        var post = await _context.Posts
            .Include(p => p.Medias)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == normalized);

        if (post == null || !CanView(post))
            return null;

        var request = _httpContextAccessor.HttpContext?.Request;
        var baseUrl = $"{request?.Scheme}://{request?.Host}";

        return MapToPostResponseDto(post, baseUrl, post.Category?.Name);
    }

    public async Task<PostResponseDto?> UpdatePostAsync(int id, UpdatePostDto dto)
    {
        var post = await _context.Posts
            .Include(p => p.Medias)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null)
            return null;

        PostAccess.EnsureCanModify(_httpContextAccessor.HttpContext?.User, post.AuthorId);

        if (dto.CategoryId.HasValue
            && dto.CategoryId.Value != post.CategoryId
            && !await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId.Value))
        {
            throw new InvalidOperationException("The selected category does not exist.");
        }

        var titleChanged = !string.Equals(post.Title, dto.Title, StringComparison.Ordinal);
        post.Title = dto.Title;
        post.Content = dto.Content;
        post.CategoryId = dto.CategoryId.HasValue ? dto.CategoryId.Value : post.CategoryId;
        if (dto.Status.HasValue)
            post.Status = dto.Status.Value;

        // The slug follows the title (there is no manual slug editing);
        // unchanged titles keep their slug so links stay stable.
        string? newSlugBase = null;
        if (titleChanged)
        {
            var slugBase = SlugHelper.Slugify(dto.Title);
            newSlugBase = string.IsNullOrEmpty(slugBase) ? $"post-{post.Id}" : slugBase;
            post.Slug = await EnsureUniqueSlugAsync(newSlugBase, post.Id);
        }

        _context.Posts.Update(post);
        if (newSlugBase is null)
        {
            await _context.SaveChangesAsync();
        }
        else
        {
            var slugBase = newSlugBase;
            await SaveWithSlugRetryAsync(post,
                () => EnsureUniqueSlugAsync(slugBase, post.Id));
        }

        var request = _httpContextAccessor.HttpContext?.Request;
        var baseUrl = $"{request?.Scheme}://{request?.Host}";
        var categoryName = await GetCategoryNameAsync(post.CategoryId);

        return MapToPostResponseDto(post, baseUrl, categoryName);
    }

    public async Task<bool> DeletePostAsync(int id)
    {
        var post = await _context.Posts
            .Include(p => p.Medias)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (post == null)
            return false;

        PostAccess.EnsureCanModify(_httpContextAccessor.HttpContext?.User, post.AuthorId);

        var uploadedFileUrls = post.Medias?
            .Select(m => m.Url)
            .ToList() ?? new List<string?>();

        _context.Posts.Remove(post);
        await _context.SaveChangesAsync();

        // Best-effort cleanup of files uploaded through /api/Upload; external
        // media URLs are skipped inside TryDeleteUploadedFile.
        foreach (var url in uploadedFileUrls)
        {
            _uploadService.TryDeleteUploadedFile(url);
        }

        return true;
    }

    /// <summary>
    /// Posts the current caller may see: published posts for everyone, plus
    /// their own drafts for signed-in authors, and everything for admins.
    /// </summary>
    private IQueryable<DataAccessLayer.Models.Post> VisiblePosts()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.IsInRole(AppRoles.Admin) == true)
            return _context.Posts.AsQueryable();

        var userId = PostAccess.GetUserId(user);
        return _context.Posts.Where(p =>
            p.Status == PostStatus.Published
            || (userId != null && p.AuthorId == userId));
    }

    private bool CanView(DataAccessLayer.Models.Post post)
    {
        if (post.Status == PostStatus.Published)
            return true;

        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.IsInRole(AppRoles.Admin) == true)
            return true;

        var userId = PostAccess.GetUserId(user);
        return userId != null && post.AuthorId == userId;
    }

    /// <summary>
    /// Returns <paramref name="slugBase"/> if free, otherwise appends -2, -3, ...
    /// An empty base (title slugified to nothing) starts from "post".
    /// </summary>
    private static string TemporarySlug() => $"post-{Guid.NewGuid():N}";

    /// <summary>
    /// Saves, and if a concurrent insert won the slug unique index between
    /// our uniqueness check and the save, retries once with the next slug.
    /// Other update failures are not retried.
    /// </summary>
    private async Task SaveWithSlugRetryAsync(
        DataAccessLayer.Models.Post post, Func<Task<string>> nextSlug)
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsSlugUniqueViolation(ex))
        {
            post.Slug = await nextSlug();
            await _context.SaveChangesAsync();
        }
    }

    private static bool IsSlugUniqueViolation(DbUpdateException ex) =>
        ex.InnerException?.Message.Contains("Slug", StringComparison.OrdinalIgnoreCase) == true;

    private async Task<string> EnsureUniqueSlugAsync(string slugBase, int? excludePostId = null)
    {
        var baseSlug = string.IsNullOrEmpty(slugBase) ? "post" : slugBase;
        var candidate = baseSlug;
        var suffix = 2;

        while (await _context.Posts.AnyAsync(p =>
                   p.Slug == candidate
                   && (excludePostId == null || p.Id != excludePostId.Value)))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    private async Task<string?> GetCategoryNameAsync(int categoryId)
    {
        return await _context.Categories
            .Where(c => c.Id == categoryId)
            .Select(c => c.Name)
            .FirstOrDefaultAsync();
    }

    private static PostResponseDto MapToPostResponseDto(
        DataAccessLayer.Models.Post post,
        string baseUrl,
        string? categoryName)
    {
        return new PostResponseDto
        {
            Id = post.Id,
            CategoryId = post.CategoryId,
            CategoryName = categoryName,
            AuthorId = post.AuthorId,
            Title = post.Title,
            Slug = post.Slug,
            Status = post.Status,
            Content = post.Content,
            CreatedAt = post.CreatedAt,
            Medias = post.Medias!.Select(m => new MediaResponseDto
            {
                Id = m.Id,
                Url = PublicHelperShared.IsGuidFileName(m.Url)
                    ? $"{baseUrl}/api/Upload/download/{m.Url}"
                    : m.Url ?? string.Empty,
                MediaType = m.MediaType
            }).ToList()
        };
    }

}
