using SharedLayer.Helpers;

namespace BlogBack.Tests;

public class SlugHelperTests
{
    [Theory]
    [InlineData("Hello World", "hello-world")]
    [InlineData("  Spaces   and--dashes!! ", "spaces-and-dashes")]
    [InlineData("Café Über Alles", "cafe-uber-alles")]
    [InlineData("123", "post-123")]
    [InlineData("مقال بالعربية", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Slugify_ProducesUrlSafeSlug(string? title, string expected)
    {
        Assert.Equal(expected, SlugHelper.Slugify(title));
    }

    [Fact]
    public void Slugify_TruncatesLongTitles()
    {
        var slug = SlugHelper.Slugify(string.Join(' ', Enumerable.Repeat("word", 100)));

        Assert.True(slug.Length <= SlugHelper.MaxSlugLength);
        Assert.False(slug.EndsWith('-'));
    }
}
