using System.ComponentModel.DataAnnotations;

namespace ECommerceBackend.DTOs.Product;

public class CategoryRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? ImageUrl { get; set; }
}
