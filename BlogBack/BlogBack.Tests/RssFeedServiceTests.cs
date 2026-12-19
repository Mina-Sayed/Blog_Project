using System.Globalization;
using System.Xml.Linq;
using BusinessLogicLayer.Services.Feed;
using DataAccessLayer.DTOs.Posts;

namespace BlogBack.Tests;

public class RssFeedServiceTests
{
    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";

    private static PostResponseDto Post(int id, string title, string? content, DateTime createdAt, string? category = null) =>
        new()
        {
            Id = id,
            Slug = $"post-{id}",
            Status = DataAccessLayer.Models.PostStatus.Published,
            Title = title,
            Content = content,
            CreatedAt = createdAt,
            CategoryName = category,
        };

    [Fact]
    public void BuildFeed_RendersChannelAndItems()
    {
        var service = new RssFeedService();
        var posts = new[]
        {
            Post(7, "Hello & welcome", "<p>First <strong>post</strong> &amp; more</p>",
                new DateTime(2026, 12, 19, 8, 30, 0, DateTimeKind.Utc), "Notes"),
            Post(3, "أهلاً بالعالم", "<p>محتوى عربي</p>",
                new DateTime(2026, 12, 18, 10, 0, 0, DateTimeKind.Utc)),
        };

        var xml = service.BuildFeed(posts, "https://example.com/", "My Blog", "A quiet place to write.");

        var document = XDocument.Parse(xml);
        var channel = document.Root!.Element("channel")!;
        Assert.Equal("2.0", document.Root.Attribute("version")!.Value);
        Assert.Equal("My Blog", channel.Element("title")!.Value);
        Assert.Equal("https://example.com/", channel.Element("link")!.Value);
        Assert.Equal("A quiet place to write.", channel.Element("description")!.Value);
        Assert.Equal("https://example.com/rss.xml",
            channel.Element(Atom + "link")!.Attribute("href")!.Value);

        var items = channel.Elements("item").ToList();
        Assert.Equal(2, items.Count);

        Assert.Equal("Hello & welcome", items[0].Element("title")!.Value);
        Assert.Equal("https://example.com/posts/post-7", items[0].Element("link")!.Value);
        Assert.Equal("urn:blog:post:7", items[0].Element("guid")!.Value);
        Assert.Equal("false", items[0].Element("guid")!.Attribute("isPermaLink")!.Value);
        Assert.Equal("First post & more", items[0].Element("description")!.Value);
        Assert.Equal("Notes", items[0].Element("category")!.Value);

        var pubDate = DateTimeOffset.ParseExact(
            items[0].Element("pubDate")!.Value, "R", CultureInfo.InvariantCulture);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 8, 30, 0, TimeSpan.Zero), pubDate);

        Assert.Equal("أهلاً بالعالم", items[1].Element("title")!.Value);
        Assert.Equal("محتوى عربي", items[1].Element("description")!.Value);
        Assert.Null(items[1].Element("category"));
    }

    [Fact]
    public void BuildFeed_WithNoPosts_RendersEmptyChannel()
    {
        var service = new RssFeedService();

        var xml = service.BuildFeed(Array.Empty<PostResponseDto>(), "https://example.com", "My Blog", "Desc");

        var channel = XDocument.Parse(xml).Root!.Element("channel")!;
        Assert.Empty(channel.Elements("item"));
        Assert.NotNull(channel.Element("lastBuildDate"));
    }

    [Fact]
    public void BuildFeed_TruncatesLongExcerptsAtWordBoundary()
    {
        var service = new RssFeedService();
        var longContent = "<p>" + string.Join(' ', Enumerable.Repeat("word", 200)) + "</p>";
        var posts = new[] { Post(1, "Long", longContent, DateTime.UtcNow) };

        var xml = service.BuildFeed(posts, "https://example.com", "My Blog", "Desc");

        var description = XDocument.Parse(xml).Root!.Element("channel")!
            .Element("item")!.Element("description")!.Value;
        Assert.EndsWith("…", description);
        Assert.True(description.Length <= 301, $"Excerpt was {description.Length} chars.");
        Assert.DoesNotContain("<", description);
    }

    [Fact]
    public void BuildFeed_EscapesXmlInTitlesAndContent()
    {
        var service = new RssFeedService();
        var posts = new[]
        {
            Post(1, "<script>alert(1)</script>", "<p>5 &lt; 6 &amp; 7 &gt; 2</p>", DateTime.UtcNow),
        };

        var xml = service.BuildFeed(posts, "https://example.com", "My Blog", "Desc");

        Assert.DoesNotContain("<script>", xml);
        var item = XDocument.Parse(xml).Root!.Element("channel")!.Element("item")!;
        Assert.Equal("<script>alert(1)</script>", item.Element("title")!.Value);
        Assert.Equal("5 < 6 & 7 > 2", item.Element("description")!.Value);
    }

    [Fact]
    public void BuildFeed_StripsInvalidXmlCharsAndScriptStyleBodies()
    {
        var service = new RssFeedService();
        var posts = new[]
        {
            Post(1, "Bad\u0001title\u0000", "<style>.x{color:red}</style><p>Keep</p>"
                + "<script>alert('x')</script><p>this\u0007</p>", DateTime.UtcNow, "Cat\u001fegory"),
        };

        var xml = service.BuildFeed(posts, "https://example.com", "My\u0002 Blog", "Desc");

        var channel = XDocument.Parse(xml).Root!.Element("channel")!;
        Assert.Equal("My Blog", channel.Element("title")!.Value);
        var item = channel.Element("item")!;
        Assert.Equal("Badtitle", item.Element("title")!.Value);
        Assert.Equal("Keep this", item.Element("description")!.Value);
        Assert.Equal("Category", item.Element("category")!.Value);
    }
}
