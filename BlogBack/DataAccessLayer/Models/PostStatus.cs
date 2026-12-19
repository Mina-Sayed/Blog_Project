using System.Text.Json.Serialization;

namespace DataAccessLayer.Models;

/// <summary>
/// Publication state of a post. Stored as int; serialized as string in the API.
/// Drafts are only visible to their author and to admins.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PostStatus
{
    Draft = 0,
    Published = 1,
}
