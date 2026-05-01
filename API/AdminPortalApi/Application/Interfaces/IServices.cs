// ============================================================
// Application Layer - Service Interfaces
// ============================================================
using AdminPortalApi.Application.DTOs;
using AdminPortalApi.Domain.Entities;

namespace AdminPortalApi.Application.Interfaces
{
    public interface IJwtService
    {
        string GenerateAdminToken(AdminUser admin);
    }

    public interface IAdminAuthService
    {
        Task<AdminLoginResult> LoginAsync(AdminLoginRequest request);
        Task<AdminUser?> GetMeAsync(int adminId);
        Task ChangePasswordAsync(int adminId, ChangePasswordRequest request);
    }

    public interface IAdminAccountService
    {
        Task<IEnumerable<object>> GetAllAsync();
        Task<object?> GetByIdAsync(int id);
        Task<object> CreateAsync(CreateAdminRequest request);
        Task<object> UpdateAsync(int id, UpdateAdminRequest request);
        Task ResetPasswordAsync(int id, ResetPasswordRequest request);
        Task SetDisabledAsync(int id, SetDisabledRequest request);
        Task DeleteAsync(int id, int? operatorId);
    }

    public interface IAdminUserService
    {
        Task<(int total, IEnumerable<User> items)> GetPagedAsync(
            string? keyword, string? role, bool? isDisabled, int page, int pageSize);
        Task<object?> GetByIdAsync(int id);
        Task<User> UpdateAsync(int id, UpdateUserRequest request, bool isSuperAdmin);
        Task SetDisabledAsync(int id, SetUserDisabledRequest request);
        Task DeleteAsync(int id);
    }

    public interface ICategoryService
    {
        Task<IEnumerable<Category>> GetAllAsync();
        Task<object> CreateAsync(CategoryRequest request);
        Task<object> UpdateAsync(int id, CategoryRequest request);
        Task DeleteAsync(int id);
    }

    public interface IProductService
    {
        Task<(int total, IEnumerable<object> items)> GetPagedAsync(
            int? categoryId, string? keyword, bool? isOnSale, int page, int pageSize);
        Task<object?> GetByIdAsync(int id);
        Task<object> CreateAsync(ProductRequest request);
        Task<object> UpdateAsync(int id, ProductRequest request);
        Task DeleteAsync(int id);
    }

    public interface IOrderService
    {
        Task<(int total, IEnumerable<Order> items)> GetPagedAsync(
            string? status, string? keyword, int page, int pageSize);
        Task<Order?> GetByIdAsync(int id);
        Task UpdateStatusAsync(int id, UpdateStatusRequest request);
        Task<Order?> UpdateDeliveryAsync(int id, UpdateDeliveryRequest request, string operatorName);
        Task<IEnumerable<object>> GetLogisticsAsync(int id);
    }

    public interface IStatisticsService
    {
        Task<OverviewResult> GetOverviewAsync();
        Task<IEnumerable<object>> GetSalesTrendAsync(int days);
    }

    public interface IAiPricingService
    {
        Task<int> TriggerAnalysisAsync();
        Task<IEnumerable<object>> GetLogsAsync(int? productId, int days);
        Task<object> GetDashboardAsync();
    }
}
