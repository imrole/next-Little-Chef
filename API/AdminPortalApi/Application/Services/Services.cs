// ============================================================
// Application Layer - Service Implementations
// ============================================================
using AdminPortalApi.Application.DTOs;
using AdminPortalApi.Application.Interfaces;
using AdminPortalApi.Domain.Entities;
using AdminPortalApi.Domain.Interfaces;

namespace AdminPortalApi.Application.Services
{
    // ── AdminAuthService ──────────────────────────────────────
    public class AdminAuthService : IAdminAuthService
    {
        private readonly IAdminUserRepository _adminRepo;
        private readonly IJwtService _jwtService;
        private readonly IConfiguration _config;

        public AdminAuthService(IAdminUserRepository adminRepo, IJwtService jwtService, IConfiguration config)
        {
            _adminRepo = adminRepo; _jwtService = jwtService; _config = config;
        }

        public async Task<AdminLoginResult> LoginAsync(AdminLoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                throw new ArgumentException("用户名和密码不能为空");

            var admin = await _adminRepo.GetByUsernameAsync(request.Username)
                ?? throw new UnauthorizedAccessException("用户名或密码错误");

            if (!BCrypt.Net.BCrypt.Verify(request.Password, admin.PasswordHash))
                throw new UnauthorizedAccessException("用户名或密码错误");

            if (admin.IsDisabled)
                throw new UnauthorizedAccessException("账号已被禁用");

            await _adminRepo.UpdateLastLoginAsync(admin.Id, DateTime.UtcNow);
            var token = _jwtService.GenerateAdminToken(admin);
            var expiresIn = _config.GetValue<int>("Jwt:ExpirationHours", 24) * 3600;

            return new AdminLoginResult(token, "Bearer", expiresIn, admin.Role, admin.DisplayName, admin.Id);
        }

        public async Task<AdminUser?> GetMeAsync(int adminId)
            => await _adminRepo.GetByIdAsync(adminId);

        public async Task ChangePasswordAsync(int adminId, ChangePasswordRequest request)
        {
            var admin = await _adminRepo.GetByIdAsync(adminId)
                ?? throw new KeyNotFoundException("管理员不存在");

            if (!BCrypt.Net.BCrypt.Verify(request.OldPassword, admin.PasswordHash))
                throw new ArgumentException("旧密码错误");

            await _adminRepo.UpdatePasswordAsync(adminId, BCrypt.Net.BCrypt.HashPassword(request.NewPassword));
        }
    }

    // ── AdminAccountService ───────────────────────────────────
    public class AdminAccountService : IAdminAccountService
    {
        private readonly IAdminUserRepository _adminRepo;

        public AdminAccountService(IAdminUserRepository adminRepo) { _adminRepo = adminRepo; }

        public Task<IEnumerable<object>> GetAllAsync() => _adminRepo.GetAllAsync();

        public async Task<object?> GetByIdAsync(int id) => await _adminRepo.GetByIdAsync(id);

        public async Task<object> CreateAsync(CreateAdminRequest request)
        {
            if (await _adminRepo.UsernameExistsAsync(request.Username))
                throw new ArgumentException("用户名已存在");
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
                throw new ArgumentException("密码不能少于6位");

            var allowedRoles = new[] { "admin", "superadmin", "logistics" };
            if (request.Role != null && !allowedRoles.Contains(request.Role))
                throw new ArgumentException("无效的角色，仅支持 admin / superadmin / logistics");

            var hash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            var displayName = request.DisplayName ?? request.Username;
            var role = request.Role ?? "admin";
            var id = await _adminRepo.CreateAsync(request.Username, hash, displayName, role);
            return new { Id = id, request.Username, DisplayName = displayName, Role = role };
        }

        public async Task<object> UpdateAsync(int id, UpdateAdminRequest request)
        {
            var admin = await _adminRepo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("管理员不存在");

            var displayName = request.DisplayName ?? admin.DisplayName;
            var role = request.Role ?? admin.Role;
            await _adminRepo.UpdateAsync(id, displayName, role);
            return new { admin.Id, admin.Username, DisplayName = displayName, Role = role };
        }

        public async Task ResetPasswordAsync(int id, ResetPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
                throw new ArgumentException("新密码不能少于6位");
            var exists = await _adminRepo.GetByIdAsync(id);
            if (exists == null) throw new KeyNotFoundException("管理员不存在");
            await _adminRepo.UpdatePasswordAsync(id, BCrypt.Net.BCrypt.HashPassword(request.NewPassword));
        }

        public async Task SetDisabledAsync(int id, SetDisabledRequest request)
        {
            var exists = await _adminRepo.GetByIdAsync(id);
            if (exists == null) throw new KeyNotFoundException("管理员不存在");
            await _adminRepo.SetDisabledAsync(id, request.IsDisabled);
        }

        public async Task DeleteAsync(int id, int? operatorId)
        {
            if (operatorId.HasValue && operatorId.Value == id)
                throw new ArgumentException("不能删除自己的账号");
            var affected = await _adminRepo.DeleteAsync(id);
            if (affected == 0) throw new KeyNotFoundException("管理员不存在");
        }
    }

    // ── AdminUserService ──────────────────────────────────────
    public class AdminUserService : IAdminUserService
    {
        private readonly IUserRepository _userRepo;

        public AdminUserService(IUserRepository userRepo) { _userRepo = userRepo; }

        public Task<(int total, IEnumerable<User> items)> GetPagedAsync(
            string? keyword, string? role, bool? isDisabled, int page, int pageSize)
            => _userRepo.GetPagedAsync(keyword, role, isDisabled, page, pageSize);

        public async Task<object?> GetByIdAsync(int id)
        {
            var user = await _userRepo.GetByIdAsync(id);
            if (user == null) return null;
            var orderCount = await _userRepo.GetOrderCountAsync(id);
            var totalSpent = await _userRepo.GetTotalSpentAsync(id);
            return new
            {
                user.Id, user.OpenId, user.NickName, user.AvatarUrl,
                user.Phone, user.Role, user.IsDisabled, user.CreatedAt,
                orderCount, totalSpent
            };
        }

        public async Task<User> UpdateAsync(int id, UpdateUserRequest request, bool isSuperAdmin)
        {
            var user = await _userRepo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException("用户不存在");

            if (request.Role != null && !isSuperAdmin)
                throw new UnauthorizedAccessException("没有权限修改角色");

            await _userRepo.UpdateAsync(id,
                request.NickName ?? user.NickName,
                request.Phone ?? user.Phone,
                request.Role ?? user.Role);

            return await _userRepo.GetByIdAsync(id) ?? user;
        }

        public async Task SetDisabledAsync(int id, SetUserDisabledRequest request)
        {
            var exists = await _userRepo.GetByIdAsync(id);
            if (exists == null) throw new KeyNotFoundException("用户不存在");
            await _userRepo.SetDisabledAsync(id, request.IsDisabled);
        }

        public async Task DeleteAsync(int id)
        {
            var affected = await _userRepo.DeleteAsync(id);
            if (affected == 0) throw new KeyNotFoundException("用户不存在");
        }
    }

    // ── CategoryService ───────────────────────────────────────
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepo;
        public CategoryService(ICategoryRepository categoryRepo) { _categoryRepo = categoryRepo; }

        public Task<IEnumerable<Category>> GetAllAsync() => _categoryRepo.GetAllAsync();

        public async Task<object> CreateAsync(CategoryRequest request)
        {
            var id = await _categoryRepo.CreateAsync(request.Name, request.Icon, request.SortOrder);
            return new { Id = id, request.Name, request.Icon, request.SortOrder };
        }

        public async Task<object> UpdateAsync(int id, CategoryRequest request)
        {
            var affected = await _categoryRepo.UpdateAsync(id, request.Name, request.Icon, request.SortOrder);
            if (affected == 0) throw new KeyNotFoundException("分类不存在");
            return new { Id = id, request.Name, request.Icon, request.SortOrder };
        }

        public async Task DeleteAsync(int id)
        {
            var affected = await _categoryRepo.DeleteAsync(id);
            if (affected == 0) throw new KeyNotFoundException("分类不存在");
        }
    }

    // ── ProductService ────────────────────────────────────────
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepo;
        public ProductService(IProductRepository productRepo) { _productRepo = productRepo; }

        public async Task<(int total, IEnumerable<object> items)> GetPagedAsync(
            int? categoryId, string? keyword, bool? isOnSale, int page, int pageSize)
        {
            var (total, items) = await _productRepo.GetPagedAsync(categoryId, keyword, isOnSale, page, pageSize);
            return (total, items.Cast<object>());
        }

        public async Task<object?> GetByIdAsync(int id) => await _productRepo.GetByIdAsync(id);

        public async Task<object> CreateAsync(ProductRequest request)
        {
            var product = new Product
            {
                CategoryId = request.CategoryId, Name = request.Name, Description = request.Description,
                ImageUrl = request.ImageUrl, CostPrice = request.CostPrice, Price = request.Price,
                Stock = request.Stock, IsOnSale = request.IsOnSale,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            };
            var id = await _productRepo.CreateAsync(product);
            return await _productRepo.GetByIdAsync(id) ?? (object)new { id };
        }

        public async Task<object> UpdateAsync(int id, ProductRequest request)
        {
            var product = new Product
            {
                Id = id, CategoryId = request.CategoryId, Name = request.Name,
                Description = request.Description, ImageUrl = request.ImageUrl,
                CostPrice = request.CostPrice, Price = request.Price,
                Stock = request.Stock, IsOnSale = request.IsOnSale, UpdatedAt = DateTime.UtcNow
            };
            var affected = await _productRepo.UpdateAsync(product);
            if (affected == 0) throw new KeyNotFoundException("商品不存在");
            return await _productRepo.GetByIdAsync(id) ?? (object)new { id };
        }

        public async Task DeleteAsync(int id)
        {
            var affected = await _productRepo.SoftDeleteAsync(id);
            if (affected == 0) throw new KeyNotFoundException("商品不存在");
        }
    }

    // ── OrderService ──────────────────────────────────────────
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepo;
        public OrderService(IOrderRepository orderRepo) { _orderRepo = orderRepo; }

        public Task<(int total, IEnumerable<Order> items)> GetPagedAsync(
            string? status, string? keyword, int page, int pageSize)
            => _orderRepo.GetPagedAsync(status, keyword, page, pageSize);

        public Task<Order?> GetByIdAsync(int id) => _orderRepo.GetByIdAsync(id);

        public async Task UpdateStatusAsync(int id, UpdateStatusRequest request)
        {
            var affected = await _orderRepo.UpdateStatusAsync(id, request.Status, DateTime.UtcNow);
            if (affected == 0) throw new KeyNotFoundException("订单不存在");
        }

        public async Task<Order?> UpdateDeliveryAsync(int id, UpdateDeliveryRequest request, string operatorName)
        {
            var order = await _orderRepo.GetByIdAsync(id);
            if (order == null) throw new KeyNotFoundException("订单不存在");
            await _orderRepo.UpdateDeliveryAsync(id, request.Carrier, request.TrackingNumber,
                request.EstimatedDelivery, request.LogisticsNote, request.Status, operatorName, DateTime.UtcNow);
            return await _orderRepo.GetByIdAsync(id);
        }

        public async Task<IEnumerable<object>> GetLogisticsAsync(int id)
        {
            var events = await _orderRepo.GetLogisticsEventsAsync(id);
            return events.Cast<object>();
        }
    }

    // ── StatisticsService ─────────────────────────────────────
    public class StatisticsService : IStatisticsService
    {
        private readonly Domain.Interfaces.IStatisticsRepository _statsRepo;
        public StatisticsService(Domain.Interfaces.IStatisticsRepository statsRepo) { _statsRepo = statsRepo; }

        public async Task<OverviewResult> GetOverviewAsync()
        {
            var data = await _statsRepo.GetOverviewAsync(DateTime.UtcNow.Date);
            return new OverviewResult(data.TodayOrders, data.TodayRevenue, data.TotalProducts, data.TotalUsers, data.PendingOrders);
        }

        public Task<IEnumerable<object>> GetSalesTrendAsync(int days) => _statsRepo.GetSalesTrendAsync(days);
    }

    // ── AiPricingService ──────────────────────────────────────
    public class AiPricingService : IAiPricingService
    {
        private readonly IProductRepository _productRepo;
        private readonly IPricingLogRepository _pricingLogRepo;
        private readonly IConfiguration _config;

        public AiPricingService(IProductRepository productRepo, IPricingLogRepository pricingLogRepo, IConfiguration config)
        {
            _productRepo = productRepo; _pricingLogRepo = pricingLogRepo; _config = config;
        }

        public async Task<int> TriggerAnalysisAsync()
        {
            var minMargin = _config.GetValue<decimal>("AIPricing:MinProfitMargin", 0.15m);
            var maxAdj = _config.GetValue<decimal>("AIPricing:MaxPriceAdjustmentPercent", 0.20m);
            var lowStock = _config.GetValue<int>("AIPricing:LowStockThreshold", 10);

            var products = (await _productRepo.GetOnSaleAsync()).ToList();
            var now = DateTime.UtcNow;
            int adjusted = 0;

            foreach (var product in products)
            {
                var (sales7, sales30) = await _productRepo.GetSalesStatsAsync(product.Id, now);
                var minPrice = product.CostPrice * (1 + minMargin);
                var newPrice = CalculateOptimalPrice(product.Price, product.CostPrice, minPrice, maxAdj, sales7, sales30, product.Stock, lowStock);

                if (Math.Abs(newPrice - product.Price) >= 0.01m)
                {
                    var reason = BuildReason(sales7, sales30, product.Stock, lowStock, product.Price, newPrice);
                    var margin = product.CostPrice > 0 ? (newPrice - product.CostPrice) / newPrice : 0;
                    await _pricingLogRepo.CreateAsync(product.Id, product.Price, newPrice, product.CostPrice, sales7, sales30, margin, reason, now);
                    await _productRepo.UpdatePriceAsync(product.Id, newPrice, now);
                    adjusted++;
                }
            }
            return adjusted;
        }

        public async Task<IEnumerable<object>> GetLogsAsync(int? productId, int days)
        {
            var logs = await _pricingLogRepo.GetLogsAsync(productId, days);
            return logs.Cast<object>();
        }

        public async Task<object> GetDashboardAsync()
        {
            // 直接委托给仓储
            var from30 = DateTime.UtcNow.AddDays(-30);
            return await _productRepo.GetAiDashboardAsync(from30);
        }

        private static decimal CalculateOptimalPrice(decimal currentPrice, decimal cost, decimal minPrice,
            decimal maxAdj, int sales7, int sales30, int stock, int lowStock)
        {
            double d7 = sales7 / 7.0, d30 = sales30 / 30.0;
            double trend = d30 > 0 ? d7 / d30 : 1.0;
            decimal factor = 1.0m;
            if (stock <= lowStock && stock > 0) factor += 0.10m;
            if (trend > 1.3) factor += 0.08m;
            else if (trend > 1.1) factor += 0.04m;
            else if (trend < 0.7) factor -= 0.08m;
            else if (trend < 0.9) factor -= 0.04m;
            factor = Math.Max(1 - maxAdj, Math.Min(1 + maxAdj, factor));
            return Math.Max(Math.Round(currentPrice * factor, 2), minPrice);
        }

        private static string BuildReason(int s7, int s30, int stock, int lowStock, decimal oldPrice, decimal newPrice)
        {
            var parts = new List<string>();
            double d7 = s7 / 7.0, d30 = s30 / 30.0;
            double trend = d30 > 0 ? d7 / d30 : 1.0;
            if (stock <= lowStock) parts.Add($"库存仅剩{stock}件(预警线{lowStock})");
            if (trend > 1.1) parts.Add($"近7天日均({d7:F1})高于月均({d30:F1})，需求旺盛");
            else if (trend < 0.9) parts.Add($"近7天日均({d7:F1})低于月均({d30:F1})，促销降价");
            parts.Add(newPrice > oldPrice ? "上调售价" : "下调售价");
            return string.Join("；", parts);
        }
    }
}
