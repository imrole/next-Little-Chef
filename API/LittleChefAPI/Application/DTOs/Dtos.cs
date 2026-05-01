// ============================================================
// Application Layer - DTOs（数据传输对象）
// ============================================================
namespace LittleChefAPI.Application.DTOs
{
    // ── 微信登录 ──────────────────────────────────────────────
    public record WxLoginRequest(string Code, string? NickName, string? AvatarUrl);

    public record WxLoginResult(string Token, int UserId, string Role);

    // ── 商品 ──────────────────────────────────────────────────
    public record ProductPagedResult(int Total, IEnumerable<object> Items);

    // ── 订单 ──────────────────────────────────────────────────
    public record CreateOrderRequest(
        List<OrderItemRequest> Items,
        string? ShippingAddress,
        decimal ShippingFee = 0);

    public record OrderItemRequest(int ProductId, int Quantity);
}
