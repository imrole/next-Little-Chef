<template>
  <div class="space-y-4">
    <!-- 工具栏 -->
    <div class="flex items-center justify-between">
      <div class="flex items-center gap-3">
        <t-input v-model="keyword" placeholder="搜索商品名称" clearable class="w-48" @change="loadProducts" />
        <t-select v-model="selectedCategory" placeholder="全部分类" clearable class="w-36" @change="loadProducts">
          <t-option v-for="c in categories" :key="c.id" :value="c.id" :label="c.name" />
        </t-select>
      </div>
      <t-button theme="default" class="!bg-gray-900 !text-white !border-0" @click="openAdd">
        <template #icon><Plus :size="16" /></template>新增商品
      </t-button>
    </div>

    <!-- 商品表格 -->
    <div class="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
      <t-table :data="products" :columns="columns" row-key="id" :loading="loading"
        :pagination="pagination" @page-change="onPageChange" />
    </div>

    <!-- 新增/编辑弹窗 -->
    <t-dialog v-model:visible="dialogVisible" :header="editingProduct?.id ? '编辑商品' : '新增商品'" width="600px" @confirm="onSave">
      <t-form :data="formData" label-width="80px" class="space-y-3">
        <t-form-item label="商品名称"><t-input v-model="formData.name" /></t-form-item>
        <t-form-item label="分类">
          <t-select v-model="formData.categoryId" class="w-full">
            <t-option v-for="c in categories" :key="c.id" :value="c.id" :label="c.name" />
          </t-select>
        </t-form-item>
        <t-form-item label="成本价"><t-input-number v-model="formData.costPrice" prefix="¥" :decimal-places="2" /></t-form-item>
        <t-form-item label="售价"><t-input-number v-model="formData.price" prefix="¥" :decimal-places="2" /></t-form-item>
        <t-form-item label="库存"><t-input-number v-model="formData.stock" /></t-form-item>
        <t-form-item label="图片链接"><t-input v-model="formData.imageUrl" placeholder="https://..." /></t-form-item>
        <t-form-item label="商品描述"><t-textarea v-model="formData.description" :rows="3" /></t-form-item>
        <t-form-item label="上架状态"><t-switch v-model="formData.isOnSale" /></t-form-item>
      </t-form>
    </t-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, h } from 'vue'
import { Plus, Edit, Trash2 } from 'lucide-vue-next'
import api from '../api'
import { MessagePlugin } from 'tdesign-vue-next'

const products = ref<any[]>([])
const categories = ref<any[]>([])
const loading = ref(false)
const keyword = ref('')
const selectedCategory = ref<number | null>(null)
const dialogVisible = ref(false)
const editingProduct = ref<any>(null)
const pagination = reactive({ current: 1, pageSize: 15, total: 0 })

const formData = reactive({
  name: '', categoryId: null as any, costPrice: 0, price: 0,
  stock: 0, imageUrl: '', description: '', isOnSale: true
})

const columns = [
  { colKey: 'id', title: 'ID', width: 60 },
  {
    colKey: 'imageUrl', title: '图片', width: 80,
    cell: (hdl: any, { row }: any) => h('img', {
      src: row.imageUrl || 'https://placehold.co/60x60/f5f5f5/999?text=食',
      class: 'w-12 h-12 rounded-lg object-cover'
    })
  },
  { colKey: 'name', title: '商品名称', ellipsis: true },
  { colKey: 'category.name', title: '分类', cell: (hdl: any, { row }: any) => row.category?.name || '-' },
  { colKey: 'costPrice', title: '成本价', cell: (hdl: any, { row }: any) => `¥${row.costPrice}` },
  { colKey: 'price', title: '售价', cell: (hdl: any, { row }: any) => `¥${row.price}` },
  {
    colKey: 'profitMargin', title: '利润率',
    cell: (hdl: any, { row }: any) => {
      const margin = row.price > 0 ? ((row.price - row.costPrice) / row.price * 100).toFixed(1) : 0
      const cls = Number(margin) > 30 ? 'text-green-600' : Number(margin) > 15 ? 'text-yellow-600' : 'text-red-500'
      return h('span', { class: `font-semibold ${cls}` }, `${margin}%`)
    }
  },
  { colKey: 'stock', title: '库存' },
  { colKey: 'salesCount', title: '销量' },
  {
    colKey: 'isOnSale', title: '状态',
    cell: (hdl: any, { row }: any) => h('t-tag', { theme: row.isOnSale ? 'success' : 'default' }, row.isOnSale ? '上架' : '下架')
  },
  {
    colKey: 'action', title: '操作', width: 120, fixed: 'right',
    cell: (hdl: any, { row }: any) => h('div', { class: 'flex gap-2' }, [
      h('button', { class: 'text-blue-500 hover:text-blue-700', onClick: () => openEdit(row) },
        h(Edit, { size: 16 })),
      h('button', { class: 'text-red-400 hover:text-red-600', onClick: () => deleteProduct(row.id) },
        h(Trash2, { size: 16 }))
    ])
  }
]

async function loadProducts() {
  loading.value = true
  const res: any = await api.get('/products', {
    params: { keyword: keyword.value, categoryId: selectedCategory.value, page: pagination.current, pageSize: pagination.pageSize }
  }).catch(() => ({ total: 0, items: [] }))
  products.value = res?.items || []
  pagination.total = res?.total || 0
  loading.value = false
}

async function loadCategories() {
  const res: any = await api.get('/categories').catch(() => [])
  categories.value = Array.isArray(res) ? res : []
}

function openAdd() {
  editingProduct.value = null
  Object.assign(formData, { name: '', categoryId: null, costPrice: 0, price: 0, stock: 0, imageUrl: '', description: '', isOnSale: true })
  dialogVisible.value = true
}

function openEdit(row: any) {
  editingProduct.value = row
  Object.assign(formData, { ...row, categoryId: row.categoryId })
  dialogVisible.value = true
}

async function onSave() {
  if (editingProduct.value?.id) {
    await api.put(`/products/${editingProduct.value.id}`, formData).catch(console.error)
    MessagePlugin.success('更新成功')
  } else {
    await api.post('/products', formData).catch(console.error)
    MessagePlugin.success('新增成功')
  }
  dialogVisible.value = false
  loadProducts()
}

async function deleteProduct(id: number) {
  await api.delete(`/products/${id}`).catch(console.error)
  MessagePlugin.success('已下架')
  loadProducts()
}

function onPageChange({ current, pageSize }: any) {
  pagination.current = current
  pagination.pageSize = pageSize
  loadProducts()
}

onMounted(() => { loadCategories(); loadProducts() })
</script>
