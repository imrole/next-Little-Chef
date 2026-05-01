<template>
  <div class="space-y-4">
    <!-- 工具栏 -->
    <div class="flex items-center justify-between">
      <div class="flex items-center gap-3">
        <t-input v-model="keyword" placeholder="搜索昵称/手机/OpenID" clearable class="w-56" @change="loadUsers" />
        <t-select v-model="roleFilter" placeholder="全部角色" clearable class="w-32" @change="loadUsers">
          <t-option value="customer" label="普通用户" />
          <t-option value="admin" label="管理员" />
        </t-select>
        <t-select v-model="disabledFilter" placeholder="全部状态" clearable class="w-32" @change="loadUsers">
          <t-option :value="false" label="正常" />
          <t-option :value="true" label="已封禁" />
        </t-select>
      </div>
      <span class="text-sm text-gray-500">共 {{ pagination.total }} 位用户</span>
    </div>

    <!-- 用户表格 -->
    <div class="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
      <t-table :data="users" :columns="columns" row-key="id" :loading="loading"
        :pagination="pagination" @page-change="onPageChange" />
    </div>

    <!-- 用户详情/编辑弹窗 -->
    <t-dialog v-model:visible="dialogVisible" :header="`用户详情 — ${editingUser?.nickName || editingUser?.id}`"
      width="560px" @confirm="onSave">
      <div v-if="editingUser" class="space-y-4">
        <div class="flex items-center gap-4 p-4 bg-gray-50 rounded-xl">
          <img :src="editingUser.avatarUrl || 'https://placehold.co/64x64/f5f5f5/999?text=👤'"
            class="w-16 h-16 rounded-full object-cover" />
          <div>
            <div class="font-semibold">{{ editingUser.nickName || '未设置昵称' }}</div>
            <div class="text-xs text-gray-400 mt-1">OpenID: {{ editingUser.openId }}</div>
            <div class="text-xs text-gray-400">注册时间: {{ editingUser.createdAt?.slice(0, 10) }}</div>
          </div>
          <div class="ml-auto text-right">
            <div class="text-sm text-gray-500">订单数</div>
            <div class="text-2xl font-bold">{{ editingUser.orderCount ?? '-' }}</div>
            <div class="text-xs text-gray-400">累计消费 ¥{{ editingUser.totalSpent?.toFixed(2) ?? '0' }}</div>
          </div>
        </div>

        <t-form :data="formData" label-width="80px">
          <t-form-item label="昵称">
            <t-input v-model="formData.nickName" placeholder="用户昵称" />
          </t-form-item>
          <t-form-item label="手机号">
            <t-input v-model="formData.phone" placeholder="手机号码" />
          </t-form-item>
          <t-form-item v-if="isSuperAdmin" label="角色">
            <t-select v-model="formData.role" class="w-full">
              <t-option value="customer" label="普通用户" />
              <t-option value="admin" label="管理员" />
            </t-select>
          </t-form-item>
          <t-form-item label="账号状态">
            <div class="flex items-center gap-3">
              <t-switch v-model="formData.isDisabled" :customValue="[true, false]" />
              <span :class="formData.isDisabled ? 'text-red-500' : 'text-green-600'" class="text-sm">
                {{ formData.isDisabled ? '已封禁' : '正常' }}
              </span>
            </div>
          </t-form-item>
        </t-form>
      </div>
    </t-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted, h } from 'vue'
import { Edit, Eye } from 'lucide-vue-next'
import api from '../api'
import { MessagePlugin } from 'tdesign-vue-next'

const users = ref<any[]>([])
const loading = ref(false)
const keyword = ref('')
const roleFilter = ref<string | null>(null)
const disabledFilter = ref<boolean | null>(null)
const dialogVisible = ref(false)
const editingUser = ref<any>(null)
const pagination = reactive({ current: 1, pageSize: 15, total: 0 })

const isSuperAdmin = computed(() => localStorage.getItem('admin_role') === 'superadmin')

const formData = reactive({
  nickName: '', phone: '', role: 'customer', isDisabled: false
})

const columns = [
  { colKey: 'id', title: 'ID', width: 60 },
  {
    colKey: 'avatar', title: '头像', width: 64,
    cell: (_: any, { row }: any) => h('img', {
      src: row.avatarUrl || 'https://placehold.co/40x40/f5f5f5/999?text=👤',
      class: 'w-10 h-10 rounded-full object-cover'
    })
  },
  { colKey: 'nickName', title: '昵称', cell: (_: any, { row }: any) => row.nickName || '未设置' },
  { colKey: 'phone', title: '手机号', cell: (_: any, { row }: any) => row.phone || '-' },
  {
    colKey: 'role', title: '角色', width: 90,
    cell: (_: any, { row }: any) => h('t-tag', {
      theme: row.role === 'admin' ? 'primary' : 'default', size: 'small'
    }, row.role === 'admin' ? '管理员' : '普通用户')
  },
  {
    colKey: 'isDisabled', title: '状态', width: 80,
    cell: (_: any, { row }: any) => h('t-tag', {
      theme: row.isDisabled ? 'danger' : 'success', size: 'small'
    }, row.isDisabled ? '封禁' : '正常')
  },
  {
    colKey: 'createdAt', title: '注册时间', width: 120,
    cell: (_: any, { row }: any) => row.createdAt?.slice(0, 10)
  },
  {
    colKey: 'action', title: '操作', width: 80, fixed: 'right',
    cell: (_: any, { row }: any) => h('button', {
      class: 'text-blue-500 hover:text-blue-700', onClick: () => openDetail(row)
    }, h(Edit, { size: 16 }))
  }
]

async function loadUsers() {
  loading.value = true
  const res: any = await api.get('/admin/users', {
    params: {
      keyword: keyword.value || undefined,
      role: roleFilter.value || undefined,
      isDisabled: disabledFilter.value ?? undefined,
      page: pagination.current,
      pageSize: pagination.pageSize
    }
  }).catch(() => ({ total: 0, items: [] }))
  users.value = res?.items || []
  pagination.total = res?.total || 0
  loading.value = false
}

async function openDetail(row: any) {
  // 拉取详情（含订单统计）
  const detail: any = await api.get(`/admin/users/${row.id}`).catch(() => row)
  editingUser.value = detail
  Object.assign(formData, {
    nickName: detail.nickName || '',
    phone: detail.phone || '',
    role: detail.role || 'customer',
    isDisabled: detail.isDisabled ?? false
  })
  dialogVisible.value = true
}

async function onSave() {
  await api.put(`/admin/users/${editingUser.value.id}`, {
    nickName: formData.nickName,
    phone: formData.phone,
    role: isSuperAdmin.value ? formData.role : undefined
  }).catch(console.error)

  // 封禁状态单独更新
  if (formData.isDisabled !== editingUser.value.isDisabled) {
    await api.put(`/admin/users/${editingUser.value.id}/disable`, {
      isDisabled: formData.isDisabled
    }).catch(console.error)
  }

  MessagePlugin.success('用户信息已更新')
  dialogVisible.value = false
  loadUsers()
}

function onPageChange({ current, pageSize }: any) {
  pagination.current = current
  pagination.pageSize = pageSize
  loadUsers()
}

onMounted(loadUsers)
</script>
