using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DataAccessLayer.DTOs.Pagenation;
using DataAccessLayer.DTOs.Posts;
using DataAccessLayer.Models;

namespace BusinessLogicLayer.Services.Post;

public interface IPostService
{
    Task<PostResponseDto> CreatePostAsync(CreatePostDto dto);
    Task<PagedResult<PostResponseDto>> GetAllPostsAsync(GetPostsDto dto);
    /// <summary>Slugs of published posts only, for the sitemap.</summary>
    Task<IReadOnlyList<string>> GetPublishedPostSlugsAsync();
    /// <summary>Latest published posts only, for the RSS feed.</summary>
    Task<IReadOnlyList<PostResponseDto>> GetLatestPostsAsync(int count);
    Task<PostResponseDto?> GetPostByIdAsync(int id);
    Task<PostResponseDto?> GetPostBySlugAsync(string slug);
    Task<PostResponseDto?> UpdatePostAsync(int id, UpdatePostDto dto);
    Task<bool> DeletePostAsync(int id);
}