using System.ComponentModel.DataAnnotations;

namespace ECommerceBackend.DTOs.Order;

public class OrderRequest
{
    [Required]
    public string ShippingAddress { get; set; } = string.Empty;

    public string? Notes { get; set; }
}
