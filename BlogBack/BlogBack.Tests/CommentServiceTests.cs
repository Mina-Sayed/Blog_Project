using BusinessLogicLayer.Services.Comment;
using DataAccessLayer.Context;
using DataAccessLayer.DTOs.Comments;
using DataAccessLayer.DTOs.Pagenation;
using DataAccessLayer.Models;
using SharedLayer;

namespace BlogBack.Tests;

public class CommentServiceTests
{
    private readonly BlogDbContext _context;
    private readonly DataAccessLayer.Models.Post _post;

    public CommentServiceTests()
    {
        _context = TestDb.CreateContext();

        var category = new Category { Name = "Tech" };
        _context.Categories.Add(category);
        _context.Users.AddRange(
            new ApplicationUser
            {
                Id = "author-1",
                UserName = "author1@example.test",
                Email = "author1@example.test",
                FirstName = "Fatma",
                LastName = "Adel",
            },
            new ApplicationUser
            {
                Id = "author-2",
                UserName = "author2@example.test",
                Email = "author2@example.test",
            },
            new ApplicationUser
            {
                Id = "admin-1",
                UserName = "admin@example.test",
                Email = "admin@example.test",
                FirstName = "Admin",
            });
        _context.SaveChanges();

        _post = new DataAccessLayer.Models.Post
        {
            Title = "Hello",
            Content = "World",
            CategoryId = category.Id,
            AuthorId = "author-1",
            CreatedAt = DateTime.UtcNow,
        };
        _context.Posts.Add(_post);
        _context.SaveChanges();
    }

    private CommentService ServiceFor(string? userId = null, params string[] roles) =>
        new(_context, TestHttp.AccessorForUser(userId, roles));

    private Comment SeedComment(string authorId, string content, DateTime? createdAt = null)
    {
        var comment = new Comment
        {
            PostId = _post.Id,
            AuthorId = authorId,
            Content = content,
            CreatedAt = createdAt ?? DateTime.UtcNow,
        };
        _context.Comments.Add(comment);
        _context.SaveChanges();
        return comment;
    }

    [Fact]
    public async Task CreateCommentAsync_Requires_AuthenticatedUser()
    {
        var service = ServiceFor(); // anonymous

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.CreateCommentAsync(_post.Id, new CreateCommentDto { Content = "Hi" }));
    }

    [Fact]
    public async Task CreateCommentAsync_MissingPost_Throws()
    {
        var service = ServiceFor("author-1");

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.CreateCommentAsync(9999, new CreateCommentDto { Content = "Hi" }));
    }

    [Fact]
    public async Task CreateCommentAsync_Saves_WithDisplayName_NotEmail()
    {
        var service = ServiceFor("author-1");

        var result = await service.CreateCommentAsync(
            _post.Id, new CreateCommentDto { Content = "  Nice post  " });

        Assert.Equal("Nice post", result.Content);
        Assert.Equal("Fatma Adel", result.AuthorName);
        Assert.DoesNotContain("@", result.AuthorName);
        Assert.Equal(_post.Id, result.PostId);
    }

    [Fact]
    public async Task CreateCommentAsync_FallsBackToReader_WhenNoName()
    {
        var service = ServiceFor("author-2"); // UserName is the email; no first/last name

        var result = await service.CreateCommentAsync(
            _post.Id, new CreateCommentDto { Content = "Hello" });

        Assert.Equal("Reader", result.AuthorName);
    }

    [Fact]
    public async Task GetCommentsAsync_OldestFirst_WithPagination()
    {
        var now = DateTime.UtcNow;
        SeedComment("author-1", "third", now.AddMinutes(2));
        SeedComment("author-1", "first", now);
        SeedComment("author-2", "second", now.AddMinutes(1));

        var page = await ServiceFor().GetCommentsAsync(
            _post.Id, new PaginationParams { PageNumber = 1, PageSize = 2 });

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(new[] { "first", "second" }, page.Items.Select(c => c.Content));
    }

    [Fact]
    public async Task GetCommentsAsync_MissingPost_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => ServiceFor().GetCommentsAsync(9999, new PaginationParams()));
    }

    [Fact]
    public async Task UpdateCommentAsync_OwnComment_Succeeds()
    {
        var comment = SeedComment("author-1", "before");

        var result = await ServiceFor("author-1").UpdateCommentAsync(
            _post.Id, comment.Id, new UpdateCommentDto { Content = "after" });

        Assert.NotNull(result);
        Assert.Equal("after", result!.Content);
        Assert.NotNull(result.UpdatedAt);
    }

    [Fact]
    public async Task UpdateCommentAsync_OtherUsersComment_Throws_EvenForAdmin()
    {
        var comment = SeedComment("author-1", "mine");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => ServiceFor("author-2").UpdateCommentAsync(
                _post.Id, comment.Id, new UpdateCommentDto { Content = "hijack" }));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => ServiceFor("admin-1", AppRoles.Admin).UpdateCommentAsync(
                _post.Id, comment.Id, new UpdateCommentDto { Content = "moderated" }));
    }

    [Fact]
    public async Task DeleteCommentAsync_OwnComment_Succeeds()
    {
        var comment = SeedComment("author-1", "bye");

        var deleted = await ServiceFor("author-1").DeleteCommentAsync(_post.Id, comment.Id);

        Assert.True(deleted);
        Assert.Empty(_context.Comments);
    }

    [Fact]
    public async Task DeleteCommentAsync_OtherUsersComment_Throws()
    {
        var comment = SeedComment("author-1", "mine");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => ServiceFor("author-2").DeleteCommentAsync(_post.Id, comment.Id));
    }

    [Fact]
    public async Task DeleteCommentAsync_AdminCanDeleteAny()
    {
        var comment = SeedComment("author-1", "spam");

        var deleted = await ServiceFor("admin-1", AppRoles.Admin)
            .DeleteCommentAsync(_post.Id, comment.Id);

        Assert.True(deleted);
    }

    [Fact]
    public async Task DeleteCommentAsync_MissingComment_ReturnsFalse()
    {
        var deleted = await ServiceFor("author-1").DeleteCommentAsync(_post.Id, 9999);

        Assert.False(deleted);
    }

    private DataAccessLayer.Models.Post SeedDraft()
    {
        var draft = new DataAccessLayer.Models.Post
        {
            Title = "Draft",
            Slug = "draft",
            Status = PostStatus.Draft,
            Content = "Secret",
            CategoryId = _post.CategoryId,
            AuthorId = "author-1",
            CreatedAt = DateTime.UtcNow,
        };
        _context.Posts.Add(draft);
        _context.SaveChanges();
        return draft;
    }

    [Fact]
    public async Task GetCommentsAsync_Draft_GuestAndOtherAuthor_GetNotFound()
    {
        var draft = SeedDraft();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => ServiceFor().GetCommentsAsync(draft.Id, new PaginationParams()));
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => ServiceFor("author-2").GetCommentsAsync(draft.Id, new PaginationParams()));
    }

    [Fact]
    public async Task GetCommentsAsync_Draft_AuthorAndAdmin_CanRead()
    {
        var draft = SeedDraft();

        var authorView = await ServiceFor("author-1")
            .GetCommentsAsync(draft.Id, new PaginationParams());
        Assert.Empty(authorView.Items);

        var adminView = await ServiceFor("admin-1", AppRoles.Admin)
            .GetCommentsAsync(draft.Id, new PaginationParams());
        Assert.Empty(adminView.Items);
    }

    [Fact]
    public async Task CreateCommentAsync_Draft_OtherAuthor_GetsNotFound()
    {
        var draft = SeedDraft();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => ServiceFor("author-2").CreateCommentAsync(
                draft.Id, new CreateCommentDto { Content = "Hi" }));
        Assert.Empty(_context.Comments);
    }

    [Fact]
    public async Task CreateCommentAsync_Draft_AuthorAndAdmin_CanComment()
    {
        var draft = SeedDraft();

        var byAuthor = await ServiceFor("author-1").CreateCommentAsync(
            draft.Id, new CreateCommentDto { Content = "note to self" });
        Assert.Equal(draft.Id, byAuthor.PostId);

        var byAdmin = await ServiceFor("admin-1", AppRoles.Admin).CreateCommentAsync(
            draft.Id, new CreateCommentDto { Content = "review note" });
        Assert.Equal(draft.Id, byAdmin.PostId);
    }

    [Fact]
    public async Task Comments_PublishedPost_UnaffectedForGuestAndAuthor()
    {
        SeedComment("author-1", "public");

        var guestView = await ServiceFor()
            .GetCommentsAsync(_post.Id, new PaginationParams());
        Assert.Single(guestView.Items);

        var created = await ServiceFor("author-2").CreateCommentAsync(
            _post.Id, new CreateCommentDto { Content = "nice post" });
        Assert.Equal(_post.Id, created.PostId);
    }
}
