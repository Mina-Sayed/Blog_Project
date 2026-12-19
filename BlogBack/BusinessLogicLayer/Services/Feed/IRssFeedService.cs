using System.Collections.Generic;
using DataAccessLayer.DTOs.Posts;

namespace BusinessLogicLayer.Services.Feed;

public interface IRssFeedService
{
    /// <summary>
    /// Builds an RSS 2.0 feed for the given posts (expected newest first).
    /// <paramref name="baseOrigin"/> is the public frontend origin used for
    /// absolute item links, e.g. https://example.com.
    /// </summary>
    string BuildFeed(IReadOnlyList<PostResponseDto> posts, string baseOrigin, string title, string description);
}
