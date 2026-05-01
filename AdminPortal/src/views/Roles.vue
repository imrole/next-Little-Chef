<template>
  <div class="space-y-6">
    <div class="flex items-center justify-between">
      <h2 class="text-lg font-semibold">角色权限说明</h2>
    </div>

    <!-- 角色卡片 -->
    <div class="grid grid-cols-3 gap-4">
      <div v-for="r in roles" :key="r.key"
        class="bg-white rounded-xl p-6 shadow-sm border border-gray-100">
        <div class="flex items-center gap-3 mb-4">
          <div class="w-10 h-10 rounded-full flex items-center justify-center text-lg"
            :style="{ background: r.bg }">
            {{ r.icon }}
          </div>
          <div>
            <div class="font-bold">{{ r.label }}</div>
            <div class="text-xs text-gray-400">{{ r.sub }}</div>
          </div>
        </div>
        <t-divider class="!my-3" />
        <div class="space-y-1.5">
          <div v-for="perm in r.permissions" :key="perm.label"
            class="flex items-center gap-2 text-sm">
            <div class="w-4 h-4 rounded flex items-center justify-center"
              :class="perm.allow ? 'bg-green-100 text-green-600' : 'bg-gray-100 text-gray-300'">
              <Check v-if="perm.allow" :size="10" />
              <X v-else :size="10" />
            </div>
            <span :class="perm.allow ? 'text-gray-700' : 'text-gray-400'">{{ perm.label }}</span>
          </div>
        </div>
        <div class="mt-4 text-xs text-gray-400">{{ r.note }}</div>
      </div>
    </div>

    <!-- 账号列表 -->
    <div class="bg-white rounded-xl shadow-sm border border-gray-100 p-6">
      <div class="flex items-center justify-between mb-4">
        <h3 class="font-semibold">账号列表</h3>
        <t-button theme="primary" size="small" @click="showCreate = true">新建账号</t-button>
      </div>
      <t-table :data="accounts" :columns="columns" row-key="id" :loading="loading">
        <template #role="{ row }">
          <t-tag :theme="roleTheme(row.role)" size="small">{{ roleLabel(row.role) }}</t-tag>
        </template>
        <template #isDisabled="{ row }">
          <t-badge :count="row.isDisabled ? '已禁用' : '正常'" :theme="row.isDisabled ? 'danger' : 'success'" />
        </template>
        <template #action="{ row }">
          <t-button theme="primary" variant="outline" size="small" class="mr-2" @click="editAccount(row)">编辑</t-button>
          <t-popconfirm content="确认删除？" @confirm="delAccount(row)">
            <t-button theme="danger" variant="outline" size="small">删除</t-button>
          </t-popconfirm>
        </template>
      </t-table>
    </div>

    <!-- 新建/编辑弹窗 -->
    <t-dialog v-model:visible="showCreate" :header="editId ? '编辑账号' : '新建账号'" width="450px" :footer="false">
      <t-form ref="formRef" :data="form" :rules="rules" label-width="90px" class="mt-4">
        <t-form-item label="用户名" :disabled="!!editId">
          <t-input v-model="form.username" placeholder="登录用户名" />
        </t-form-item>
        <t-form-item label="显示名称">
          <t-input v-model="form.displayName" placeholder="后台显示名" />
        </t-form-item>
        <t-form-item label="角色">
          <t-select v-model="form.role" placeholder="选择角色" class="w-full">
            <t-option value="admin" label="管理员" />
            <t-option value="logistics" label="物流员" />
            <t-option value="superadmin" label="超级管理员" />
          </t-select>
        </t-form-item>
        <t-form-item v-if="!editId" label="密码">
          <t-input v-model="form.password" type="password" placeholder="不少于6位" />
        </t-form-item>
        <t-form-item v-else label="新密码">
          <t-input v-model="form.password" type="password" placeholder="留空则不修改" />
        </t-form-item>
        <div class="flex justify-end gap-3 mt-6">
          <t-button @click="showCreate = false">取消</t-button>
          <t-button theme="primary" :loading="saving" @click="saveAccount">保存</t-button>
        </div>
      </t-form>
    </t-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import api from '../api'
import { MessagePlugin } from 'tdesign-vue-next'
import { Check, X } from 'lucide-vue-next'

const accounts = ref<any[]>([])
const loading = ref(false)
const showCreate = ref(false)
const editId = ref<number | null>(null)
const saving = ref(false)

const form = reactive({ username: '', displayName: '', role: 'logistics', password: '' })
const rules = {
  username: [{ required: true, message: '用户名必填', trigger: 'blur' }],
  password: [{ required: true, message: '密码必填', trigger: 'blur' }]
}

const columns = [
  { colKey: 'username', title: '用户名' },
  { colKey: 'displayName', title: '显示名称' },
  { colKey: 'role', title: '角色', slot: 'role' },
  { colKey: 'isDisabled', title: '状态', slot: 'isDisabled' },
  { colKey: 'lastLoginAt', title: '最近登录', cell: (_: any, { row }: any) => row.lastLoginAt?.slice(0, 19).replace('T', ' ') || '—' },
  { colKey: 'action', title: '操作', width: 200, fixed: 'right', slot: 'action' }
]

const roleLabel = (r: string) => ({ superadmin: '超级管理员', admin: '管理员', logistics: '物流员' }[r] || r)
const roleTheme = (r: string) => ({ superadmin: 'warning', admin: 'primary', logistics: 'success' }[r] || 'default')

const roles = [
  {
    key: 'superadmin', label: '超级管理员', sub: 'superadmin', icon: '👑', bg: '#fef3c7',
    note: '拥有系统最高权限',
    permissions: [
      { label: '数据总览', allow: true },
      { label: '商品管理', allow: true },
      { label: '订单管理', allow: true },
      { label: '物流配送', allow: true },
      { label: 'AI智能定价', allow: true },
      { label: '用户管理', allow: true },
      { label: '管理员账户', allow: true },
      { label: '角色权限管理', allow: true }
    ]
  },
  {
    key: 'admin', label: '管理员', sub: 'admin', icon: '🛡️', bg: '#dbeafe',
    note: '日常运营管理',
    permissions: [
      { label: '数据总览', allow: true },
      { label: '商品管理', allow: true },
      { label: '订单管理', allow: true },
      { label: '物流配送', allow: true },
      { label: 'AI智能定价', allow: true },
      { label: '用户管理', allow: true },
      { label: '管理员账户', allow: false },
      { label: '角色权限管理', allow: false }
    ]
  },
  {
    key: 'logistics', label: '物流员', sub: 'logistics', icon: '🚚', bg: '#d1fae5',
    note: '专注配送和物流',
    permissions: [
      { label: '数据总览', allow: true },
      { label: '商品管理', allow: false },
      { label: '订单管理', allow: true },
      { label: '物流配送', allow: true },
      { label: 'AI智能定价', allow: false },
      { label: '用户管理', allow: false },
      { label: '管理员账户', allow: false },
      { label: '角色权限管理', allow: false }
    ]
  }
]

async function loadAccounts() {
  loading.value = true
  accounts.value = await api.get('/admin/accounts').catch(() => [])
  loading.value = false
}

function editAccount(row: any) {
  editId.value = row.id
  form.username = row.username
  form.displayName = row.displayName
  form.role = row.role
  form.password = ''
  showCreate.value = true
}

async function saveAccount() {
  if (!form.username || (!editId.value && !form.password)) {
    MessagePlugin.warning('请填写完整信息')
    return
  }
  saving.value = true
  try {
    if (editId.value) {
      if (form.password) {
        await api.put(`/admin/accounts/${editId.value}/reset-password`, { newPassword: form.password })
      }
      await api.put(`/admin/accounts/${editId.value}`, { displayName: form.displayName, role: form.role })
      MessagePlugin.success('账号已更新')
    } else {
      await api.post('/admin/accounts', form)
      MessagePlugin.success('账号已创建')
    }
    showCreate.value = false
    editId.value = null
    loadAccounts()
  } catch (e: any) {
    MessagePlugin.error(e?.response?.data?.error || '操作失败')
  } finally {
    saving.value = false
  }
}

async function delAccount(row: any) {
  await api.delete(`/admin/accounts/${row.id}`).catch((e: any) => {
    MessagePlugin.error(e?.response?.data?.error || '删除失败')
    return
  })
  MessagePlugin.success('账号已删除')
  loadAccounts()
}

onMounted(loadAccounts)
</script>
