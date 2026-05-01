// ============================================================
// Application Layer - Service Interfaces（应用服务接口）
// ============================================================
using LittleChefAPI.Application.DTOs;
using LittleChefAPI.Domain.Entities;

namespace LittleChefAPI.Application.Interfaces
{
    /// <summary>微信认证应用服务接口</summary>
    public interface IAuthService
    {
        Task<WxLoginResult> WxLoginAsync(WxLoginRequest request);
    }

    /// <summary>商品应用服务接口（小程序端只读）</summary>
    public interface IProductService
    {
        Task<(int total, IEnumerable<object> items)> GetPagedAsync(
            int? categoryId, string? keyword, int page, int pageSize);
        Task<object?> GetByIdAsync(int id);
    }

    /// <summary>分类应用服务接口</summary>
    public interface ICategoryService
    {
        Task<IEnumerable<Category>> GetAllAsync();
    }

    /// <summary>订单应用服务接口（小程序端）</summary>
    public interface IOrderService
    {
        Task<(int total, IEnumerable<Order> items)> GetMyOrdersAsync(
            int userId, int page, int pageSize);
        Task<Order?> GetByIdAsync(int id);
        Task<Order> CreateAsync(int userId, CreateOrderRequest request);
    }

    /// <summary>JWT 令牌服务接口</summary>
    public interface IJwtService
    {
        string GenerateUserToken(Domain.Entities.User user);
    }

    /// <summary>AI 定价服务接口（后台 + 调度触发）</summary>
    public interface IAiPricingService
    {
        Task RunPricingAnalysisAsync();
    }
}
