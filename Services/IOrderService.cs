using ECommerceBackend.DTOs.Order;

namespace ECommerceBackend.Services;

public interface IOrderService
{
    Task<IEnumerable<OrderResponse>> GetUserOrdersAsync(int userId);
    Task<OrderResponse?> GetOrderByIdAsync(int orderId, int userId, string role);
    Task<IEnumerable<OrderResponse>> GetAllOrdersAsync(); // Admin only
    Task<OrderResponse> PlaceOrderAsync(int userId, OrderRequest request);
    Task<OrderResponse?> UpdateOrderStatusAsync(int orderId, UpdateOrderStatusRequest request); // Admin only
    Task<bool> CancelOrderAsync(int orderId, int userId, string role);
}
