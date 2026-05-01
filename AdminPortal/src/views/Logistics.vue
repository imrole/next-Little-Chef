<template>
  <div class="space-y-4">

    <!-- 统计卡片 -->
    <div class="grid grid-cols-4 gap-4">
      <div v-for="stat in stats" :key="stat.label" class="bg-white rounded-xl p-4 shadow-sm border border-gray-100">
        <div class="text-2xl font-bold" :class="stat.color">{{ stat.value }}</div>
        <div class="text-sm text-gray-500 mt-1">{{ stat.label }}</div>
      </div>
    </div>

    <!-- 筛选 -->
    <div class="flex items-center gap-3">
      <t-select v-model="statusFilter" placeholder="全部状态" clearable class="w-40" @change="loadOrders">
        <t-option value="paid" label="待备货" />
        <t-option value="preparing" label="备货中" />
        <t-option value="shipped" label="配送中" />
        <t-option value="delivered" label="已完成" />
        <t-option value="cancelled" label="已取消" />
      </t-select>
      <t-input v-model="keyword" placeholder="搜索订单号/收货人" class="w-52" @enter="loadOrders" />
      <t-button theme="default" variant="outline" @click="loadOrders">搜索</t-button>
      <span class="ml-auto text-sm text-gray-500">共 {{ pagination.total }} 条</span>
    </div>

    <!-- 订单列表 -->
    <div class="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
      <t-table :data="orders" :columns="columns" row-key="id" :loading="loading"
        :pagination="pagination" @page-change="onPageChange">
        <template #status="{ row }">
          <t-tag :theme="statusTheme(row.status)" size="small">{{ statusLabel(row.status) }}</t-tag>
        </template>
        <template #carrier="{ row }">
          <span class="text-sm">{{ row.carrier || '—' }}</span>
        </template>
        <template #trackingNumber="{ row }">
          <span class="text-sm font-mono">{{ row.trackingNumber || '—' }}</span>
        </template>
        <template #action="{ row }">
          <t-button theme="primary" variant="outline" size="small" @click="openDelivery(row)">
            物流处理
          </t-button>
        </template>
      </t-table>
    </div>

    <!-- 物流处理弹窗 -->
    <t-dialog v-model:visible="dlgVisible" header="物流处理" width="600px" :footer="false">
      <div v-if="current" class="space-y-4">
        <!-- 订单基本信息 -->
        <div class="bg-gray-50 rounded-lg p-4 text-sm space-y-1">
          <div class="flex justify-between"><span class="text-gray-500">订单号</span><span class="font-mono">{{ current.orderNo }}</span></div>
          <div class="flex justify-between"><span class="text-gray-500">收货地址</span><span>{{ current.shippingAddress }}</span></div>
          <div class="flex justify-between"><span class="text-gray-500">当前状态</span>
            <t-tag :theme="statusTheme(current.status)" size="small">{{ statusLabel(current.status) }}</t-tag>
          </div>
        </div>

        <!-- 物流信息表单 -->
        <t-form ref="formRef" :data="form" label-width="100px">
          <t-form-item label="承运商">
            <t-select v-model="form.carrier" clearable placeholder="选择承运商" class="w-full">
              <t-option value="顺丰速运" label="顺丰速运" />
              <t-option value="京东物流" label="京东物流" />
              <t-option value="圆通速递" label="圆通速递" />
              <t-option value="中通快递" label="中通快递" />
              <t-option value="韵达快递" label="韵达快递" />
              <t-option value="邮政EMS" label="邮政EMS" />
              <t-option value="同城配送" label="同城配送" />
              <t-option value="上门自提" label="上门自提" />
            </t-select>
          </t-form-item>
          <t-form-item label="运单号">
            <t-input v-model="form.trackingNumber" placeholder="请输入运单号" />
          </t-form-item>
          <t-form-item label="预计送达">
            <t-date-picker v-model="form.estimatedDelivery" enable-time-picker class="w-full" />
          </t-form-item>
          <t-form-item label="物流备注">
            <t-textarea v-model="form.logisticsNote" placeholder="可选备注信息" :autosize="{ minRows: 2, maxRows: 4 }" />
          </t-form-item>
          <t-form-item label="状态变更">
            <t-select v-model="form.status" placeholder="选择目标状态" class="w-full">
              <t-option value="preparing" label="备货中" />
              <t-option value="shipped" label="已发货/配送中" />
              <t-option value="delivered" label="已送达/已完成" />
              <t-option value="cancelled" label="取消" />
            </t-select>
          </t-form-item>
        </t-form>

        <div class="flex justify-end gap-3">
          <t-button @click="dlgVisible = false">取消</t-button>
          <t-button theme="primary" :loading="saving" @click="saveDelivery">保存</t-button>
        </div>
      </div>
    </t-dialog>

    <!-- 物流历史弹窗 -->
    <t-dialog v-model:visible="historyVisible" header="物流轨迹" width="500px" :footer="false">
      <div class="space-y-3">
        <div v-if="logisticsHistory.length === 0" class="text-gray-400 text-sm text-center py-8">暂无物流轨迹记录</div>
        <div v-for="ev in logisticsHistory" :key="ev.id" class="flex gap-3 text-sm">
          <div class="flex-shrink-0 w-2 h-2 mt-2 rounded-full bg-blue-500"></div>
          <div>
            <div class="font-medium">{{ statusLabel(ev.status) }}</div>
            <div class="text-gray-500">{{ ev.description }}</div>
            <div class="text-xs text-gray-400 mt-1">{{ ev.createdAt?.slice(0, 19).replace('T', ' ') }} · {{ ev.operatorName }}</div>
          </div>
        </div>
      </div>
    </t-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import api from '../api'
import { MessagePlugin } from 'tdesign-vue-next'

const orders = ref<any[]>([])
const loading = ref(false)
const dlgVisible = ref(false)
const historyVisible = ref(false)
const saving = ref(false)
const statusFilter = ref('')
const keyword = ref('')
const current = ref<any>(null)
const logisticsHistory = ref<any[]>([])
const pagination = reactive({ current: 1, pageSize: 15, total: 0 })

const form = reactive({
  carrier: '',
  trackingNumber: '',
  estimatedDelivery: null as string | null,
  logisticsNote: '',
  status: ''
})

const statusMap: Record<string, { label: string; theme: string }> = {
  pending: { label: '待付款', theme: 'warning' },
  paid: { label: '待备货', theme: 'primary' },
  preparing: { label: '备货中', theme: 'primary' },
  shipped: { label: '配送中', theme: 'success' },
  delivered: { label: '已完成', theme: 'default' },
  completed: { label: '已完成', theme: 'default' },
  cancelled: { label: '已取消', theme: 'danger' }
}
const statusLabel = (s: string) => statusMap[s]?.label || s
const statusTheme = (s: string) => statusMap[s]?.theme || 'default'

const columns = [
  { colKey: 'orderNo', title: '订单号', width: 200, ellipsis: true },
  { colKey: 'user.nickName', title: '用户', cell: (_: any, { row }: any) => row.user?.nickName || row.userId },
  { colKey: 'status', title: '状态', width: 100, slot: 'status' },
  { colKey: 'carrier', title: '承运商', width: 120, slot: 'carrier' },
  { colKey: 'trackingNumber', title: '运单号', width: 160, ellipsis: true, slot: 'trackingNumber' },
  { colKey: 'createdAt', title: '下单时间', width: 180, cell: (_: any, { row }: any) => row.createdAt?.slice(0, 19).replace('T', ' ') },
  { colKey: 'action', title: '操作', width: 100, fixed: 'right', slot: 'action' }
]

async function loadOrders() {
  loading.value = true
  const res: any = await api.get('/orders', {
    params: {
      status: statusFilter.value || undefined,
      page: pagination.current,
      pageSize: pagination.pageSize
    }
  }).catch(() => ({ total: 0, items: [] }))
  orders.value = res?.items || []
  pagination.total = res?.total || 0
  loading.value = false

  // 更新统计
  stats[0].value = res?.total || 0
}

async function openDelivery(row: any) {
  current.value = { ...row }
  form.carrier = row.carrier || ''
  form.trackingNumber = row.trackingNumber || ''
  form.estimatedDelivery = row.estimatedDelivery
  form.logisticsNote = row.logisticsNote || ''
  form.status = ''
  dlgVisible.value = true

  // 加载物流历史
  const hist: any[] = await api.get(`/orders/${row.id}/logistics`).catch(() => [])
  logisticsHistory.value = hist
}

async function saveDelivery() {
  saving.value = true
  await api.put(`/orders/${current.value.id}/delivery`, {
    carrier: form.carrier,
    trackingNumber: form.trackingNumber,
    estimatedDelivery: form.estimatedDelivery,
    logisticsNote: form.logisticsNote,
    status: form.status
  }).catch(err => { throw err })
  saving.value = false
  dlgVisible.value = false
  MessagePlugin.success('物流信息已保存')
  loadOrders()
}

function onPageChange({ current: c, pageSize }: any) {
  pagination.current = c; pagination.pageSize = pageSize; loadOrders()
}

const stats = reactive([
  { label: '全部订单', value: 0, color: 'text-gray-800' },
  { label: '待备货', value: 0, color: 'text-blue-600' },
  { label: '配送中', value: 0, color: 'text-orange-500' },
  { label: '已完成', value: 0, color: 'text-green-600' }
])

onMounted(loadOrders)
</script>
