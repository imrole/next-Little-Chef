// ============================================================
// Application Layer - DTOs
// ============================================================
namespace AdminPortalApi.Application.DTOs
{
    // ── Auth ──────────────────────────────────────────────────
    public record AdminLoginRequest(string Username, string Password);
    public record AdminLoginResult(string AccessToken, string TokenType, int ExpiresIn,
        string Role, string DisplayName, int AdminId);
    public record ChangePasswordRequest(string OldPassword, string NewPassword);

    // ── Account Management ────────────────────────────────────
    public record CreateAdminRequest(string Username, string Password, string? DisplayName, string? Role);
    public record UpdateAdminRequest(string? DisplayName, string? Role);
    public record ResetPasswordRequest(string NewPassword);
    public record SetDisabledRequest(bool IsDisabled);

    // ── User Management ───────────────────────────────────────
    public record UpdateUserRequest(string? NickName, string? Phone, string? Role);
    public record SetUserDisabledRequest(bool IsDisabled);

    // ── Category ──────────────────────────────────────────────
    public record CategoryRequest(string Name, string? Icon, int SortOrder);

    // ── Product ───────────────────────────────────────────────
    public record ProductRequest(
        int CategoryId, string Name, string? Description, string? ImageUrl,
        decimal CostPrice, decimal Price, int Stock, bool IsOnSale = true);

    // ── Order ─────────────────────────────────────────────────
    public record UpdateStatusRequest(string Status);
    public record UpdateDeliveryRequest(
        string? Carrier, string? TrackingNumber,
        DateTime? EstimatedDelivery, string? LogisticsNote, string? Status);

    // ── Statistics ────────────────────────────────────────────
    public record OverviewResult(int TodayOrders, decimal TodayRevenue,
        int TotalProducts, int TotalUsers, int PendingOrders);
}
