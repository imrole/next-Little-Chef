# 🍳 Little Chef 小厨师电商平台

> 基于 .NET 10 + SQL Server + 微信小程序 + Vue3 的全栈电商系统，内置 AI 动态定价引擎

---

## 📁 项目结构

```
Little Chef/
├── API/LittleChefAPI/          # 后端 .NET 10 Web API
├── WeChatUI/                   # 微信小程序
└── AdminPortal/                # Vue3 后台管理系统
```

---

## 🚀 快速启动

### 1. 后端 API（.NET 10 + SQL Server）

```bash
# 修改连接字符串（appsettings.json）
"DefaultConnection": "Server=localhost;Database=LittleChefDB;Trusted_Connection=True;TrustServerCertificate=True;"

# 启动（自动执行数据库迁移）
cd API/LittleChefAPI
dotnet run

# Swagger 文档
http://localhost:5000/swagger
```

### 2. 后台管理（Vue3 + TDesign）

```bash
cd AdminPortal
npm install
npm run dev

# 访问
http://localhost:3000
```

### 3. 微信小程序

用**微信开发者工具**打开 `WeChatUI/` 目录，修改 `app.js` 中的 `BASE_URL` 为你的 API 地址。

---

## 🏗️ 技术栈

| 层级 | 技术 |
|------|------|
| 后端 API | .NET 10 Web API + EF Core 9 + SQL Server |
| 认证 | JWT Bearer Token |
| 小程序 | 原生微信小程序 WXML/WXSS/JS |
| 管理后台 | Vue 3 + Vite 5 + TDesign + Tailwind CSS |
| 图表 | ECharts 5 + vue-echarts |
| AI定价 | .NET BackgroundService 定时任务 |

---

## 📱 微信小程序页面

| 页面 | 路径 | 说明 |
|------|------|------|
| 首页 | `pages/index` | Banner + 分类 + 商品推荐 |
| 购物车 | `pages/cart` | 商品数量管理 + 结算 |
| 结算 | `pages/checkout` | 地址 + 配送 + 支付 |
| 活动 | `pages/activity` | 地图 + 活动列表 |
| 消息 | `pages/message` | 订单/促销/系统消息 |
| 我的 | `pages/profile` | 用户信息 + 订单 |
| 商品详情 | `pages/product/detail` | 详情 + 加购 + 立即购买 |
| 搜索 | `pages/search` | 关键词搜索 |
| 分类 | `pages/category` | 分类商品列表 |

---

## 🖥️ 后台管理页面

| 页面 | 说明 |
|------|------|
| 数据总览 | 今日订单/收入 + 销售趋势折线图 + 热销排行 |
| 商品管理 | 增删改查 + 利润率颜色标注 |
| 订单管理 | 筛选 + 详情 + 状态更新 |
| AI 智能定价 | 实时监控 + 气泡图 + 调价日志 + 手动触发 |

---

## 🤖 AI 动态定价算法

```
触发条件（每30分钟自动运行一次，也可手动触发）：

涨价 ↑：
  - 近7天日均销量 > 月均销量 × 1.3（需求旺盛）
  - 库存 ≤ 10件（控销保利润）
  - 最大涨幅：+20%

降价 ↓：
  - 近7天日均销量 < 月均销量 × 0.7（销量低迷）
  - 最大降幅：-20%

保底：新价格 ≥ 成本 × 1.15（保证15%最低利润率）

所有调价记录存入 PricingLogs 表，可在后台查看完整历史。
```

---

## 🔑 API 主要接口

| 接口 | 方法 | 说明 |
|------|------|------|
| `/api/auth/wx-login` | POST | 微信登录换取 JWT |
| `/api/products` | GET/POST/PUT/DELETE | 商品 CRUD |
| `/api/categories` | GET/POST | 分类管理 |
| `/api/orders` | GET/POST | 订单管理 |
| `/api/orders/my` | GET | 用户自己的订单 |
| `/api/orders/{id}/status` | PUT | 更新订单状态 |
| `/api/aipricing/trigger` | POST | 手动触发 AI 定价 |
| `/api/aipricing/logs` | GET | 查看调价日志 |
| `/api/aipricing/dashboard` | GET | AI 定价总览数据 |
| `/api/statistics/overview` | GET | 今日数据总览 |
| `/api/statistics/sales-trend` | GET | 近N天销售趋势 |

---

## ⚙️ 环境变量配置

`API/LittleChefAPI/appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;..."
  },
  "WxMiniApp": {
    "AppId": "YOUR_APPID",
    "AppSecret": "YOUR_SECRET"
  },
  "Jwt": {
    "SecretKey": "YOUR_SECRET_KEY_MIN_32_CHARS"
  },
  "AIPricing": {
    "CheckIntervalMinutes": 30,
    "MinProfitMargin": 0.15,
    "MaxPriceAdjustmentPercent": 0.20,
    "LowStockThreshold": 10
  }
}
```
