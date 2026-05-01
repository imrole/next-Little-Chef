<template>
  <div class="space-y-4">
    <!-- 筛选 -->
    <div class="flex items-center gap-3">
      <t-select v-model="statusFilter" placeholder="全部状态" clearable class="w-40" @change="loadOrders">
        <t-option value="pending" label="待付款" />
        <t-option value="paid" label="待备货" />
        <t-option value="preparing" label="备货中" />
        <t-option value="shipped" label="配送中" />
        <t-option value="delivered" label="已完成" />
        <t-option value="cancelled" label="已取消" />
      </t-select>
      <t-input v-model="keyword" placeholder="搜索订单号" class="w-48" @enter="loadOrders" />
      <t-button theme="default" variant="outline" @click="loadOrders">搜索</t-button>
      <span class="ml-auto text-sm text-gray-500">共 {{ pagination.total }} 条订单</span>
    </div>

    <div class="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
      <t-table :data="orders" :columns="columns" row-key="id" :loading="loading"
        :pagination="pagination" @page-change="onPageChange" expand-icon />
    </div>

    <!-- 订单详情弹窗 -->
    <t-dialog v-model:visible="detailVisible" header="订单详情" width="700px" :footer="false">
      <div v-if="currentOrder" class="space-y-4">
        <div class="grid grid-cols-2 gap-4 text-sm">
          <div><span class="text-gray-500">订单号：</span>{{ currentOrder.orderNo }}</div>
          <div><span class="text-gray-500">状态：</span>
            <t-tag :theme="statusTheme(currentOrder.status)">{{ statusLabel(currentOrder.status) }}</t-tag>
          </div>
          <div><span class="text-gray-500">用户：</span>{{ currentOrder.user?.nickName || currentOrder.userId }}</div>
          <div><span class="text-gray-500">下单时间：</span>{{ currentOrder.createdAt }}</div>
          <div class="col-span-2"><span class="text-gray-500">收货地址：</span>{{ currentOrder.shippingAddress || '未填写' }}</div>
        </div>
        <t-divider />
        <div class="space-y-2">
          <div v-for="item in currentOrder.items" :key="item.id" class="flex items-center justify-between py-2 border-b border-gray-50">
            <div class="flex items-center gap-3">
              <img :src="item.product?.imageUrl || 'https://placehold.co/48x48'" class="w-12 h-12 rounded-lg object-cover" />
              <div>
                <div class="font-medium text-sm">{{ item.productName }}</div>
                <div class="text-xs text-gray-500">¥{{ item.unitPrice }} × {{ item.quantity }}</div>
              </div>
            </div>
            <span class="font-semibold">¥{{ item.subtotal }}</span>
          </div>
        </div>
        <div class="flex justify-between font-bold text-base pt-2">
          <span>合计（含运费）</span>
          <span>¥{{ currentOrder.totalAmount }}</span>
        </div>
        <!-- 更新状态 + 物流信息 -->
        <t-divider />
        <div class="text-sm font-medium text-gray-700 mb-2">物流信息</div>
        <div class="grid grid-cols-2 gap-3 text-sm mb-3">
          <div><span class="text-gray-500">承运商：</span>{{ currentOrder.carrier || '—' }}</div>
          <div><span class="text-gray-500">运单号：</span><span class="font-mono">{{ currentOrder.trackingNumber || '—' }}</span></div>
          <div><span class="text-gray-500">预计送达：</span>{{ currentOrder.estimatedDelivery?.slice(0,10) || '—' }}</div>
        </div>
        <div class="flex gap-2 pt-2">
          <t-select v-model="newStatus" placeholder="更新订单状态" class="flex-1">
            <t-option value="paid" label="标记待备货" />
            <t-option value="preparing" label="标记备货中" />
            <t-option value="shipped" label="标记已发货" />
            <t-option value="delivered" label="标记已完成" />
            <t-option value="cancelled" label="取消订单" />
          </t-select>
          <t-button theme="default" class="!bg-gray-900 !text-white !border-0" @click="updateStatus">确认更新</t-button>
        </div>
      </div>
    </t-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, h } from 'vue'
import { Eye } from 'lucide-vue-next'
import api from '../api'
import { MessagePlugin } from 'tdesign-vue-next'

const orders = ref<any[]>([])
const loading = ref(false)
const statusFilter = ref('')
const keyword = ref('')
const detailVisible = ref(false)
const currentOrder = ref<any>(null)
const newStatus = ref('')
const pagination = reactive({ current: 1, pageSize: 15, total: 0 })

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
  { colKey: 'user.nickName', title: '用户', cell: (h2: any, { row }: any) => row.user?.nickName || row.userId },
  {
    colKey: 'status', title: '状态', width: 100,
    cell: (h2: any, { row }: any) => h('t-tag', { theme: statusTheme(row.status), size: 'small' }, statusLabel(row.status))
  },
  { colKey: 'totalAmount', title: '金额', cell: (h2: any, { row }: any) => `¥${row.totalAmount}` },
  { colKey: 'createdAt', title: '下单时间', width: 180, cell: (h2: any, { row }: any) => row.createdAt?.slice(0, 19).replace('T', ' ') },
  {
    colKey: 'action', title: '操作', width: 80, fixed: 'right',
    cell: (h2: any, { row }: any) => h('button', { class: 'text-blue-500 hover:text-blue-700', onClick: () => openDetail(row) },
      h(Eye, { size: 16 }))
  }
]

async function loadOrders() {
  loading.value = true
  const res: any = await api.get('/orders', {
    params: { status: statusFilter.value || undefined, page: pagination.current, pageSize: pagination.pageSize }
  }).catch(() => ({ total: 0, items: [] }))
  orders.value = res?.items || []
  pagination.total = res?.total || 0
  loading.value = false
}

function openDetail(row: any) {
  currentOrder.value = row
  newStatus.value = ''
  detailVisible.value = true
}

async function updateStatus() {
  if (!newStatus.value) return
  await api.put(`/orders/${currentOrder.value.id}/status`, { status: newStatus.value }).catch(console.error)
  MessagePlugin.success('状态已更新')
  detailVisible.value = false
  loadOrders()
}

function onPageChange({ current, pageSize }: any) {
  pagination.current = current; pagination.pageSize = pageSize; loadOrders()
}

onMounted(loadOrders)
</script>
