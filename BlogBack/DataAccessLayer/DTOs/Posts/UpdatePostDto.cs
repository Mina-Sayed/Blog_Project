using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DataAccessLayer.Models;

namespace DataAccessLayer.DTOs.Posts;

public class UpdatePostDto
{
    [Required(ErrorMessage = "Title is required")]
    [StringLength(200, ErrorMessage = "Title must not exceed 200 characters")]
    public string Title { get; set; } = string.Empty;
    public string? Content { get; set; }
    public int? CategoryId { get; set; }
    /// <summary>Null leaves the current status unchanged.</summary>
    [EnumDataType(typeof(PostStatus), ErrorMessage = "Status must be Draft or Published")]
    public PostStatus? Status { get; set; }
}