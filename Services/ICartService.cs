using ECommerceBackend.DTOs.Cart;

namespace ECommerceBackend.Services;

public interface ICartService
{
    Task<CartResponse> GetCartAsync(int userId);
    Task<CartResponse> AddItemAsync(int userId, CartItemRequest request);
    Task<CartResponse> UpdateItemAsync(int userId, int cartItemId, CartItemRequest request);
    Task<CartResponse> RemoveItemAsync(int userId, int cartItemId);
    Task ClearCartAsync(int userId);
}
