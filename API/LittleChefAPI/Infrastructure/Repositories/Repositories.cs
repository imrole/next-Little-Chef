// ============================================================
// Infrastructure Layer - Repository Implementations（Dapper）
// ============================================================
using Dapper;
using LittleChefAPI.Domain.Entities;
using LittleChefAPI.Domain.Interfaces;

namespace LittleChefAPI.Infrastructure.Repositories
{
    // ── UserRepository ────────────────────────────────────────
    public class UserRepository : IUserRepository
    {
        private readonly IDbConnectionFactory _db;
        public UserRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<User?> GetByOpenIdAsync(string openId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<User>(
                "SELECT * FROM Users WHERE OpenId = @OpenId", new { OpenId = openId });
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<User>(
                "SELECT * FROM Users WHERE Id = @Id", new { Id = id });
        }

        public async Task<int> CreateAsync(string openId, string? nickName, string? avatarUrl)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO Users (OpenId, NickName, AvatarUrl, Role, IsDisabled, CreatedAt)
                  OUTPUT INSERTED.Id
                  VALUES (@OpenId, @NickName, @AvatarUrl, 'customer', 0, @Now)",
                new { OpenId = openId, NickName = nickName, AvatarUrl = avatarUrl, Now = DateTime.UtcNow });
        }

        public async Task UpdateProfileAsync(int id, string? nickName, string? avatarUrl)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE Users SET NickName = COALESCE(@NickName, NickName), AvatarUrl = COALESCE(@AvatarUrl, AvatarUrl) WHERE Id = @Id",
                new { NickName = nickName, AvatarUrl = avatarUrl, Id = id });
        }
    }

    // ── ProductRepository ─────────────────────────────────────
    public class ProductRepository : IProductRepository
    {
        private readonly IDbConnectionFactory _db;
        public ProductRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<(int total, IEnumerable<Product> items)> GetPagedAsync(
            int? categoryId, string? keyword, int page, int pageSize)
        {
            var where = "WHERE p.IsOnSale = 1";
            var p = new DynamicParameters();
            p.Add("offset", (page - 1) * pageSize);
            p.Add("pageSize", pageSize);

            if (categoryId.HasValue) { where += " AND p.CategoryId = @categoryId"; p.Add("categoryId", categoryId.Value); }
            if (!string.IsNullOrWhiteSpace(keyword)) { where += " AND p.Name LIKE @kw"; p.Add("kw", $"%{keyword}%"); }

            using var conn = _db.CreateConnection();
            var total = await conn.ExecuteScalarAsync<int>(
                $"SELECT COUNT(1) FROM Products p {where}", p);
            var items = await conn.QueryAsync<Product>(
                $@"SELECT p.*, c.Name AS CategoryName
                   FROM Products p LEFT JOIN Categories c ON p.CategoryId = c.Id
                   {where}
                   ORDER BY p.SalesCount DESC
                   OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY", p);
            return (total, items);
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<Product>(
                @"SELECT p.*, c.Name AS CategoryName
                  FROM Products p LEFT JOIN Categories c ON p.CategoryId = c.Id
                  WHERE p.Id = @Id", new { Id = id });
        }

        public async Task<IEnumerable<Product>> GetOnSaleAsync()
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<Product>("SELECT * FROM Products WHERE IsOnSale = 1");
        }

        public async Task UpdatePriceAsync(int id, decimal newPrice, DateTime updatedAt)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE Products SET Price = @Price, AiSuggestedPrice = @Price, UpdatedAt = @Now WHERE Id = @Id",
                new { Price = newPrice, Now = updatedAt, Id = id });
        }

        public async Task DeductStockAsync(int id, int quantity)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE Products SET Stock = Stock - @qty, SalesCount = SalesCount + @qty WHERE Id = @Id",
                new { qty = quantity, Id = id });
        }

        public async Task<(int sales7, int sales30)> GetSalesStatsAsync(int productId, DateTime now)
        {
            using var conn = _db.CreateConnection();
            var sales7 = await conn.ExecuteScalarAsync<int>(
                @"SELECT ISNULL(SUM(oi.Quantity),0) FROM OrderItems oi
                  JOIN Orders o ON oi.OrderId = o.Id
                  WHERE oi.ProductId = @Id AND o.CreatedAt >= @from AND o.Status != 'cancelled'",
                new { Id = productId, from = now.AddDays(-7) });
            var sales30 = await conn.ExecuteScalarAsync<int>(
                @"SELECT ISNULL(SUM(oi.Quantity),0) FROM OrderItems oi
                  JOIN Orders o ON oi.OrderId = o.Id
                  WHERE oi.ProductId = @Id AND o.CreatedAt >= @from AND o.Status != 'cancelled'",
                new { Id = productId, from = now.AddDays(-30) });
            return (sales7, sales30);
        }
    }

    // ── CategoryRepository ────────────────────────────────────
    public class CategoryRepository : ICategoryRepository
    {
        private readonly IDbConnectionFactory _db;
        public CategoryRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<IEnumerable<Category>> GetAllAsync()
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<Category>("SELECT * FROM Categories ORDER BY SortOrder");
        }
    }

    // ── OrderRepository ───────────────────────────────────────
    public class OrderRepository : IOrderRepository
    {
        private readonly IDbConnectionFactory _db;
        public OrderRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<(int total, IEnumerable<Order> items)> GetByUserIdPagedAsync(
            int userId, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            var total = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM Orders WHERE UserId = @userId", new { userId });
            var orders = (await conn.QueryAsync<Order>(
                @"SELECT * FROM Orders WHERE UserId = @userId
                  ORDER BY CreatedAt DESC
                  OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY",
                new { userId, offset = (page - 1) * pageSize, pageSize })).ToList();

            if (orders.Count > 0)
            {
                var ids = orders.Select(o => o.Id).ToList();
                var items = await conn.QueryAsync<OrderItem>(
                    "SELECT * FROM OrderItems WHERE OrderId IN @ids", new { ids });
                var lookup = items.GroupBy(i => i.OrderId).ToDictionary(g => g.Key, g => g.ToList());
                foreach (var o in orders)
                    if (lookup.TryGetValue(o.Id, out var oi)) o.Items = oi;
            }
            return (total, orders);
        }

        public async Task<Order?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            var order = await conn.QueryFirstOrDefaultAsync<Order>(
                "SELECT * FROM Orders WHERE Id = @Id", new { Id = id });
            if (order == null) return null;

            order.Items = (await conn.QueryAsync<OrderItem>(
                "SELECT * FROM OrderItems WHERE OrderId = @Id", new { Id = id })).ToList();
            return order;
        }

        public async Task<int> CreateAsync(Order order, IEnumerable<OrderItem> items)
        {
            using var conn = _db.CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                var orderId = await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO Orders (OrderNo, UserId, TotalAmount, ShippingFee, Status, ShippingAddress, CreatedAt, UpdatedAt)
                      OUTPUT INSERTED.Id
                      VALUES (@OrderNo, @UserId, @TotalAmount, @ShippingFee, @Status, @ShippingAddress, @CreatedAt, @UpdatedAt)",
                    order, tx);

                foreach (var item in items)
                {
                    await conn.ExecuteAsync(
                        @"INSERT INTO OrderItems (OrderId, ProductId, ProductName, UnitPrice, CostPrice, Quantity, Subtotal)
                          VALUES (@OrderId, @ProductId, @ProductName, @UnitPrice, @CostPrice, @Quantity, @Subtotal)",
                        new
                        {
                            OrderId = orderId, item.ProductId, item.ProductName,
                            item.UnitPrice, item.CostPrice, item.Quantity, item.Subtotal
                        }, tx);

                    await conn.ExecuteAsync(
                        "UPDATE Products SET Stock = Stock - @qty, SalesCount = SalesCount + @qty WHERE Id = @Id",
                        new { qty = item.Quantity, Id = item.ProductId }, tx);
                }

                tx.Commit();
                return orderId;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }

    // ── PricingLogRepository ──────────────────────────────────
    public class PricingLogRepository : IPricingLogRepository
    {
        private readonly IDbConnectionFactory _db;
        public PricingLogRepository(IDbConnectionFactory db) { _db = db; }

        public async Task CreateAsync(
            int productId, decimal oldPrice, decimal newPrice, decimal costPrice,
            int sales7, int sales30, decimal margin, string reason, DateTime now)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                @"INSERT INTO PricingLogs (ProductId, OldPrice, NewPrice, CostPrice, SalesLast7Days, SalesLast30Days, ProfitMargin, Reason, CreatedAt)
                  VALUES (@ProductId, @OldPrice, @NewPrice, @CostPrice, @S7, @S30, @Margin, @Reason, @Now)",
                new { ProductId = productId, OldPrice = oldPrice, NewPrice = newPrice, CostPrice = costPrice,
                      S7 = sales7, S30 = sales30, Margin = margin, Reason = reason, Now = now });
        }
    }
}
