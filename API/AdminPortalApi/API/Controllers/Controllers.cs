// ============================================================
// Presentation Layer - Controllers（AdminPortalApi）
// 只做路由/参数绑定/HTTP 状态映射，业务委托 Application Service。
// ============================================================
using AdminPortalApi.Application.DTOs;
using AdminPortalApi.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminPortalApi.API.Controllers
{
    // ── AdminAuthController ───────────────────────────────────
    [ApiController]
    [Route("api/admin-auth")]
    public class AdminAuthController : ControllerBase
    {
        private readonly IAdminAuthService _authService;
        public AdminAuthController(IAdminAuthService authService) { _authService = authService; }

        [HttpPost("token")]
        public async Task<IActionResult> Token([FromBody] AdminLoginRequest req)
        {
            try
            {
                var result = await _authService.LoginAsync(req);
                return Ok(new
                {
                    access_token = result.AccessToken, token_type = result.TokenType,
                    expires_in = result.ExpiresIn, role = result.Role,
                    display_name = result.DisplayName, admin_id = result.AdminId
                });
            }
            catch (ArgumentException ex) { return BadRequest(new { error = "invalid_request", error_description = ex.Message }); }
            catch (UnauthorizedAccessException ex) { return Unauthorized(new { error = "invalid_grant", error_description = ex.Message }); }
        }

        [HttpGet("me")]
        [Authorize(Roles = "admin,superadmin,logistics")]
        public async Task<IActionResult> Me()
        {
            var adminIdStr = User.FindFirst("admin_id")?.Value;
            if (adminIdStr == null) return Unauthorized();
            var admin = await _authService.GetMeAsync(int.Parse(adminIdStr));
            if (admin == null) return NotFound();
            return Ok(new { admin.Id, admin.Username, admin.DisplayName, admin.Role, admin.LastLoginAt, admin.CreatedAt });
        }

        [HttpPut("change-password")]
        [Authorize(Roles = "admin,superadmin,logistics")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
        {
            var adminIdStr = User.FindFirst("admin_id")?.Value;
            if (adminIdStr == null) return Unauthorized();
            try
            {
                await _authService.ChangePasswordAsync(int.Parse(adminIdStr), req);
                return Ok(new { message = "密码修改成功" });
            }
            catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        }
    }

    // ── AdminAccountsController ───────────────────────────────
    [ApiController]
    [Route("api/admin/accounts")]
    [Authorize(Roles = "superadmin")]
    public class AdminAccountsController : ControllerBase
    {
        private readonly IAdminAccountService _accountService;
        public AdminAccountsController(IAdminAccountService accountService) { _accountService = accountService; }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _accountService.GetAllAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _accountService.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateAdminRequest req)
        {
            try { return Ok(await _accountService.CreateAsync(req)); }
            catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateAdminRequest req)
        {
            try { return Ok(await _accountService.UpdateAsync(id, req)); }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpPut("{id}/reset-password")]
        public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordRequest req)
        {
            try { await _accountService.ResetPasswordAsync(id, req); return Ok(new { message = "密码已重置" }); }
            catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpPut("{id}/disable")]
        public async Task<IActionResult> SetDisabled(int id, [FromBody] SetDisabledRequest req)
        {
            try
            {
                await _accountService.SetDisabledAsync(id, req);
                return Ok(new { message = req.IsDisabled ? "账号已禁用" : "账号已启用" });
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var selfIdStr = User.FindFirst("admin_id")?.Value;
            int? selfId = selfIdStr != null ? int.Parse(selfIdStr) : null;
            try { await _accountService.DeleteAsync(id, selfId); return NoContent(); }
            catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
            catch (KeyNotFoundException) { return NotFound(); }
        }
    }

    // ── AdminUsersController ──────────────────────────────────
    [ApiController]
    [Route("api/admin/users")]
    [Authorize(Roles = "admin,superadmin,logistics")]
    public class AdminUsersController : ControllerBase
    {
        private readonly IAdminUserService _userService;
        public AdminUsersController(IAdminUserService userService) { _userService = userService; }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? keyword, [FromQuery] string? role,
            [FromQuery] bool? isDisabled, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var (total, items) = await _userService.GetPagedAsync(keyword, role, isDisabled, page, pageSize);
            return Ok(new { total, items });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _userService.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateUserRequest req)
        {
            try
            {
                var isSuperAdmin = User.IsInRole("superadmin");
                var result = await _userService.UpdateAsync(id, req, isSuperAdmin);
                return Ok(result);
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (UnauthorizedAccessException) { return Forbid(); }
        }

        [HttpPut("{id}/disable")]
        public async Task<IActionResult> SetDisabled(int id, [FromBody] SetUserDisabledRequest req)
        {
            try
            {
                await _userService.SetDisabledAsync(id, req);
                return Ok(new { message = req.IsDisabled ? "用户已封禁" : "用户已解封" });
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "superadmin")]
        public async Task<IActionResult> Delete(int id)
        {
            try { await _userService.DeleteAsync(id); return NoContent(); }
            catch (KeyNotFoundException) { return NotFound(); }
        }
    }

    // ── CategoriesController ──────────────────────────────────
    [ApiController]
    [Route("api/categories")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        public CategoriesController(ICategoryService categoryService) { _categoryService = categoryService; }

        [HttpGet]
        [Authorize(Roles = "admin,superadmin")]
        public async Task<IActionResult> GetAll() => Ok(await _categoryService.GetAllAsync());

        [HttpPost]
        [Authorize(Roles = "admin,superadmin")]
        public async Task<IActionResult> Create([FromBody] CategoryRequest req)
            => Ok(await _categoryService.CreateAsync(req));

        [HttpPut("{id}")]
        [Authorize(Roles = "admin,superadmin")]
        public async Task<IActionResult> Update(int id, [FromBody] CategoryRequest req)
        {
            try { return Ok(await _categoryService.UpdateAsync(id, req)); }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "superadmin")]
        public async Task<IActionResult> Delete(int id)
        {
            try { await _categoryService.DeleteAsync(id); return NoContent(); }
            catch (KeyNotFoundException) { return NotFound(); }
        }
    }

    // ── ProductsController ────────────────────────────────────
    [ApiController]
    [Route("api/products")]
    [Authorize(Roles = "admin,superadmin")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        public ProductsController(IProductService productService) { _productService = productService; }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? categoryId, [FromQuery] string? keyword,
            [FromQuery] bool? isOnSale, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var (total, items) = await _productService.GetPagedAsync(categoryId, keyword, isOnSale, page, pageSize);
            return Ok(new { total, items });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            return product == null ? NotFound() : Ok(product);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProductRequest req)
            => Ok(await _productService.CreateAsync(req));

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ProductRequest req)
        {
            try { return Ok(await _productService.UpdateAsync(id, req)); }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try { await _productService.DeleteAsync(id); return NoContent(); }
            catch (KeyNotFoundException) { return NotFound(); }
        }
    }

    // ── OrdersController ──────────────────────────────────────
    [ApiController]
    [Route("api/orders")]
    [Authorize(Roles = "admin,superadmin,logistics")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        public OrdersController(IOrderService orderService) { _orderService = orderService; }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? status, [FromQuery] string? keyword,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var (total, items) = await _orderService.GetPagedAsync(status, keyword, page, pageSize);
            return Ok(new { total, items });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var order = await _orderService.GetByIdAsync(id);
            return order == null ? NotFound() : Ok(order);
        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest req)
        {
            try
            {
                await _orderService.UpdateStatusAsync(id, req);
                return Ok(new { message = "状态已更新", status = req.Status });
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpPut("{id}/delivery")]
        public async Task<IActionResult> UpdateDelivery(int id, [FromBody] UpdateDeliveryRequest req)
        {
            var operatorName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? "管理员";
            try
            {
                var order = await _orderService.UpdateDeliveryAsync(id, req, operatorName);
                return order == null ? NotFound() : Ok(order);
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpGet("{id}/logistics")]
        public async Task<IActionResult> GetLogistics(int id)
            => Ok(await _orderService.GetLogisticsAsync(id));
    }

    // ── StatisticsController ──────────────────────────────────
    [ApiController]
    [Route("api/statistics")]
    [Authorize(Roles = "admin,superadmin")]
    public class StatisticsController : ControllerBase
    {
        private readonly IStatisticsService _statisticsService;
        public StatisticsController(IStatisticsService statisticsService) { _statisticsService = statisticsService; }

        [HttpGet("overview")]
        public async Task<IActionResult> Overview()
        {
            var result = await _statisticsService.GetOverviewAsync();
            return Ok(result);
        }

        [HttpGet("sales-trend")]
        public async Task<IActionResult> SalesTrend([FromQuery] int days = 7)
            => Ok(await _statisticsService.GetSalesTrendAsync(days));
    }

    // ── AiPricingController ───────────────────────────────────
    [ApiController]
    [Route("api/aipricing")]
    [Authorize(Roles = "admin,superadmin")]
    public class AiPricingController : ControllerBase
    {
        private readonly IAiPricingService _aiPricingService;
        public AiPricingController(IAiPricingService aiPricingService) { _aiPricingService = aiPricingService; }

        [HttpPost("trigger")]
        public async Task<IActionResult> TriggerAnalysis()
        {
            var adjusted = await _aiPricingService.TriggerAnalysisAsync();
            return Ok(new { message = $"AI定价分析已完成，调整了 {adjusted} 个商品价格" });
        }

        [HttpGet("logs")]
        public async Task<IActionResult> GetLogs([FromQuery] int? productId, [FromQuery] int days = 7)
            => Ok(await _aiPricingService.GetLogsAsync(productId, days));

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
            => Ok(await _aiPricingService.GetDashboardAsync());
    }
}
