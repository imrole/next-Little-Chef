// ============================================================
// Application Layer - AiPricingService（BackgroundService 实现）
// ============================================================
using LittleChefAPI.Application.Interfaces;
using LittleChefAPI.Domain.Interfaces;

namespace LittleChefAPI.Application.Services
{
    /// <summary>
    /// AI 动态定价后台服务。
    /// 依赖领域仓储接口，通过 IoC 容器注入，与具体数据库实现解耦。
    /// </summary>
    public class AiPricingBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly IConfiguration _config;
        private readonly ILogger<AiPricingBackgroundService> _logger;

        public AiPricingBackgroundService(
            IServiceProvider services,
            IConfiguration config,
            ILogger<AiPricingBackgroundService> logger)
        {
            _services = services;
            _config = config;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var interval = _config.GetValue<int>("AIPricing:CheckIntervalMinutes", 30);
            _logger.LogInformation("AI定价服务启动，每 {interval} 分钟检查一次", interval);

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(interval), stoppingToken);
                try
                {
                    using var scope = _services.CreateScope();
                    var pricingService = scope.ServiceProvider.GetRequiredService<IAiPricingService>();
                    await pricingService.RunPricingAnalysisAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "AI定价服务执行异常");
                }
            }
        }
    }

    /// <summary>AI 定价核心逻辑（Scoped，可被 Controller 手动触发）</summary>
    public class AiPricingService : IAiPricingService
    {
        private readonly IProductRepository _productRepo;
        private readonly IPricingLogRepository _pricingLogRepo;
        private readonly IConfiguration _config;
        private readonly ILogger<AiPricingService> _logger;

        public AiPricingService(
            IProductRepository productRepo,
            IPricingLogRepository pricingLogRepo,
            IConfiguration config,
            ILogger<AiPricingService> logger)
        {
            _productRepo = productRepo;
            _pricingLogRepo = pricingLogRepo;
            _config = config;
            _logger = logger;
        }

        public async Task RunPricingAnalysisAsync()
        {
            var minMargin = _config.GetValue<decimal>("AIPricing:MinProfitMargin", 0.15m);
            var maxAdj = _config.GetValue<decimal>("AIPricing:MaxPriceAdjustmentPercent", 0.20m);
            var lowStock = _config.GetValue<int>("AIPricing:LowStockThreshold", 10);

            var products = (await _productRepo.GetOnSaleAsync()).ToList();
            var now = DateTime.UtcNow;

            foreach (var product in products)
            {
                var (sales7, sales30) = await _productRepo.GetSalesStatsAsync(product.Id, now);

                var oldPrice = product.Price;
                var cost = product.CostPrice;
                var minPrice = cost * (1 + minMargin);
                var newPrice = CalculateOptimalPrice(oldPrice, cost, minPrice, maxAdj, sales7, sales30, product.Stock, lowStock);

                if (Math.Abs(newPrice - oldPrice) >= 0.01m)
                {
                    var margin = cost > 0 ? (newPrice - cost) / newPrice : 0;
                    var reason = BuildReason(sales7, sales30, product.Stock, lowStock, oldPrice, newPrice);

                    await _pricingLogRepo.CreateAsync(product.Id, oldPrice, newPrice, cost, sales7, sales30, margin, reason, now);
                    await _productRepo.UpdatePriceAsync(product.Id, newPrice, now);

                    _logger.LogInformation("商品[{id}]{name}: ¥{old} → ¥{new}", product.Id, product.Name, oldPrice, newPrice);
                }
            }
        }

        private static decimal CalculateOptimalPrice(
            decimal currentPrice, decimal cost, decimal minPrice, decimal maxAdj,
            int sales7, int sales30, int stock, int lowStock)
        {
            double dailyAvg7 = sales7 / 7.0;
            double dailyAvg30 = sales30 / 30.0;
            double trend = dailyAvg30 > 0 ? dailyAvg7 / dailyAvg30 : 1.0;
            decimal adjustFactor = 1.0m;

            if (stock <= lowStock && stock > 0) adjustFactor += 0.10m;
            if (trend > 1.3) adjustFactor += 0.08m;
            else if (trend > 1.1) adjustFactor += 0.04m;
            else if (trend < 0.7) adjustFactor -= 0.08m;
            else if (trend < 0.9) adjustFactor -= 0.04m;

            adjustFactor = Math.Max(1 - maxAdj, Math.Min(1 + maxAdj, adjustFactor));
            return Math.Max(Math.Round(currentPrice * adjustFactor, 2), minPrice);
        }

        private static string BuildReason(int s7, int s30, int stock, int lowStock, decimal oldPrice, decimal newPrice)
        {
            var parts = new List<string>();
            double d7 = s7 / 7.0, d30 = s30 / 30.0;
            double trend = d30 > 0 ? d7 / d30 : 1.0;
            if (stock <= lowStock) parts.Add($"库存仅剩{stock}件(预警线{lowStock})");
            if (trend > 1.1) parts.Add($"近7天日均销量({d7:F1})高于月均({d30:F1})，需求旺盛");
            else if (trend < 0.9) parts.Add($"近7天日均销量({d7:F1})低于月均({d30:F1})，促销降价");
            parts.Add(newPrice > oldPrice ? "上调售价" : "下调售价");
            return string.Join("；", parts);
        }
    }
}
