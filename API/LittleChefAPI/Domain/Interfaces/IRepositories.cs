// ============================================================
// Domain Layer - Repository Interfaces（仓储接口，领域层定义，基础设施层实现）
// ============================================================
using LittleChefAPI.Domain.Entities;

namespace LittleChefAPI.Domain.Interfaces
{
    /// <summary>用户仓储接口</summary>
    public interface IUserRepository
    {
        Task<User?> GetByOpenIdAsync(string openId);
        Task<User?> GetByIdAsync(int id);
        Task<int> CreateAsync(string openId, string? nickName, string? avatarUrl);
        Task UpdateProfileAsync(int id, string? nickName, string? avatarUrl);
    }

    /// <summary>商品仓储接口</summary>
    public interface IProductRepository
    {
        Task<(int total, IEnumerable<Product> items)> GetPagedAsync(
            int? categoryId, string? keyword, int page, int pageSize);
        Task<Product?> GetByIdAsync(int id);
        Task<IEnumerable<Product>> GetOnSaleAsync();
        Task UpdatePriceAsync(int id, decimal newPrice, DateTime updatedAt);
        Task DeductStockAsync(int id, int quantity);
        /// <summary>获取商品近 7 天 / 30 天销量统计</summary>
        Task<(int sales7, int sales30)> GetSalesStatsAsync(int productId, DateTime now);
    }

    /// <summary>分类仓储接口</summary>
    public interface ICategoryRepository
    {
        Task<IEnumerable<Category>> GetAllAsync();
    }

    /// <summary>订单仓储接口</summary>
    public interface IOrderRepository
    {
        Task<(int total, IEnumerable<Order> items)> GetByUserIdPagedAsync(
            int userId, int page, int pageSize);
        Task<Order?> GetByIdAsync(int id);
        Task<int> CreateAsync(Order order, IEnumerable<OrderItem> items);
    }

    /// <summary>定价日志仓储接口</summary>
    public interface IPricingLogRepository
    {
        Task CreateAsync(
            int productId, decimal oldPrice, decimal newPrice, decimal costPrice,
            int sales7, int sales30, decimal margin, string reason, DateTime now);
    }
}
