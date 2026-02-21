using ECommerceBackend.Data;
using ECommerceBackend.DTOs.Cart;
using ECommerceBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceBackend.Services;

public class CartService : ICartService
{
    private readonly AppDbContext _context;

    public CartService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CartResponse> GetCartAsync(int userId)
    {
        var cart = await GetOrCreateCartAsync(userId);
        return MapCartResponse(cart);
    }

    public async Task<CartResponse> AddItemAsync(int userId, CartItemRequest request)
    {
        var product = await _context.Products.FindAsync(request.ProductId);
        if (product is null || !product.IsActive)
            throw new InvalidOperationException("Product not found.");

        if (product.Stock < request.Quantity)
            throw new InvalidOperationException($"Insufficient stock. Available: {product.Stock}");

        var cart = await GetOrCreateCartAsync(userId);

        var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == request.ProductId);
        if (existingItem is not null)
        {
            existingItem.Quantity += request.Quantity;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = request.ProductId,
                Quantity = request.Quantity
            });
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return MapCartResponse(cart);
    }

    public async Task<CartResponse> UpdateItemAsync(int userId, int cartItemId, CartItemRequest request)
    {
        var cart = await GetOrCreateCartAsync(userId);

        var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);
        if (item is null)
            throw new InvalidOperationException("Cart item not found.");

        var product = await _context.Products.FindAsync(item.ProductId);
        if (product is null)
            throw new InvalidOperationException("Product not found.");

        if (product.Stock < request.Quantity)
            throw new InvalidOperationException($"Insufficient stock. Available: {product.Stock}");

        item.Quantity = request.Quantity;
        cart.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return MapCartResponse(cart);
    }

    public async Task<CartResponse> RemoveItemAsync(int userId, int cartItemId)
    {
        var cart = await GetOrCreateCartAsync(userId);

        var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);
        if (item is null)
            throw new InvalidOperationException("Cart item not found.");

        _context.CartItems.Remove(item);
        cart.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        cart.Items.Remove(item);
        return MapCartResponse(cart);
    }

    public async Task ClearCartAsync(int userId)
    {
        var cart = await _context.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is not null)
        {
            _context.CartItems.RemoveRange(cart.Items);
            await _context.SaveChangesAsync();
        }
    }

    private async Task<Cart> GetOrCreateCartAsync(int userId)
    {
        var cart = await _context.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            _context.Carts.Add(cart);
            await _context.SaveChangesAsync();
        }

        return cart;
    }

    private static CartResponse MapCartResponse(Cart cart)
    {
        var items = cart.Items.Select(i => new CartItemResponse
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.Product?.Name ?? string.Empty,
            ProductImageUrl = i.Product?.ImageUrl,
            UnitPrice = i.Product?.Price ?? 0,
            Quantity = i.Quantity,
            Subtotal = (i.Product?.Price ?? 0) * i.Quantity
        }).ToList();

        return new CartResponse
        {
            Id = cart.Id,
            Items = items,
            TotalAmount = items.Sum(i => i.Subtotal),
            TotalItems = items.Sum(i => i.Quantity)
        };
    }
}
