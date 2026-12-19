using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using DataAccessLayer.DTOs.Posts;

namespace BusinessLogicLayer.Services.Feed;

/// <summary>
/// Renders the public RSS 2.0 feed. Item links are built from the post id
/// (/posts/{id}) to match the frontend routes; when slugs land, only
/// <see cref="PostUrl"/> needs to change. All posts are public today, so the
/// caller passes the latest posts; a future draft/published status should be
/// filtered in PostService.GetLatestPostsAsync, not here.
/// </summary>
public class RssFeedService : IRssFeedService
{
    private const int ExcerptLength = 300;
    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
    private static readonly Regex ScriptStylePattern = new(
        @"<(script|style)\b[^>]*>.*?(</\1\s*>|$)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);
    private static readonly Regex TagPattern = new("<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex WhitespacePattern = new(@"\s+", RegexOptions.Compiled);

    public string BuildFeed(IReadOnlyList<PostResponseDto> posts, string baseOrigin, string title, string description)
    {
        var origin = baseOrigin.TrimEnd('/');
        var lastBuild = posts.Count > 0 ? posts.Max(p => p.CreatedAt) : DateTime.UtcNow;

        var channel = new XElement("channel",
            new XElement("title", Sanitize(title)),
            new XElement("link", origin + "/"),
            new XElement("description", Sanitize(description)),
            new XElement("lastBuildDate", FormatRfc822(lastBuild)),
            new XElement(Atom + "link",
                new XAttribute("href", origin + "/rss.xml"),
                new XAttribute("rel", "self"),
                new XAttribute("type", "application/rss+xml")));

        foreach (var post in posts)
        {
            var url = PostUrl(origin, post);
            var item = new XElement("item",
                new XElement("title", Sanitize(post.Title)),
                new XElement("link", url),
                // Stable GUID independent of the URL scheme (id today, slug
                // later) so readers never re-show old posts as new.
                new XElement("guid", new XAttribute("isPermaLink", "false"),
                    $"urn:blog:post:{post.Id}"),
                new XElement("pubDate", FormatRfc822(post.CreatedAt)),
                new XElement("description", Sanitize(Excerpt(post.Content))));

            if (!string.IsNullOrWhiteSpace(post.CategoryName))
            {
                item.Add(new XElement("category", Sanitize(post.CategoryName)));
            }

            channel.Add(item);
        }

        var document = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement("rss",
                new XAttribute("version", "2.0"),
                new XAttribute(XNamespace.Xmlns + "atom", Atom.NamespaceName),
                channel));

        return document.Declaration + document.ToString(SaveOptions.DisableFormatting);
    }

    private static string PostUrl(string origin, PostResponseDto post) => $"{origin}/posts/{post.Id}";

    /// <summary>
    /// Drops characters that are illegal in XML 1.0 (control chars etc.),
    /// which would otherwise make serialization throw or produce a feed
    /// strict parsers reject. Valid surrogate pairs (emoji) are kept.
    /// </summary>
    internal static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var builder = new System.Text.StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (char.IsHighSurrogate(c) && i + 1 < value.Length
                && XmlConvert.IsXmlSurrogatePair(value[i + 1], c))
            {
                builder.Append(c).Append(value[++i]);
            }
            else if (XmlConvert.IsXmlChar(c))
            {
                builder.Append(c);
            }
        }
        return builder.ToString();
    }

    private static string FormatRfc822(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };
        return utc.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>Plain-text excerpt: tags stripped, entities decoded, whitespace collapsed.</summary>
    internal static string Excerpt(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        var withoutScriptStyle = ScriptStylePattern.Replace(html, " ");
        var text = WhitespacePattern.Replace(
            WebUtility.HtmlDecode(TagPattern.Replace(withoutScriptStyle, " ")), " ").Trim();
        if (text.Length <= ExcerptLength) return text;

        var cut = text[..ExcerptLength];
        var lastSpace = cut.LastIndexOf(' ');
        if (lastSpace > 0) cut = cut[..lastSpace];
        return cut.TrimEnd() + "…";
    }
}
