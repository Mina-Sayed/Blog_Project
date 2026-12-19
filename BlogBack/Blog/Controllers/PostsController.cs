using BusinessLogicLayer.Services.Comment;
using BusinessLogicLayer.Services.Media;
using BusinessLogicLayer.Services.Post;
using DataAccessLayer.DTOs.Comments;
using DataAccessLayer.DTOs.Medias;
using DataAccessLayer.DTOs.Pagenation;
using DataAccessLayer.DTOs.Posts;
using DataAccessLayer.DTOs.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Blog.Controllers;


[Route("api/[controller]")]
[ApiController]
public class PostsController : ControllerBase
{
    private readonly IPostService _postService;
    private readonly IMediaService _mediaService;
    private readonly ICommentService _commentService;

    public PostsController(IPostService postService, IMediaService mediaService, ICommentService commentService)
    {
        _postService = postService;
        _mediaService = mediaService;
        _commentService = commentService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllPosts([FromQuery] GetPostsDto dto)
    {
        var posts = await _postService.GetAllPostsAsync(dto);
        return Ok(posts);
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPostById(int id)
    {
        var post = await _postService.GetPostByIdAsync(id);
        if (post == null)
            return NotFound(new { message = "Post not found" });

        return Ok(ApiResponse<object>.SuccessResult(post));
    }

    [AllowAnonymous]
    [HttpGet("{slug}")]
    public async Task<IActionResult> GetPostBySlug(string slug)
    {
        var post = await _postService.GetPostBySlugAsync(slug);
        if (post == null)
            return NotFound(new { message = "Post not found" });

        return Ok(ApiResponse<object>.SuccessResult(post));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreatePost([FromBody] CreatePostDto dto)
    {
        try
        {
            var createdPost = await _postService.CreatePostAsync(dto);
            return CreatedAtAction(nameof(GetPostById), new { id = createdPost.Id }, createdPost);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPost("{postId}/media")]
    public async Task<IActionResult> AddMediaToPost(int postId, [FromBody] CreateMediaDto dto)
    {
        try
        {
            var media = await _mediaService.AddMediaToPostAsync(postId, dto);
            return Ok(ApiResponse<object>.SuccessResult(media));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdatePost(int id, [FromBody] UpdatePostDto dto)
    {
        try
        {
            var updatedPost = await _postService.UpdatePostAsync(id, dto);
            if (updatedPost == null)
                return NotFound(new { message = "Post not found" });

            return Ok(ApiResponse<object>.SuccessResult(updatedPost));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPut("Media/{mediaId}")]
    public async Task<IActionResult> UpdateMedia(int mediaId, [FromBody] CreateMediaDto dto)
    {
        try
        {
            var updatedPost = await _mediaService.UpdateMediaAsync(mediaId, dto);
            if (!updatedPost)
                return StatusCode(StatusCodes.Status500InternalServerError, "Failed to update media");

            return Ok(ApiResponse<object>.SuccessResult(updatedPost));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePost(int id)
    {
        try
        {
            var deleted = await _postService.DeletePostAsync(id);
            if (!deleted)
                return NotFound(new { message = "Post not found" });

            return Ok(ApiResponse.SuccessResponse("Post deleted successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [Authorize]
    [HttpDelete("Media/{id}")]
    public async Task<IActionResult> DeleteMedia(int id)
    {
        try
        {
            var deleted = await _mediaService.DeleteMediaAsync(id);
            if (!deleted)
                return NotFound(new { message = "Media not found" });

            return Ok(ApiResponse.SuccessResponse("Media deleted successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // Comments: public oldest-first thread; writes need authentication.
    [AllowAnonymous]
    [HttpGet("{postId}/comments")]
    public async Task<IActionResult> GetComments(int postId, [FromQuery] PaginationParams pagination)
    {
        try
        {
            var comments = await _commentService.GetCommentsAsync(postId, pagination);
            return Ok(ApiResponse<object>.SuccessResult(comments));
        }
        catch (System.Collections.Generic.KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [Authorize]
    [EnableRateLimiting("comment")]
    [HttpPost("{postId}/comments")]
    public async Task<IActionResult> CreateComment(int postId, [FromBody] CreateCommentDto dto)
    {
        try
        {
            var comment = await _commentService.CreateCommentAsync(postId, dto);
            return CreatedAtAction(nameof(GetComments), new { postId }, ApiResponse<object>.CreatedResult(comment));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (System.Collections.Generic.KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpPut("{postId}/comments/{commentId}")]
    public async Task<IActionResult> UpdateComment(int postId, int commentId, [FromBody] UpdateCommentDto dto)
    {
        try
        {
            var comment = await _commentService.UpdateCommentAsync(postId, commentId, dto);
            if (comment == null)
                return NotFound(new { message = "Comment not found" });

            return Ok(ApiResponse<object>.SuccessResult(comment));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [Authorize]
    [HttpDelete("{postId}/comments/{commentId}")]
    public async Task<IActionResult> DeleteComment(int postId, int commentId)
    {
        try
        {
            var deleted = await _commentService.DeleteCommentAsync(postId, commentId);
            if (!deleted)
                return NotFound(new { message = "Comment not found" });

            return Ok(ApiResponse.SuccessResponse("Comment deleted successfully"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
