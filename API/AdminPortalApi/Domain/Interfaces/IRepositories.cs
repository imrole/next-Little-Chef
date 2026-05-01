// ============================================================
// Domain Layer - Repository Interfaces
// ============================================================
using AdminPortalApi.Domain.Entities;

namespace AdminPortalApi.Domain.Interfaces
{
    public interface IAdminUserRepository
    {
        Task<IEnumerable<object>> GetAllAsync();
        Task<AdminUser?> GetByIdAsync(int id);
        Task<AdminUser?> GetByUsernameAsync(string username);
        Task<bool> UsernameExistsAsync(string username);
        Task<int> CreateAsync(string username, string passwordHash, string displayName, string role);
        Task UpdateAsync(int id, string displayName, string role);
        Task UpdatePasswordAsync(int id, string passwordHash);
        Task SetDisabledAsync(int id, bool isDisabled);
        Task<int> DeleteAsync(int id);
        Task UpdateLastLoginAsync(int id, DateTime loginAt);
    }

    public interface IUserRepository
    {
        Task<(int total, IEnumerable<User> items)> GetPagedAsync(
            string? keyword, string? role, bool? isDisabled, int page, int pageSize);
        Task<User?> GetByIdAsync(int id);
        Task UpdateAsync(int id, string? nickName, string? phone, string? role);
        Task SetDisabledAsync(int id, bool isDisabled);
        Task<int> DeleteAsync(int id);
        Task<int> GetOrderCountAsync(int userId);
        Task<decimal> GetTotalSpentAsync(int userId);
    }

    public interface ICategoryRepository
    {
        Task<IEnumerable<Category>> GetAllAsync();
        Task<int> CreateAsync(string name, string? icon, int sortOrder);
        Task<int> UpdateAsync(int id, string name, string? icon, int sortOrder);
        Task<int> DeleteAsync(int id);
    }

    public interface IProductRepository
    {
        Task<(int total, IEnumerable<Product> items)> GetPagedAsync(
            int? categoryId, string? keyword, bool? isOnSale, int page, int pageSize);
        Task<Product?> GetByIdAsync(int id);
        Task<IEnumerable<Product>> GetOnSaleAsync();
        Task<int> CreateAsync(Product product);
        Task<int> UpdateAsync(Product product);
        Task<int> SoftDeleteAsync(int id);
        Task UpdatePriceAsync(int id, decimal price, DateTime updatedAt);
        Task<(int sales7, int sales30)> GetSalesStatsAsync(int productId, DateTime now);
        Task<object> GetAiDashboardAsync(DateTime from30);
    }

    public interface IOrderRepository
    {
        Task<(int total, IEnumerable<Order> items)> GetPagedAsync(
            string? status, string? keyword, int page, int pageSize);
        Task<Order?> GetByIdAsync(int id);
        Task<int> UpdateStatusAsync(int id, string status, DateTime updatedAt);
        Task UpdateDeliveryAsync(int id, string? carrier, string? trackingNumber,
            DateTime? estimatedDelivery, string? logisticsNote, string? status,
            string? operatorName, DateTime now);
        Task<IEnumerable<LogisticsEvent>> GetLogisticsEventsAsync(int orderId);
    }

    public interface IPricingLogRepository
    {
        Task<IEnumerable<PricingLog>> GetLogsAsync(int? productId, int days);
        Task CreateAsync(int productId, decimal oldPrice, decimal newPrice, decimal costPrice,
            int sales7, int sales30, decimal margin, string reason, DateTime now);
    }

    public interface IStatisticsRepository
    {
        Task<(int TodayOrders, decimal TodayRevenue, int TotalProducts, int TotalUsers, int PendingOrders)>
            GetOverviewAsync(DateTime todayStart);
        Task<IEnumerable<object>> GetSalesTrendAsync(int days);
    }
}
