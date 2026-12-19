using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DataAccessLayer.DTOs.Pagenation;
using DataAccessLayer.Models;

namespace DataAccessLayer.DTOs.Posts;

public class GetPostsDto : PaginationParams
{
    public int? CategoryId { get; set; }
    public string? Title { get; set; }
    /// <summary>Optional status filter, applied within what the caller may see.</summary>
    [System.ComponentModel.DataAnnotations.EnumDataType(typeof(PostStatus),
        ErrorMessage = "Status must be Draft or Published")]
    public PostStatus? Status { get; set; }
}
