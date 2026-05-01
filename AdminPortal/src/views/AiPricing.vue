<template>
  <div class="space-y-6">
    <!-- 顶部控制栏 -->
    <div class="flex items-center justify-between">
      <div>
        <h2 class="text-xl font-bold text-gray-900">AI 智能定价中心</h2>
        <p class="text-sm text-gray-500 mt-1">基于销量趋势、库存水位自动优化售价，最大化利润</p>
      </div>
      <div class="flex gap-3">
        <t-button variant="outline" @click="loadData">
          <template #icon><RefreshCw :size="14" /></template>刷新数据
        </t-button>
        <t-button theme="default" class="!bg-gray-900 !text-white !border-0" :loading="triggering" @click="triggerAnalysis">
          <template #icon><Zap :size="14" /></template>立即运行 AI 分析
        </t-button>
      </div>
    </div>

    <!-- 总览卡片 -->
    <div class="grid grid-cols-4 gap-4">
      <div class="bg-white rounded-xl p-5 border border-gray-100 shadow-sm">
        <div class="text-sm text-gray-500 mb-2">30天总收入</div>
        <div class="text-2xl font-bold">¥{{ dashboard.totalRevenue?.toFixed(2) }}</div>
      </div>
      <div class="bg-white rounded-xl p-5 border border-gray-100 shadow-sm">
        <div class="text-sm text-gray-500 mb-2">30天总成本</div>
        <div class="text-2xl font-bold">¥{{ dashboard.totalCost?.toFixed(2) }}</div>
      </div>
      <div class="bg-white rounded-xl p-5 border border-gray-100 shadow-sm">
        <div class="text-sm text-gray-500 mb-2">30天毛利润</div>
        <div class="text-2xl font-bold text-green-600">¥{{ dashboard.totalProfit?.toFixed(2) }}</div>
      </div>
      <div class="bg-white rounded-xl p-5 border border-gray-100 shadow-sm">
        <div class="text-sm text-gray-500 mb-2">30天订单数</div>
        <div class="text-2xl font-bold">{{ dashboard.totalOrders }}</div>
      </div>
    </div>

    <div class="grid grid-cols-2 gap-6">
      <!-- 商品利润率气泡图 -->
      <div class="bg-white rounded-xl p-5 border border-gray-100 shadow-sm">
        <h3 class="font-semibold text-gray-800 mb-1">商品利润率分布</h3>
        <p class="text-xs text-gray-400 mb-4">气泡大小 = 销量，X轴 = 售价，Y轴 = 利润率</p>
        <v-chart :option="bubbleOption" style="height: 300px" autoresize />
      </div>

      <!-- 近7天调价记录折线图 -->
      <div class="bg-white rounded-xl p-5 border border-gray-100 shadow-sm">
        <h3 class="font-semibold text-gray-800 mb-1">AI 调价频次（近7天）</h3>
        <p class="text-xs text-gray-400 mb-4">每天 AI 自动调整价格次数</p>
        <v-chart :option="logTrendOption" style="height: 300px" autoresize />
      </div>
    </div>

    <!-- 商品定价监控表 -->
    <div class="bg-white rounded-xl border border-gray-100 shadow-sm overflow-hidden">
      <div class="px-5 py-4 border-b border-gray-100 flex items-center justify-between">
        <h3 class="font-semibold text-gray-800">商品定价实时监控</h3>
        <t-input v-model="productKeyword" placeholder="搜索商品" clearable class="w-48" />
      </div>
      <t-table :data="filteredProducts" :columns="productColumns" row-key="id" size="small" />
    </div>

    <!-- 调价日志 -->
    <div class="bg-white rounded-xl border border-gray-100 shadow-sm overflow-hidden">
      <div class="px-5 py-4 border-b border-gray-100 flex items-center justify-between">
        <h3 class="font-semibold text-gray-800">AI 调价日志</h3>
        <div class="flex gap-2">
          <t-select v-model="logDays" class="w-28" @change="loadLogs">
            <t-option :value="7" label="近7天" />
            <t-option :value="30" label="近30天" />
          </t-select>
        </div>
      </div>
      <t-table :data="pricingLogs" :columns="logColumns" row-key="id" size="small" max-height="400" />
    </div>

    <!-- AI 算法说明卡 -->
    <div class="bg-gradient-to-r from-gray-900 to-gray-700 rounded-xl p-6 text-white">
      <div class="flex items-start gap-4">
        <div class="text-4xl">🤖</div>
        <div>
          <h3 class="font-bold text-lg mb-2">AI 定价算法说明</h3>
          <div class="grid grid-cols-2 gap-4 text-sm text-gray-300">
            <div>
              <div class="text-white font-semibold mb-1">📈 涨价触发条件</div>
              <ul class="space-y-1">
                <li>• 近7天日均销量 &gt; 月均销量 × 1.3</li>
                <li>• 库存剩余 ≤ 安全库存阈值（默认10件）</li>
                <li>• 最大涨幅：当前售价 × 20%</li>
              </ul>
            </div>
            <div>
              <div class="text-white font-semibold mb-1">📉 降价触发条件</div>
              <ul class="space-y-1">
                <li>• 近7天日均销量 &lt; 月均销量 × 0.7</li>
                <li>• 最大降幅：当前售价 × 20%</li>
                <li>• 保底：成本 × (1 + 最低利润率15%)</li>
              </ul>
            </div>
            <div>
              <div class="text-white font-semibold mb-1">⏰ 运行频率</div>
              <ul class="space-y-1">
                <li>• 默认每30分钟自动分析一次</li>
                <li>• 可通过"立即运行"手动触发</li>
                <li>• 所有调整均记录日志可追溯</li>
              </ul>
            </div>
            <div>
              <div class="text-white font-semibold mb-1">🎯 优化目标</div>
              <ul class="space-y-1">
                <li>• 销量旺季：最大化单品利润</li>
                <li>• 销量淡季：保持流量防滞销</li>
                <li>• 库存紧张：控销保利润</li>
              </ul>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted, onUnmounted, h } from 'vue'
import { use } from 'echarts/core'
import { ScatterChart, BarChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, GridComponent, LegendComponent } from 'echarts/components'
import { CanvasRenderer } from 'echarts/renderers'
import VChart from 'vue-echarts'
import { RefreshCw, Zap, TrendingUp, TrendingDown } from 'lucide-vue-next'
import api from '../api'
import { MessagePlugin } from 'tdesign-vue-next'

use([ScatterChart, BarChart, TitleComponent, TooltipComponent, GridComponent, LegendComponent, CanvasRenderer])

const dashboard = ref<any>({ totalRevenue: 0, totalCost: 0, totalProfit: 0, totalOrders: 0, topProducts: [] })
const pricingLogs = ref<any[]>([])
const triggering = ref(false)
const logDays = ref(7)
const productKeyword = ref('')
let refreshTimer: any = null

const filteredProducts = computed(() => {
  const kw = productKeyword.value.toLowerCase()
  return (dashboard.value.topProducts || []).filter((p: any) =>
    !kw || p.name?.toLowerCase().includes(kw)
  )
})

// 气泡图：X=售价，Y=利润率，气泡大小=销量
const bubbleOption = computed(() => {
  const data = (dashboard.value.topProducts || []).map((p: any) => [
    p.price, (p.profitMargin * 100).toFixed(1), p.salesCount, p.name
  ])
  return {
    tooltip: {
      formatter: (params: any) => `${params.data[3]}<br/>售价: ¥${params.data[0]}<br/>利润率: ${params.data[1]}%<br/>销量: ${params.data[2]}`
    },
    grid: { left: 50, right: 20, top: 20, bottom: 40 },
    xAxis: { type: 'value', name: '售价(¥)', nameLocation: 'end' },
    yAxis: { type: 'value', name: '利润率(%)', splitLine: { lineStyle: { color: '#f5f5f5' } } },
    series: [{
      type: 'scatter',
      data,
      symbolSize: (d: any) => Math.max(10, Math.min(60, d[2] * 3)),
      itemStyle: {
        color: (params: any) => {
          const margin = Number(params.data[1])
          return margin > 30 ? '#16a34a' : margin > 15 ? '#ca8a04' : '#dc2626'
        },
        opacity: 0.8
      },
      label: { show: true, formatter: (p: any) => p.data[3], position: 'top', fontSize: 11 }
    }]
  }
})

// 调价趋势图：近7天每天调价次数
const logTrendOption = computed(() => {
  const days = 7
  const now = new Date()
  const dateLabels: string[] = []
  for (let i = days - 1; i >= 0; i--) {
    const d = new Date(now)
    d.setDate(d.getDate() - i)
    dateLabels.push(`${d.getMonth() + 1}-${d.getDate()}`)
  }
  const countMap: Record<string, number> = {}
  pricingLogs.value.forEach((log: any) => {
    const d = new Date(log.createdAt)
    const key = `${d.getMonth() + 1}-${d.getDate()}`
    countMap[key] = (countMap[key] || 0) + 1
  })
  return {
    tooltip: { trigger: 'axis' },
    grid: { left: 40, right: 20, top: 20, bottom: 30 },
    xAxis: { type: 'category', data: dateLabels, axisLine: { show: false }, axisTick: { show: false } },
    yAxis: { type: 'value', splitLine: { lineStyle: { color: '#f5f5f5' } }, minInterval: 1 },
    series: [{
      type: 'bar',
      data: dateLabels.map(d => countMap[d] || 0),
      itemStyle: { color: '#1a1a1a', borderRadius: [4, 4, 0, 0] },
      barWidth: '50%'
    }]
  }
})

const productColumns = [
  { colKey: 'name', title: '商品', ellipsis: true },
  { colKey: 'costPrice', title: '成本', cell: (h2: any, { row }: any) => `¥${row.costPrice}` },
  { colKey: 'price', title: '当前售价', cell: (h2: any, { row }: any) => h('span', { class: 'font-semibold' }, `¥${row.price}`) },
  {
    colKey: 'profitMargin', title: '利润率',
    cell: (h2: any, { row }: any) => {
      const m = (row.profitMargin * 100).toFixed(1)
      const cls = Number(m) > 30 ? 'text-green-600' : Number(m) > 15 ? 'text-yellow-600' : 'text-red-500'
      return h('span', { class: `font-bold ${cls}` }, `${m}%`)
    }
  },
  { colKey: 'salesCount', title: '总销量' },
  {
    colKey: 'trend', title: '定价建议',
    cell: (h2: any, { row }: any) => {
      const margin = row.profitMargin
      if (margin < 0.15) return h('span', { class: 'text-red-500 text-xs flex items-center gap-1' }, '⚠ 低于保底利润')
      if (margin > 0.40) return h('span', { class: 'text-blue-500 text-xs' }, '💡 可适当降价促量')
      return h('span', { class: 'text-green-600 text-xs' }, '✅ 定价合理')
    }
  }
]

const logColumns = [
  { colKey: 'product.name', title: '商品', cell: (h2: any, { row }: any) => row.product?.name || row.productId },
  { colKey: 'oldPrice', title: '原价', cell: (h2: any, { row }: any) => `¥${row.oldPrice}` },
  {
    colKey: 'newPrice', title: '新价格',
    cell: (h2: any, { row }: any) => {
      const up = row.newPrice > row.oldPrice
      return h('div', { class: `flex items-center gap-1 font-semibold ${up ? 'text-green-600' : 'text-blue-600'}` }, [
        h(up ? TrendingUp : TrendingDown, { size: 14 }),
        `¥${row.newPrice}`
      ])
    }
  },
  {
    colKey: 'profitMargin', title: '新利润率',
    cell: (h2: any, { row }: any) => `${(row.profitMargin * 100).toFixed(1)}%`
  },
  { colKey: 'salesLast7Days', title: '近7天销量' },
  { colKey: 'reason', title: '调价原因', ellipsis: true },
  { colKey: 'createdAt', title: '时间', width: 160, cell: (h2: any, { row }: any) => row.createdAt?.slice(0, 19).replace('T', ' ') }
]

async function triggerAnalysis() {
  triggering.value = true
  const res: any = await api.post('/aipricing/trigger').catch(() => null)
  triggering.value = false
  if (res) {
    MessagePlugin.success('AI 定价分析已完成，价格已自动更新')
    loadData()
  } else {
    MessagePlugin.error('分析失败，请确保后端服务已启动')
  }
}

async function loadLogs() {
  const res: any = await api.get('/aipricing/logs', { params: { days: logDays.value } }).catch(() => [])
  pricingLogs.value = Array.isArray(res) ? res : []
}

async function loadData() {
  const [dash] = await Promise.all([
    api.get('/aipricing/dashboard').catch(() => ({ totalRevenue: 0, totalCost: 0, totalProfit: 0, totalOrders: 0, topProducts: [] })),
    loadLogs()
  ])
  dashboard.value = (dash as any) || {}
}

onMounted(() => {
  loadData()
  // 每60秒自动刷新一次数据
  refreshTimer = setInterval(loadData, 60000)
})

onUnmounted(() => {
  if (refreshTimer) clearInterval(refreshTimer)
})
</script>
