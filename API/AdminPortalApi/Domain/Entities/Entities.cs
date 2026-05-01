// ============================================================
// Domain Layer - Entities（领域实体，纯 POCO）
// ============================================================
namespace AdminPortalApi.Domain.Entities
{
    public class AdminUser
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Role { get; set; } = "admin";
        public bool IsDisabled { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
    }

    public class User
    {
        public int Id { get; set; }
        public string OpenId { get; set; } = string.Empty;
        public string? NickName { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Phone { get; set; }
        public string Role { get; set; } = "customer";
        public bool IsDisabled { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public int SortOrder { get; set; }
    }

    public class Product
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public decimal CostPrice { get; set; }
        public decimal Price { get; set; }
        public decimal? AiSuggestedPrice { get; set; }
        public int Stock { get; set; }
        public int SalesCount { get; set; }
        public bool IsOnSale { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class Order
    {
        public int Id { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string? UserNickName { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal ShippingFee { get; set; }
        public string Status { get; set; } = "pending";
        public string? ShippingAddress { get; set; }
        public string? WxPayTradeNo { get; set; }
        public string? Carrier { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime? EstimatedDelivery { get; set; }
        public DateTime? ActualDelivery { get; set; }
        public string? LogisticsNote { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<OrderItem> Items { get; set; } = new();
        public List<LogisticsEvent> LogisticsEvents { get; set; } = new();
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public decimal CostPrice { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class LogisticsEvent
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? OperatorName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PricingLog
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public decimal OldPrice { get; set; }
        public decimal NewPrice { get; set; }
        public decimal CostPrice { get; set; }
        public int SalesLast7Days { get; set; }
        public int SalesLast30Days { get; set; }
        public decimal ProfitMargin { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
