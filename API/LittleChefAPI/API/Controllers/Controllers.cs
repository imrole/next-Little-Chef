// ============================================================
// Presentation Layer - Controllers（表现层）
// 只负责：路由、参数绑定、HTTP 状态码映射。
// 业务逻辑全部委托给 Application Layer Service。
// ============================================================
using LittleChefAPI.Application.DTOs;
using LittleChefAPI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleChefAPI.API.Controllers
{
    // ── AuthController ────────────────────────────────────────
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        public AuthController(IAuthService authService) { _authService = authService; }

        [HttpPost("wx-login")]
        public async Task<IActionResult> WxLogin([FromBody] WxLoginRequest req)
        {
            var result = await _authService.WxLoginAsync(req);
            return Ok(new { token = result.Token, userId = result.UserId, role = result.Role });
        }
    }

    // ── ProductsController ────────────────────────────────────
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        public ProductsController(IProductService productService) { _productService = productService; }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? categoryId,
            [FromQuery] string? keyword,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var (total, items) = await _productService.GetPagedAsync(categoryId, keyword, page, pageSize);
            return Ok(new { total, items });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            return product == null ? NotFound() : Ok(product);
        }
    }

    // ── CategoriesController ──────────────────────────────────
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        public CategoriesController(ICategoryService categoryService) { _categoryService = categoryService; }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var cats = await _categoryService.GetAllAsync();
            return Ok(cats);
        }
    }

    // ── OrdersController ──────────────────────────────────────
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        public OrdersController(IOrderService orderService) { _orderService = orderService; }

        [HttpGet("my")]
        [Authorize]
        public async Task<IActionResult> GetMyOrders(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
            var (total, items) = await _orderService.GetMyOrdersAsync(userId, page, pageSize);
            return Ok(new { total, items });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest req)
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
            try
            {
                var order = await _orderService.CreateAsync(userId, req);
                return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> GetById(int id)
        {
            var order = await _orderService.GetByIdAsync(id);
            return order == null ? NotFound() : Ok(order);
        }
    }
}
