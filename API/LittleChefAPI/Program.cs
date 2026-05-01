using System.Text;
using Dapper;
using LittleChefAPI.Application.Interfaces;
using LittleChefAPI.Application.Services;
using LittleChefAPI.Domain.Interfaces;
using LittleChefAPI.Infrastructure;
using LittleChefAPI.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ─────────────────────────────────────
//  配置文件（Release 发布运行修复）
// ─────────────────────────────────────
var baseDir = AppContext.BaseDirectory;
var configPath = Path.Combine(baseDir, "appsettings.json");
if (File.Exists(configPath))
{
    builder.Configuration.Sources.Clear();
    builder.Configuration.AddJsonFile(configPath, optional: false, reloadOnChange: true);
    var envConfigPath = Path.Combine(baseDir, $"appsettings.{builder.Environment.EnvironmentName}.json");
    if (File.Exists(envConfigPath))
        builder.Configuration.AddJsonFile(envConfigPath, optional: true, reloadOnChange: true);
}

// ─────────────────────────────────────
//  Infrastructure Layer — IoC 注册
// ─────────────────────────────────────
builder.Services.AddSingleton<IDbConnectionFactory, SqlServerConnectionFactory>();

// Repository（Scoped：每次 HTTP 请求一个实例）
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IPricingLogRepository, PricingLogRepository>();

// ─────────────────────────────────────
//  Application Layer — IoC 注册
// ─────────────────────────────────────
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAiPricingService, AiPricingService>();

// BackgroundService（Singleton：进程生命周期）
builder.Services.AddSingleton<AiPricingBackgroundService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<AiPricingBackgroundService>());

builder.Services.AddHttpClient();

// ─────────────────────────────────────
//  JWT Authentication
// ─────────────────────────────────────
var jwtKey = builder.Configuration["Jwt:SecretKey"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

// ─────────────────────────────────────
//  MVC + CORS + Swagger
// ─────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Little Chef API",
        Version = "v1",
        Description = "小厨师小程序 API（DDD + Dapper）"
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header. Example: Bearer {token}",
        Name = "Authorization", In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey, Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});

var app = builder.Build();

// ─────────────────────────────────────
//  数据库初始化（DDL + Seed）
// ─────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();
    using var conn = dbFactory.CreateConnection();
    conn.Open();

    var ddl = @"
        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Users')
        CREATE TABLE Users (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            OpenId NVARCHAR(200) NOT NULL,
            NickName NVARCHAR(200) NULL,
            AvatarUrl NVARCHAR(500) NULL,
            Phone NVARCHAR(50) NULL,
            Role NVARCHAR(50) NOT NULL DEFAULT 'customer',
            IsDisabled BIT NOT NULL DEFAULT 0,
            CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
        );

        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='AdminUsers')
        CREATE TABLE AdminUsers (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            Username NVARCHAR(100) NOT NULL,
            PasswordHash NVARCHAR(200) NOT NULL,
            DisplayName NVARCHAR(100) NOT NULL,
            Role NVARCHAR(50) NOT NULL DEFAULT 'admin',
            IsDisabled BIT NOT NULL DEFAULT 0,
            CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
            LastLoginAt DATETIME2 NULL
        );
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_AdminUsers_Username')
            CREATE UNIQUE INDEX IX_AdminUsers_Username ON AdminUsers(Username);

        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Categories')
        CREATE TABLE Categories (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            Name NVARCHAR(100) NOT NULL,
            Icon NVARCHAR(50) NULL,
            SortOrder INT NOT NULL DEFAULT 0
        );

        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Products')
        CREATE TABLE Products (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            CategoryId INT NOT NULL,
            Name NVARCHAR(200) NOT NULL,
            Description NVARCHAR(MAX) NULL,
            ImageUrl NVARCHAR(500) NULL,
            CostPrice DECIMAL(18,2) NOT NULL DEFAULT 0,
            Price DECIMAL(18,2) NOT NULL DEFAULT 0,
            AiSuggestedPrice DECIMAL(18,2) NULL,
            Stock INT NOT NULL DEFAULT 0,
            SalesCount INT NOT NULL DEFAULT 0,
            IsOnSale BIT NOT NULL DEFAULT 1,
            CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
            UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
            FOREIGN KEY (CategoryId) REFERENCES Categories(Id)
        );

        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='Orders')
        CREATE TABLE Orders (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            OrderNo NVARCHAR(50) NOT NULL,
            UserId INT NOT NULL,
            TotalAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
            ShippingFee DECIMAL(18,2) NOT NULL DEFAULT 0,
            Status NVARCHAR(50) NOT NULL DEFAULT 'pending',
            ShippingAddress NVARCHAR(500) NULL,
            WxPayTradeNo NVARCHAR(200) NULL,
            Carrier NVARCHAR(100) NULL,
            TrackingNumber NVARCHAR(100) NULL,
            EstimatedDelivery DATETIME2 NULL,
            ActualDelivery DATETIME2 NULL,
            LogisticsNote NVARCHAR(500) NULL,
            CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
            UpdatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
            FOREIGN KEY (UserId) REFERENCES Users(Id)
        );
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Orders_OrderNo')
            CREATE UNIQUE INDEX IX_Orders_OrderNo ON Orders(OrderNo);

        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='OrderItems')
        CREATE TABLE OrderItems (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            OrderId INT NOT NULL,
            ProductId INT NOT NULL,
            ProductName NVARCHAR(200) NOT NULL,
            UnitPrice DECIMAL(18,2) NOT NULL,
            CostPrice DECIMAL(18,2) NOT NULL,
            Quantity INT NOT NULL,
            Subtotal DECIMAL(18,2) NOT NULL,
            FOREIGN KEY (OrderId) REFERENCES Orders(Id),
            FOREIGN KEY (ProductId) REFERENCES Products(Id)
        );

        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='LogisticsEvents')
        CREATE TABLE LogisticsEvents (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            OrderId INT NOT NULL,
            Status NVARCHAR(50) NOT NULL,
            Description NVARCHAR(500) NULL,
            OperatorName NVARCHAR(100) NULL,
            CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
            FOREIGN KEY (OrderId) REFERENCES Orders(Id)
        );

        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name='PricingLogs')
        CREATE TABLE PricingLogs (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            ProductId INT NOT NULL,
            OldPrice DECIMAL(18,2) NOT NULL,
            NewPrice DECIMAL(18,2) NOT NULL,
            CostPrice DECIMAL(18,2) NOT NULL,
            SalesLast7Days INT NOT NULL DEFAULT 0,
            SalesLast30Days INT NOT NULL DEFAULT 0,
            ProfitMargin DECIMAL(18,4) NOT NULL DEFAULT 0,
            Reason NVARCHAR(MAX) NOT NULL,
            CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
            FOREIGN KEY (ProductId) REFERENCES Products(Id)
        );
    ";
    conn.Execute(ddl);

    // Seed 分类
    var catCount = conn.ExecuteScalar<int>("SELECT COUNT(1) FROM Categories");
    if (catCount == 0)
    {
        conn.Execute(@"
            INSERT INTO Categories (Name, Icon, SortOrder) VALUES
            (N'蔬菜水果', N'🥦', 1),
            (N'肉类海鲜', N'🥩', 2),
            (N'粮油调味', N'🌾', 3),
            (N'乳品烘焙', N'🥛', 4),
            (N'饮品零食', N'🍜', 5)");
        Console.WriteLine("[Seed] 已插入5个默认商品分类");
    }

    // Seed 超管（LittleChefAPI 也建表，AdminPortalApi 负责实际登录）
    var adminExists = conn.ExecuteScalar<int>("SELECT COUNT(1) FROM AdminUsers WHERE Username = 'admin'");
    if (adminExists == 0)
    {
        conn.Execute(
            @"INSERT INTO AdminUsers (Username, PasswordHash, DisplayName, Role, IsDisabled, CreatedAt)
              VALUES (@Username, @Hash, @DisplayName, @Role, 0, @Now)",
            new
            {
                Username = "admin",
                Hash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                DisplayName = "超级管理员",
                Role = "superadmin",
                Now = DateTime.UtcNow
            });
        Console.WriteLine("[Seed] 已创建默认超管账号 admin/admin123");
    }
}

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Little Chef API v1"));
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
