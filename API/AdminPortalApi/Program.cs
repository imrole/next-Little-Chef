using System.Text;
using AdminPortalApi.Application.Interfaces;
using AdminPortalApi.Application.Services;
using AdminPortalApi.Domain.Interfaces;
using AdminPortalApi.Infrastructure;
using AdminPortalApi.Infrastructure.Repositories;
using Dapper;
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

// Repository（Scoped）
builder.Services.AddScoped<IAdminUserRepository, AdminUserRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IPricingLogRepository, PricingLogRepository>();
builder.Services.AddScoped<IStatisticsRepository, StatisticsRepository>();

// ─────────────────────────────────────
//  Application Layer — IoC 注册
// ─────────────────────────────────────
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAdminAuthService, AdminAuthService>();
builder.Services.AddScoped<IAdminAccountService, AdminAccountService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IStatisticsService, StatisticsService>();
builder.Services.AddScoped<IAiPricingService, AiPricingService>();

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
        Title = "Little Chef Admin Portal API",
        Version = "v1",
        Description = "小厨师后台管理 API（DDD + Dapper）"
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
//  确保超管账号存在（Seed）
// ─────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>();
    using var conn = dbFactory.CreateConnection();
    var exists = conn.ExecuteScalar<int>("SELECT COUNT(1) FROM AdminUsers WHERE Username = 'admin'");
    if (exists == 0)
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
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Little Chef Admin Portal API v1"));
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
