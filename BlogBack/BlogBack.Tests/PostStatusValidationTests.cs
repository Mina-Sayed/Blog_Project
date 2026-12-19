using System.ComponentModel.DataAnnotations;
using DataAccessLayer.DTOs.Posts;
using DataAccessLayer.Models;

namespace BlogBack.Tests;

public class PostStatusValidationTests
{
    private static bool IsValid(object dto) =>
        Validator.TryValidateObject(dto, new ValidationContext(dto), null, validateAllProperties: true);

    [Fact]
    public void CreatePostDto_RejectsUndefinedStatus()
    {
        var dto = new CreatePostDto { Title = "T", CategoryId = 1, Status = (PostStatus)999 };
        Assert.False(IsValid(dto));
    }

    [Fact]
    public void UpdatePostDto_RejectsUndefinedStatus_ButAllowsNull()
    {
        Assert.False(IsValid(new UpdatePostDto { Title = "T", Status = (PostStatus)999 }));
        Assert.True(IsValid(new UpdatePostDto { Title = "T", Status = null }));
        Assert.True(IsValid(new UpdatePostDto { Title = "T", Status = PostStatus.Draft }));
    }

    [Fact]
    public void GetPostsDto_RejectsUndefinedStatus_ButAllowsNull()
    {
        Assert.False(IsValid(new GetPostsDto { Status = (PostStatus)999 }));
        Assert.True(IsValid(new GetPostsDto { Status = null }));
        Assert.True(IsValid(new GetPostsDto { Status = PostStatus.Published }));
    }
}
