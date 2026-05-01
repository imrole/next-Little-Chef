// ============================================================
// Application Layer - Service Implementations
// ============================================================
using LittleChefAPI.Application.DTOs;
using LittleChefAPI.Application.Interfaces;
using LittleChefAPI.Domain.Entities;
using LittleChefAPI.Domain.Interfaces;

namespace LittleChefAPI.Application.Services
{
    // ── AuthService ───────────────────────────────────────────
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepo;
        private readonly IJwtService _jwtService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;

        public AuthService(
            IUserRepository userRepo,
            IJwtService jwtService,
            IHttpClientFactory httpClientFactory,
            IConfiguration config)
        {
            _userRepo = userRepo;
            _jwtService = jwtService;
            _httpClientFactory = httpClientFactory;
            _config = config;
        }

        public async Task<WxLoginResult> WxLoginAsync(WxLoginRequest request)
        {
            var appId = _config["WxMiniApp:AppId"] ?? "your_appid";
            var appSecret = _config["WxMiniApp:AppSecret"] ?? "your_secret";
            var client = _httpClientFactory.CreateClient();
            var url = $"https://api.weixin.qq.com/sns/jscode2session?appid={appId}&secret={appSecret}&js_code={request.Code}&grant_type=authorization_code";

            string openId;
            try
            {
                var resp = await client.GetFromJsonAsync<WxCode2SessionResp>(url);
                openId = resp?.OpenId ?? $"mock_openid_{request.Code}";
            }
            catch
            {
                openId = $"mock_openid_{request.Code}";
            }

            var user = await _userRepo.GetByOpenIdAsync(openId);

            if (user == null)
            {
                var userId = await _userRepo.CreateAsync(openId, request.NickName, request.AvatarUrl);
                user = await _userRepo.GetByIdAsync(userId)
                    ?? throw new InvalidOperationException("Failed to create user");
            }
            else if (request.NickName != null || request.AvatarUrl != null)
            {
                await _userRepo.UpdateProfileAsync(user.Id, request.NickName, request.AvatarUrl);
                // 刷新用户对象
                user = await _userRepo.GetByIdAsync(user.Id) ?? user;
            }

            var token = _jwtService.GenerateUserToken(user);
            return new WxLoginResult(token, user.Id, user.Role);
        }

        private record WxCode2SessionResp(string? OpenId, string? SessionKey, string? UnionId);
    }

    // ── ProductService ────────────────────────────────────────
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepo;

        public ProductService(IProductRepository productRepo)
        {
            _productRepo = productRepo;
        }

        public async Task<(int total, IEnumerable<object> items)> GetPagedAsync(
            int? categoryId, string? keyword, int page, int pageSize)
        {
            var (total, items) = await _productRepo.GetPagedAsync(categoryId, keyword, page, pageSize);
            return (total, items.Cast<object>());
        }

        public async Task<object?> GetByIdAsync(int id)
        {
            return await _productRepo.GetByIdAsync(id);
        }
    }

    // ── CategoryService ───────────────────────────────────────
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepo;

        public CategoryService(ICategoryRepository categoryRepo)
        {
            _categoryRepo = categoryRepo;
        }

        public Task<IEnumerable<Category>> GetAllAsync()
            => _categoryRepo.GetAllAsync();
    }

    // ── OrderService ──────────────────────────────────────────
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepo;
        private readonly IProductRepository _productRepo;

        public OrderService(IOrderRepository orderRepo, IProductRepository productRepo)
        {
            _orderRepo = orderRepo;
            _productRepo = productRepo;
        }

        public async Task<(int total, IEnumerable<Order> items)> GetMyOrdersAsync(
            int userId, int page, int pageSize)
            => await _orderRepo.GetByUserIdPagedAsync(userId, page, pageSize);

        public async Task<Order?> GetByIdAsync(int id)
            => await _orderRepo.GetByIdAsync(id);

        public async Task<Order> CreateAsync(int userId, CreateOrderRequest request)
        {
            var orderItems = new List<OrderItem>();
            decimal totalAmount = 0;

            foreach (var item in request.Items)
            {
                var product = await _productRepo.GetByIdAsync(item.ProductId)
                    ?? throw new ArgumentException($"商品 {item.ProductId} 不存在");

                if (product.Stock < item.Quantity)
                    throw new InvalidOperationException($"商品「{product.Name}」库存不足");

                var subtotal = product.Price * item.Quantity;
                orderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    CostPrice = product.CostPrice,
                    Quantity = item.Quantity,
                    Subtotal = subtotal
                });
                totalAmount += subtotal;
            }

            totalAmount += request.ShippingFee;

            var order = new Order
            {
                OrderNo = $"LC{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}",
                UserId = userId,
                TotalAmount = totalAmount,
                ShippingFee = request.ShippingFee,
                Status = "pending",
                ShippingAddress = request.ShippingAddress,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var orderId = await _orderRepo.CreateAsync(order, orderItems);
            return await _orderRepo.GetByIdAsync(orderId)
                ?? throw new InvalidOperationException("Failed to retrieve created order");
        }
    }
}
