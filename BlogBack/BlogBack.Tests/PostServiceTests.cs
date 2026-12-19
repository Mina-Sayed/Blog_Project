using BusinessLogicLayer.Services.Post;
using DataAccessLayer.Context;
using DataAccessLayer.DTOs.Medias;
using DataAccessLayer.DTOs.Posts;
using DataAccessLayer.Models;
using Microsoft.EntityFrameworkCore;
using SharedLayer;

namespace BlogBack.Tests;

public class PostServiceTests
{
    private readonly BlogDbContext _context;
    private readonly FakeUploadService _uploadService;
    private readonly Category _category;

    public PostServiceTests()
    {
        _context = TestDb.CreateContext();
        _category = new Category { Name = "Tech" };
        _context.Categories.Add(_category);
        _context.SaveChanges();
        _uploadService = new FakeUploadService();
    }

    private PostService ServiceFor(string? userId = null, params string[] roles) =>
        new(_context, TestHttp.AccessorForUser(userId, roles), _uploadService);

    private int _seedCount;

    private DataAccessLayer.Models.Post SeedPost(
        string authorId = "author-1",
        PostStatus status = PostStatus.Published,
        string title = "Hello")
    {
        _seedCount++;
        var post = new DataAccessLayer.Models.Post
        {
            Title = title,
            Slug = $"seeded-post-{_seedCount}",
            Status = status,
            Content = "World",
            CategoryId = _category.Id,
            AuthorId = authorId,
            CreatedAt = DateTime.UtcNow,
            Medias = new List<Media>
            {
                new() { Url = "https://example.com/ext.png", MediaType = "Image" },
            },
        };
        _context.Posts.Add(post);
        _context.SaveChanges();
        return post;
    }

    [Fact]
    public async Task CreatePostAsync_Requires_AuthenticatedUser()
    {
        var service = ServiceFor(); // anonymous
        var dto = new CreatePostDto { Title = "T", CategoryId = _category.Id };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreatePostAsync(dto));
    }

    [Fact]
    public async Task CreatePostAsync_Rejects_UnknownCategory()
    {
        var service = ServiceFor("author-1");
        var dto = new CreatePostDto { Title = "T", CategoryId = 9999 };

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreatePostAsync(dto));
        Assert.Contains("category", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreatePostAsync_Saves_WithAuthorId()
    {
        var service = ServiceFor("author-1");
        var dto = new CreatePostDto { Title = "New Post", Content = "Body", CategoryId = _category.Id };

        var result = await service.CreatePostAsync(dto);

        Assert.Equal("author-1", result.AuthorId);
        Assert.Equal("Tech", result.CategoryName);
    }

    [Fact]
    public async Task UpdatePostAsync_Rejects_NonOwner()
    {
        var post = SeedPost("author-1");
        var service = ServiceFor("author-2");
        var dto = new UpdatePostDto { Title = "Hijacked" };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdatePostAsync(post.Id, dto));
    }

    [Fact]
    public async Task UpdatePostAsync_Allows_AdminOnOthersPost()
    {
        var post = SeedPost("author-1");
        var service = ServiceFor("admin-1", AppRoles.Admin);
        var dto = new UpdatePostDto { Title = "Admin edit" };

        var result = await service.UpdatePostAsync(post.Id, dto);

        Assert.Equal("Admin edit", result?.Title);
    }

    [Fact]
    public async Task DeletePostAsync_Deletes_AndCleansUploadedMedia()
    {
        var post = SeedPost("author-1");
        var guidMedia = new Media
        {
            Url = Guid.NewGuid().ToString("N") + ".png",
            MediaType = "Image",
            PostId = post.Id,
        };
        _context.Medias.Add(guidMedia);
        _context.SaveChanges();

        var service = ServiceFor("author-1");
        var deleted = await service.DeletePostAsync(post.Id);

        Assert.True(deleted);
        Assert.Empty(await _context.Posts.Where(p => p.Id == post.Id).ToListAsync());
        // Only the GUID-named file should reach the upload service.
        Assert.Contains(guidMedia.Url, _uploadService.DeletedUrls);
    }

    [Fact]
    public async Task GetPublishedPostSlugsAsync_ReturnsOnlyPublishedSlugs()
    {
        SeedPost();
        SeedPost(status: PostStatus.Draft);

        var service = ServiceFor();
        var slugs = await service.GetPublishedPostSlugsAsync();

        Assert.Single(slugs);
        Assert.Equal("seeded-post-1", slugs[0]);
    }

    [Fact]
    public async Task CreatePostAsync_GeneratesSlugFromTitle()
    {
        var service = ServiceFor("author-1");
        var dto = new CreatePostDto { Title = "Hello, Brave New World!", CategoryId = _category.Id };

        var result = await service.CreatePostAsync(dto);

        Assert.Equal("hello-brave-new-world", result.Slug);
        Assert.Equal(PostStatus.Published, result.Status);
    }

    [Fact]
    public async Task CreatePostAsync_MakesDuplicateSlugsUnique()
    {
        var service = ServiceFor("author-1");
        var first = await service.CreatePostAsync(
            new CreatePostDto { Title = "Same Title", CategoryId = _category.Id });
        var second = await service.CreatePostAsync(
            new CreatePostDto { Title = "Same Title", CategoryId = _category.Id });

        Assert.Equal("same-title", first.Slug);
        Assert.Equal("same-title-2", second.Slug);
    }

    [Fact]
    public async Task CreatePostAsync_ArabicTitle_FallsBackToPostIdSlug()
    {
        var service = ServiceFor("author-1");
        var dto = new CreatePostDto { Title = "مقال بالعربية", CategoryId = _category.Id };

        var result = await service.CreatePostAsync(dto);

        Assert.Equal($"post-{result.Id}", result.Slug);
    }

    [Fact]
    public async Task CreatePostAsync_DraftIsHiddenFromGuestsAndOtherAuthors()
    {
        var author = ServiceFor("author-1");
        var created = await author.CreatePostAsync(new CreatePostDto
        {
            Title = "Secret Draft",
            CategoryId = _category.Id,
            Status = PostStatus.Draft,
        });

        Assert.Equal(PostStatus.Draft, created.Status);
        Assert.Null(await ServiceFor().GetPostByIdAsync(created.Id));
        Assert.Null(await ServiceFor().GetPostBySlugAsync(created.Slug));
        Assert.Null(await ServiceFor("author-2").GetPostByIdAsync(created.Id));
        Assert.NotNull(await ServiceFor("author-1").GetPostByIdAsync(created.Id));
        Assert.NotNull(await ServiceFor("admin-1", AppRoles.Admin).GetPostByIdAsync(created.Id));

        var guestList = await ServiceFor().GetAllPostsAsync(new GetPostsDto());
        Assert.DoesNotContain(guestList.Items, p => p.Id == created.Id);

        var authorList = await ServiceFor("author-1").GetAllPostsAsync(new GetPostsDto());
        Assert.Contains(authorList.Items, p => p.Id == created.Id);

        var adminList = await ServiceFor("admin-1", AppRoles.Admin)
            .GetAllPostsAsync(new GetPostsDto());
        Assert.Contains(adminList.Items, p => p.Id == created.Id);
    }

    [Fact]
    public async Task GetAllPostsAsync_StatusFilter_AppliesWithinVisibility()
    {
        SeedPost();
        SeedPost(status: PostStatus.Draft);

        var guestDrafts = await ServiceFor()
            .GetAllPostsAsync(new GetPostsDto { Status = PostStatus.Draft });
        Assert.Empty(guestDrafts.Items);

        var authorDrafts = await ServiceFor("author-1")
            .GetAllPostsAsync(new GetPostsDto { Status = PostStatus.Draft });
        Assert.Single(authorDrafts.Items);
    }

    [Fact]
    public async Task UpdatePostAsync_RegeneratesSlugOnlyWhenTitleChanges()
    {
        var service = ServiceFor("author-1");
        var created = await service.CreatePostAsync(
            new CreatePostDto { Title = "First Title", CategoryId = _category.Id });

        var unchanged = await service.UpdatePostAsync(created.Id,
            new UpdatePostDto { Title = "First Title", Content = "Edited" });
        Assert.Equal("first-title", unchanged?.Slug);

        var renamed = await service.UpdatePostAsync(created.Id,
            new UpdatePostDto { Title = "Second Title", Content = "Edited" });
        Assert.Equal("second-title", renamed?.Slug);
    }

    [Fact]
    public async Task UpdatePostAsync_CanPublishDraft_AndUnpublish()
    {
        var post = SeedPost(status: PostStatus.Draft);
        var service = ServiceFor("author-1");

        var published = await service.UpdatePostAsync(post.Id,
            new UpdatePostDto { Title = post.Title, Status = PostStatus.Published });
        Assert.Equal(PostStatus.Published, published?.Status);
        Assert.NotNull(await ServiceFor().GetPostByIdAsync(post.Id));

        // Recreate the author service: HttpContextAccessor is AsyncLocal-backed,
        // so the guest ServiceFor() call above replaced the ambient user.
        var unpublished = await ServiceFor("author-1").UpdatePostAsync(post.Id,
            new UpdatePostDto { Title = post.Title, Status = PostStatus.Draft });
        Assert.Equal(PostStatus.Draft, unpublished?.Status);
        Assert.Null(await ServiceFor().GetPostByIdAsync(post.Id));
    }

    [Fact]
    public async Task GetPostBySlugAsync_ReturnsPublishedPost()
    {
        var post = SeedPost();
        var service = ServiceFor();

        var result = await service.GetPostBySlugAsync(post.Slug.ToUpperInvariant());

        Assert.Equal(post.Id, result?.Id);
    }

    [Fact]
    public async Task GetAllPostsAsync_Paginates_AndFilters()
    {
        SeedPost();
        SeedPost();

        var service = ServiceFor();
        var page = await service.GetAllPostsAsync(new GetPostsDto { PageNumber = 1, PageSize = 1 });

        Assert.Equal(1, page.Items.Count());
        Assert.Equal(2, page.TotalCount);
    }

    [Fact]
    public async Task GetLatestPostsAsync_ExcludesDrafts()
    {
        var published = SeedPost(title: "Published");
        SeedPost(status: PostStatus.Draft, title: "Draft");

        // Even signed in as the draft's author, the feed source is public-only.
        var latest = await ServiceFor("author-1").GetLatestPostsAsync(20);

        var only = Assert.Single(latest);
        Assert.Equal(published.Id, only.Id);
        Assert.Equal(published.Slug, only.Slug);
        Assert.Equal(PostStatus.Published, only.Status);
    }
}
