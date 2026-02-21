using ECommerceBackend.Data;
using ECommerceBackend.DTOs.Order;
using ECommerceBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Services;

public class OrderService : IOrderService
{
    private readonly AppDbContext _context;

    public OrderService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<OrderResponse>> GetUserOrdersAsync(int userId)
    {
        return await _context.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => MapOrderResponse(o))
            .ToListAsync();
    }

    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId, int userId, string role)
    {
        var order = await _context.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null) return null;

        // Customers can only see their own orders
        if (role != "Admin" && order.UserId != userId)
            throw new UnauthorizedAccessException("Access denied.");

        return MapOrderResponse(order);
    }

    public async Task<IEnumerable<OrderResponse>> GetAllOrdersAsync()
    {
        return await _context.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => MapOrderResponse(o))
            .ToListAsync();
    }

    public async Task<OrderResponse> PlaceOrderAsync(int userId, OrderRequest request)
    {
        var cart = await _context.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null || !cart.Items.Any())
            throw new InvalidOperationException("Cart is empty.");

        // Validate stock for all items
        foreach (var item in cart.Items)
        {
            if (item.Product is null || !item.Product.IsActive)
                throw new InvalidOperationException($"Product '{item.Product?.Name}' is no longer available.");

            if (item.Product.Stock < item.Quantity)
                throw new InvalidOperationException($"Insufficient stock for '{item.Product.Name}'. Available: {item.Product.Stock}");
        }

        // Create the order
        var order = new Order
        {
            UserId = userId,
            ShippingAddress = request.ShippingAddress,
            Notes = request.Notes,
            Status = "Pending"
        };

        var orderItems = cart.Items.Select(i => new OrderItem
        {
            ProductId = i.ProductId,
            Quantity = i.Quantity,
            UnitPrice = i.Product!.Price
        }).ToList();

        order.TotalAmount = orderItems.Sum(i => i.UnitPrice * i.Quantity);
        order.Items = orderItems;

        // Decrease stock
        foreach (var item in cart.Items)
            item.Product!.Stock -= item.Quantity;

        _context.Orders.Add(order);

        // Clear cart
        _context.CartItems.RemoveRange(cart.Items);

        await _context.SaveChangesAsync();

        // Reload to include product names
        await _context.Entry(order).Collection(o => o.Items).Query()
            .Include(i => i.Product).LoadAsync();

        return MapOrderResponse(order);
    }

    public async Task<OrderResponse?> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequest request)
    {
        var order = await _context.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null) return null;

        order.Status = request.Status;
        order.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return MapOrderResponse(order);
    }

    public async Task<bool> CancelOrderAsync(int orderId, int userId, string role)
    {
        var order = await _context.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null) return false;

        if (role != "Admin" && order.UserId != userId)
            throw new UnauthorizedAccessException("Access denied.");

        if (order.Status is "Shipped" or "Delivered")
            throw new InvalidOperationException("Cannot cancel an order that has already been shipped or delivered.");

        // Restore stock
        foreach (var item in order.Items)
        {
            if (item.Product is not null)
                item.Product.Stock += item.Quantity;
        }

        order.Status = "Cancelled";
        order.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    private static OrderResponse MapOrderResponse(Order o) => new()
    {
        Id = o.Id,
        TotalAmount = o.TotalAmount,
        Status = o.Status,
        ShippingAddress = o.ShippingAddress,
        Notes = o.Notes,
        CreatedAt = o.CreatedAt,
        UpdatedAt = o.UpdatedAt,
        Items = o.Items.Select(i => new OrderItemResponse
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.Product?.Name ?? string.Empty,
            ProductImageUrl = i.Product?.ImageUrl,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            Subtotal = i.UnitPrice * i.Quantity
        }).ToList()
    };
}
