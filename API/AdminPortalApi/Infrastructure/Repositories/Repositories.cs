// ============================================================
// Infrastructure Layer - Repository Implementations（Dapper）
// ============================================================
using Dapper;
using AdminPortalApi.Domain.Entities;
using AdminPortalApi.Domain.Interfaces;

namespace AdminPortalApi.Infrastructure.Repositories
{
    // ── AdminUserRepository ───────────────────────────────────
    public class AdminUserRepository : IAdminUserRepository
    {
        private readonly IDbConnectionFactory _db;
        public AdminUserRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<IEnumerable<object>> GetAllAsync()
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync(
                "SELECT Id, Username, DisplayName, Role, IsDisabled, CreatedAt, LastLoginAt FROM AdminUsers ORDER BY CreatedAt DESC"))
                .Cast<object>();
        }

        public async Task<AdminUser?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<AdminUser>(
                "SELECT * FROM AdminUsers WHERE Id = @Id", new { Id = id });
        }

        public async Task<AdminUser?> GetByUsernameAsync(string username)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<AdminUser>(
                "SELECT * FROM AdminUsers WHERE Username = @Username", new { Username = username });
        }

        public async Task<bool> UsernameExistsAsync(string username)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM AdminUsers WHERE Username = @Username", new { Username = username }) > 0;
        }

        public async Task<int> CreateAsync(string username, string passwordHash, string displayName, string role)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO AdminUsers (Username, PasswordHash, DisplayName, Role, IsDisabled, CreatedAt)
                  OUTPUT INSERTED.Id
                  VALUES (@Username, @Hash, @DisplayName, @Role, 0, @Now)",
                new { Username = username, Hash = passwordHash, DisplayName = displayName, Role = role, Now = DateTime.UtcNow });
        }

        public async Task UpdateAsync(int id, string displayName, string role)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE AdminUsers SET DisplayName = @DisplayName, Role = @Role WHERE Id = @Id",
                new { DisplayName = displayName, Role = role, Id = id });
        }

        public async Task UpdatePasswordAsync(int id, string passwordHash)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE AdminUsers SET PasswordHash = @Hash WHERE Id = @Id",
                new { Hash = passwordHash, Id = id });
        }

        public async Task SetDisabledAsync(int id, bool isDisabled)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE AdminUsers SET IsDisabled = @IsDisabled WHERE Id = @Id",
                new { IsDisabled = isDisabled, Id = id });
        }

        public async Task<int> DeleteAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteAsync(
                "DELETE FROM AdminUsers WHERE Id = @Id", new { Id = id });
        }

        public async Task UpdateLastLoginAsync(int id, DateTime loginAt)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE AdminUsers SET LastLoginAt = @Now WHERE Id = @Id",
                new { Now = loginAt, Id = id });
        }
    }

    // ── UserRepository ────────────────────────────────────────
    public class UserRepository : IUserRepository
    {
        private readonly IDbConnectionFactory _db;
        public UserRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<(int total, IEnumerable<User> items)> GetPagedAsync(
            string? keyword, string? role, bool? isDisabled, int page, int pageSize)
        {
            var where = "WHERE 1=1";
            var p = new DynamicParameters();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                where += " AND (NickName LIKE @kw OR Phone LIKE @kw OR OpenId LIKE @kw)";
                p.Add("kw", $"%{keyword}%");
            }
            if (!string.IsNullOrWhiteSpace(role)) { where += " AND Role = @role"; p.Add("role", role); }
            if (isDisabled.HasValue) { where += " AND IsDisabled = @disabled"; p.Add("disabled", isDisabled.Value); }

            p.Add("offset", (page - 1) * pageSize);
            p.Add("pageSize", pageSize);

            using var conn = _db.CreateConnection();
            var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(1) FROM Users {where}", p);
            var items = await conn.QueryAsync<User>(
                $@"SELECT Id, OpenId, NickName, AvatarUrl, Phone, Role, IsDisabled, CreatedAt
                   FROM Users {where}
                   ORDER BY CreatedAt DESC
                   OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY", p);
            return (total, items);
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<User>(
                "SELECT * FROM Users WHERE Id = @Id", new { Id = id });
        }

        public async Task UpdateAsync(int id, string? nickName, string? phone, string? role)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE Users SET NickName=@NickName, Phone=@Phone, Role=@Role WHERE Id=@Id",
                new { NickName = nickName, Phone = phone, Role = role, Id = id });
        }

        public async Task SetDisabledAsync(int id, bool isDisabled)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE Users SET IsDisabled = @IsDisabled WHERE Id = @Id",
                new { IsDisabled = isDisabled, Id = id });
        }

        public async Task<int> DeleteAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteAsync("DELETE FROM Users WHERE Id = @Id", new { Id = id });
        }

        public async Task<int> GetOrderCountAsync(int userId)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM Orders WHERE UserId = @Id", new { Id = userId });
        }

        public async Task<decimal> GetTotalSpentAsync(int userId)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<decimal>(
                "SELECT ISNULL(SUM(TotalAmount),0) FROM Orders WHERE UserId = @Id AND Status != 'cancelled'",
                new { Id = userId });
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

        public async Task<int> CreateAsync(string name, string? icon, int sortOrder)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                "INSERT INTO Categories (Name, Icon, SortOrder) OUTPUT INSERTED.Id VALUES (@Name, @Icon, @SortOrder)",
                new { Name = name, Icon = icon, SortOrder = sortOrder });
        }

        public async Task<int> UpdateAsync(int id, string name, string? icon, int sortOrder)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteAsync(
                "UPDATE Categories SET Name=@Name, Icon=@Icon, SortOrder=@SortOrder WHERE Id=@Id",
                new { Name = name, Icon = icon, SortOrder = sortOrder, Id = id });
        }

        public async Task<int> DeleteAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteAsync("DELETE FROM Categories WHERE Id = @Id", new { Id = id });
        }
    }

    // ── ProductRepository ─────────────────────────────────────
    public class ProductRepository : IProductRepository
    {
        private readonly IDbConnectionFactory _db;
        public ProductRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<(int total, IEnumerable<Product> items)> GetPagedAsync(
            int? categoryId, string? keyword, bool? isOnSale, int page, int pageSize)
        {
            var where = "WHERE 1=1";
            var p = new DynamicParameters();
            p.Add("offset", (page - 1) * pageSize);
            p.Add("pageSize", pageSize);

            if (categoryId.HasValue) { where += " AND p.CategoryId = @categoryId"; p.Add("categoryId", categoryId.Value); }
            if (!string.IsNullOrWhiteSpace(keyword)) { where += " AND p.Name LIKE @kw"; p.Add("kw", $"%{keyword}%"); }
            if (isOnSale.HasValue) { where += " AND p.IsOnSale = @isOnSale"; p.Add("isOnSale", isOnSale.Value); }

            using var conn = _db.CreateConnection();
            var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(1) FROM Products p {where}", p);
            var items = await conn.QueryAsync<Product>(
                $@"SELECT p.*, c.Name AS CategoryName
                   FROM Products p LEFT JOIN Categories c ON p.CategoryId = c.Id
                   {where}
                   ORDER BY p.CreatedAt DESC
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

        public async Task<int> CreateAsync(Product product)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO Products (CategoryId, Name, Description, ImageUrl, CostPrice, Price, Stock, SalesCount, IsOnSale, CreatedAt, UpdatedAt)
                  OUTPUT INSERTED.Id
                  VALUES (@CategoryId, @Name, @Description, @ImageUrl, @CostPrice, @Price, @Stock, 0, @IsOnSale, @CreatedAt, @UpdatedAt)",
                product);
        }

        public async Task<int> UpdateAsync(Product product)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteAsync(
                @"UPDATE Products SET CategoryId=@CategoryId, Name=@Name, Description=@Description,
                  ImageUrl=@ImageUrl, CostPrice=@CostPrice, Price=@Price, Stock=@Stock,
                  IsOnSale=@IsOnSale, UpdatedAt=@UpdatedAt WHERE Id=@Id",
                product);
        }

        public async Task<int> SoftDeleteAsync(int id)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteAsync(
                "UPDATE Products SET IsOnSale = 0, UpdatedAt = @Now WHERE Id = @Id",
                new { Now = DateTime.UtcNow, Id = id });
        }

        public async Task UpdatePriceAsync(int id, decimal price, DateTime updatedAt)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "UPDATE Products SET Price = @Price, AiSuggestedPrice = @Price, UpdatedAt = @Now WHERE Id = @Id",
                new { Price = price, Now = updatedAt, Id = id });
        }

        public async Task<(int sales7, int sales30)> GetSalesStatsAsync(int productId, DateTime now)
        {
            using var conn = _db.CreateConnection();
            var s7 = await conn.ExecuteScalarAsync<int>(
                @"SELECT ISNULL(SUM(oi.Quantity),0) FROM OrderItems oi
                  JOIN Orders o ON oi.OrderId = o.Id
                  WHERE oi.ProductId = @Id AND o.CreatedAt >= @from AND o.Status != 'cancelled'",
                new { Id = productId, from = now.AddDays(-7) });
            var s30 = await conn.ExecuteScalarAsync<int>(
                @"SELECT ISNULL(SUM(oi.Quantity),0) FROM OrderItems oi
                  JOIN Orders o ON oi.OrderId = o.Id
                  WHERE oi.ProductId = @Id AND o.CreatedAt >= @from AND o.Status != 'cancelled'",
                new { Id = productId, from = now.AddDays(-30) });
            return (s7, s30);
        }

        public async Task<object> GetAiDashboardAsync(DateTime from30)
        {
            using var conn = _db.CreateConnection();
            var totalRevenue = await conn.ExecuteScalarAsync<decimal>(
                "SELECT ISNULL(SUM(TotalAmount),0) FROM Orders WHERE Status != 'cancelled' AND CreatedAt >= @from",
                new { from = from30 });
            var totalCost = await conn.ExecuteScalarAsync<decimal>(
                @"SELECT ISNULL(SUM(oi.CostPrice * oi.Quantity),0)
                  FROM OrderItems oi JOIN Orders o ON oi.OrderId = o.Id
                  WHERE o.CreatedAt >= @from AND o.Status != 'cancelled'",
                new { from = from30 });
            var totalOrders = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM Orders WHERE CreatedAt >= @from", new { from = from30 });
            var topProducts = await conn.QueryAsync(
                @"SELECT TOP 10 Id, Name, Price, CostPrice, SalesCount,
                  CASE WHEN Price > 0 THEN (Price - CostPrice) / Price ELSE 0 END AS ProfitMargin
                  FROM Products ORDER BY SalesCount DESC");
            return new { totalRevenue, totalCost, totalProfit = totalRevenue - totalCost, totalOrders, topProducts };
        }
    }

    // ── OrderRepository ───────────────────────────────────────
    public class OrderRepository : IOrderRepository
    {
        private readonly IDbConnectionFactory _db;
        public OrderRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<(int total, IEnumerable<Order> items)> GetPagedAsync(
            string? status, string? keyword, int page, int pageSize)
        {
            var where = "WHERE 1=1";
            var p = new DynamicParameters();
            if (!string.IsNullOrEmpty(status)) { where += " AND o.Status = @status"; p.Add("status", status); }
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                where += " AND (o.OrderNo LIKE @kw OR u.NickName LIKE @kw)";
                p.Add("kw", $"%{keyword}%");
            }
            p.Add("offset", (page - 1) * pageSize);
            p.Add("pageSize", pageSize);

            using var conn = _db.CreateConnection();
            var total = await conn.ExecuteScalarAsync<int>(
                $"SELECT COUNT(1) FROM Orders o LEFT JOIN Users u ON o.UserId = u.Id {where}", p);
            var orders = (await conn.QueryAsync<Order>(
                $@"SELECT o.*, u.NickName AS UserNickName
                   FROM Orders o LEFT JOIN Users u ON o.UserId = u.Id
                   {where}
                   ORDER BY o.CreatedAt DESC
                   OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY", p)).ToList();

            if (orders.Count > 0)
            {
                var ids = orders.Select(o => o.Id).ToList();
                var items = await conn.QueryAsync<OrderItem>(
                    "SELECT * FROM OrderItems WHERE OrderId IN @ids", new { ids });
                var events = await conn.QueryAsync<LogisticsEvent>(
                    "SELECT * FROM LogisticsEvents WHERE OrderId IN @ids", new { ids });

                var itemsLookup = items.GroupBy(i => i.OrderId).ToDictionary(g => g.Key, g => g.ToList());
                var eventsLookup = events.GroupBy(e => e.OrderId).ToDictionary(g => g.Key, g => g.ToList());
                foreach (var order in orders)
                {
                    if (itemsLookup.TryGetValue(order.Id, out var oi)) order.Items = oi;
                    if (eventsLookup.TryGetValue(order.Id, out var ev)) order.LogisticsEvents = ev;
                }
            }
            return (total, orders);
        }

        public async Task<Order?> GetByIdAsync(int id)
        {
            using var conn = _db.CreateConnection();
            var order = await conn.QueryFirstOrDefaultAsync<Order>(
                @"SELECT o.*, u.NickName AS UserNickName
                  FROM Orders o LEFT JOIN Users u ON o.UserId = u.Id
                  WHERE o.Id = @Id", new { Id = id });
            if (order == null) return null;

            order.Items = (await conn.QueryAsync<OrderItem>(
                "SELECT * FROM OrderItems WHERE OrderId = @Id", new { Id = id })).ToList();
            order.LogisticsEvents = (await conn.QueryAsync<LogisticsEvent>(
                "SELECT * FROM LogisticsEvents WHERE OrderId = @Id ORDER BY CreatedAt DESC",
                new { Id = id })).ToList();
            return order;
        }

        public async Task<int> UpdateStatusAsync(int id, string status, DateTime updatedAt)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteAsync(
                "UPDATE Orders SET Status = @Status, UpdatedAt = @Now WHERE Id = @Id",
                new { Status = status, Now = updatedAt, Id = id });
        }

        public async Task UpdateDeliveryAsync(int id, string? carrier, string? trackingNumber,
            DateTime? estimatedDelivery, string? logisticsNote, string? status,
            string? operatorName, DateTime now)
        {
            using var conn = _db.CreateConnection();
            var order = await conn.QueryFirstOrDefaultAsync<Order>(
                "SELECT * FROM Orders WHERE Id = @Id", new { Id = id });
            if (order == null) return;

            var sets = new List<string> { "UpdatedAt = @Now" };
            var p = new DynamicParameters();
            p.Add("Id", id); p.Add("Now", now);

            if (carrier != null) { sets.Add("Carrier = @Carrier"); p.Add("Carrier", carrier); }
            if (trackingNumber != null) { sets.Add("TrackingNumber = @TrackingNumber"); p.Add("TrackingNumber", trackingNumber); }
            if (estimatedDelivery.HasValue) { sets.Add("EstimatedDelivery = @EstimatedDelivery"); p.Add("EstimatedDelivery", estimatedDelivery.Value); }
            if (logisticsNote != null) { sets.Add("LogisticsNote = @LogisticsNote"); p.Add("LogisticsNote", logisticsNote); }

            if (!string.IsNullOrEmpty(status) && status != order.Status)
            {
                sets.Add("Status = @NewStatus");
                p.Add("NewStatus", status);
                await conn.ExecuteAsync(
                    @"INSERT INTO LogisticsEvents (OrderId, Status, Description, OperatorName, CreatedAt)
                      VALUES (@OrderId, @Status, @Description, @OperatorName, @CreatedAt)",
                    new
                    {
                        OrderId = id, Status = status,
                        Description = $"状态从「{order.Status}」变更为「{status}」",
                        OperatorName = operatorName ?? "管理员",
                        CreatedAt = now
                    });
            }

            await conn.ExecuteAsync($"UPDATE Orders SET {string.Join(", ", sets)} WHERE Id = @Id", p);
        }

        public async Task<IEnumerable<LogisticsEvent>> GetLogisticsEventsAsync(int orderId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<LogisticsEvent>(
                "SELECT * FROM LogisticsEvents WHERE OrderId = @Id ORDER BY CreatedAt DESC",
                new { Id = orderId });
        }
    }

    // ── PricingLogRepository ──────────────────────────────────
    public class PricingLogRepository : IPricingLogRepository
    {
        private readonly IDbConnectionFactory _db;
        public PricingLogRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<IEnumerable<PricingLog>> GetLogsAsync(int? productId, int days)
        {
            using var conn = _db.CreateConnection();
            var from = DateTime.UtcNow.AddDays(-days);
            var p = new DynamicParameters();
            p.Add("from", from);
            var where = "WHERE pl.CreatedAt >= @from";
            if (productId.HasValue) { where += " AND pl.ProductId = @productId"; p.Add("productId", productId.Value); }

            return await conn.QueryAsync<PricingLog>(
                $@"SELECT pl.*, p.Name AS ProductName
                   FROM PricingLogs pl LEFT JOIN Products p ON pl.ProductId = p.Id
                   {where}
                   ORDER BY pl.CreatedAt DESC
                   OFFSET 0 ROWS FETCH NEXT 200 ROWS ONLY", p);
        }

        public async Task CreateAsync(int productId, decimal oldPrice, decimal newPrice, decimal costPrice,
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

    // ── StatisticsRepository ──────────────────────────────────
    public class StatisticsRepository : IStatisticsRepository
    {
        private readonly IDbConnectionFactory _db;
        public StatisticsRepository(IDbConnectionFactory db) { _db = db; }

        public async Task<(int TodayOrders, decimal TodayRevenue, int TotalProducts, int TotalUsers, int PendingOrders)>
            GetOverviewAsync(DateTime todayStart)
        {
            using var conn = _db.CreateConnection();
            var todayOrders = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM Orders WHERE CreatedAt >= @todayStart", new { todayStart });
            var todayRevenue = await conn.ExecuteScalarAsync<decimal>(
                "SELECT ISNULL(SUM(TotalAmount),0) FROM Orders WHERE CreatedAt >= @todayStart AND Status != 'cancelled'",
                new { todayStart });
            var totalProducts = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM Products WHERE IsOnSale = 1");
            var totalUsers = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Users");
            var pendingOrders = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM Orders WHERE Status = 'pending'");
            return (todayOrders, todayRevenue, totalProducts, totalUsers, pendingOrders);
        }

        public async Task<IEnumerable<object>> GetSalesTrendAsync(int days)
        {
            using var conn = _db.CreateConnection();
            var now = DateTime.UtcNow;
            var result = new List<object>();

            for (int i = days - 1; i >= 0; i--)
            {
                var date = now.AddDays(-i).Date;
                var nextDate = date.AddDays(1);
                var revenue = await conn.ExecuteScalarAsync<decimal>(
                    "SELECT ISNULL(SUM(TotalAmount),0) FROM Orders WHERE CreatedAt >= @date AND CreatedAt < @nextDate AND Status != 'cancelled'",
                    new { date, nextDate });
                var count = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM Orders WHERE CreatedAt >= @date AND CreatedAt < @nextDate",
                    new { date, nextDate });
                result.Add(new { date = date.ToString("MM-dd"), revenue, count });
            }
            return result;
        }
    }
}
