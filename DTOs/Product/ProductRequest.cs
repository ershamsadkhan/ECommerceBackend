using System.ComponentModel.DataAnnotations;

namespace ECommerceBackend.DTOs.Product;

public class ProductRequest
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
    public decimal Price { get; set; }

    [Required]
    [Range(0, int.MaxValue)]
    public int Stock { get; set; }

    public string? ImageUrl { get; set; }

    [MaxLength(50)]
    public string? SKU { get; set; }

    /// <summary>Comma-separated tags e.g. "wireless,audio,sale"</summary>
    public List<string>? Tags { get; set; }

    [Required]
    public int CategoryId { get; set; }
}
