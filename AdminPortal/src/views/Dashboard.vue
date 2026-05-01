<template>
  <div class="space-y-6">
    <!-- 统计卡片 -->
    <div class="grid grid-cols-4 gap-4">
      <div v-for="card in statCards" :key="card.label"
        class="bg-white rounded-xl p-5 shadow-sm border border-gray-100">
        <div class="flex items-center justify-between mb-3">
          <span class="text-sm text-gray-500">{{ card.label }}</span>
          <component :is="card.icon" :size="20" class="text-gray-400" />
        </div>
        <div class="text-2xl font-bold text-gray-900">{{ card.value }}</div>
        <div class="text-xs text-green-500 mt-1">{{ card.sub }}</div>
      </div>
    </div>

    <!-- 图表区域 -->
    <div class="grid grid-cols-2 gap-6">
      <!-- 近7日销售趋势 -->
      <div class="bg-white rounded-xl p-5 shadow-sm border border-gray-100">
        <h3 class="font-semibold text-gray-800 mb-4">近7日销售趋势</h3>
        <v-chart :option="salesChartOption" style="height: 280px" autoresize />
      </div>
      <!-- 商品分类占比 -->
      <div class="bg-white rounded-xl p-5 shadow-sm border border-gray-100">
        <h3 class="font-semibold text-gray-800 mb-4">商品分类销售占比</h3>
        <v-chart :option="pieChartOption" style="height: 280px" autoresize />
      </div>
    </div>

    <!-- 热销商品 -->
    <div class="bg-white rounded-xl p-5 shadow-sm border border-gray-100">
      <h3 class="font-semibold text-gray-800 mb-4">热销商品 TOP 10</h3>
      <t-table :data="topProducts" :columns="topColumns" row-key="id" size="small" />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { use } from 'echarts/core'
import { LineChart, PieChart } from 'echarts/charts'
import { TitleComponent, TooltipComponent, GridComponent, LegendComponent } from 'echarts/components'
import { CanvasRenderer } from 'echarts/renderers'
import VChart from 'vue-echarts'
import { ShoppingCart, Package, Users, TrendingUp } from 'lucide-vue-next'
import api from '../api'

use([LineChart, PieChart, TitleComponent, TooltipComponent, GridComponent, LegendComponent, CanvasRenderer])

const overview = ref({ todayOrders: 0, todayRevenue: 0, totalProducts: 0, totalUsers: 0, pendingOrders: 0 })
const trend = ref<any[]>([])
const topProducts = ref<any[]>([])

const statCards = computed(() => [
  { label: '今日订单', value: overview.value.todayOrders, sub: '较昨日', icon: ShoppingCart },
  { label: '今日收入', value: `¥${overview.value.todayRevenue.toFixed(2)}`, sub: '实时统计', icon: TrendingUp },
  { label: '在售商品', value: overview.value.totalProducts, sub: '款', icon: Package },
  { label: '用户总数', value: overview.value.totalUsers, sub: '注册用户', icon: Users }
])

const salesChartOption = computed(() => ({
  tooltip: { trigger: 'axis' },
  grid: { left: 40, right: 20, top: 20, bottom: 30 },
  xAxis: { type: 'category', data: trend.value.map(t => t.date), axisLine: { show: false }, axisTick: { show: false } },
  yAxis: { type: 'value', splitLine: { lineStyle: { color: '#f5f5f5' } } },
  series: [{
    name: '营业额', type: 'line', data: trend.value.map(t => t.revenue),
    smooth: true, lineStyle: { color: '#1a1a1a', width: 2 },
    areaStyle: { color: { type: 'linear', x: 0, y: 0, x2: 0, y2: 1, colorStops: [{ offset: 0, color: 'rgba(26,26,26,0.15)' }, { offset: 1, color: 'rgba(26,26,26,0)' }] } }
  }]
}))

const pieChartOption = computed(() => ({
  tooltip: { trigger: 'item' },
  legend: { bottom: 0, left: 'center', icon: 'circle' },
  series: [{
    type: 'pie', radius: ['40%', '70%'], center: ['50%', '45%'],
    data: [
      { name: '蔬菜水果', value: 334 }, { name: '肉类海鲜', value: 254 },
      { name: '粮油调味', value: 176 }, { name: '乳品烘焙', value: 98 }, { name: '饮品零食', value: 128 }
    ],
    itemStyle: { borderRadius: 4 },
    color: ['#1a1a1a', '#555', '#888', '#bbb', '#ddd']
  }]
}))

const topColumns = [
  { colKey: 'id', title: 'ID', width: 60 },
  { colKey: 'name', title: '商品名称' },
  { colKey: 'price', title: '售价', cell: (h: any, { row }: any) => h('span', `¥${row.price}`) },
  { colKey: 'costPrice', title: '成本', cell: (h: any, { row }: any) => h('span', `¥${row.costPrice}`) },
  { colKey: 'salesCount', title: '累计销量' },
  {
    colKey: 'profitMargin', title: '利润率',
    cell: (h: any, { row }: any) => h('span', { class: `font-semibold ${row.profitMargin > 0.3 ? 'text-green-600' : row.profitMargin > 0.15 ? 'text-yellow-600' : 'text-red-500'}` },
      `${(row.profitMargin * 100).toFixed(1)}%`)
  }
]

onMounted(async () => {
  const [ov, tr, dash] = await Promise.all([
    api.get('/statistics/overview').catch(() => ({})),
    api.get('/statistics/sales-trend').catch(() => []),
    api.get('/aipricing/dashboard').catch(() => ({ topProducts: [] }))
  ])
  overview.value = (ov as any) || {}
  trend.value = Array.isArray(tr) ? tr : []
  topProducts.value = (dash as any)?.topProducts || []
})
</script>
