<template>
  <div class="space-y-4">
    <div class="flex items-center justify-between">
      <div>
        <h2 class="text-xl font-bold text-gray-900">管理员账户</h2>
        <p class="text-sm text-gray-500 mt-1">管理后台登录账号（仅超级管理员可操作）</p>
      </div>
      <t-button theme="default" class="!bg-gray-900 !text-white !border-0" @click="openAdd">
        <template #icon><Plus :size="16" /></template>新增管理员
      </t-button>
    </div>

    <div class="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
      <t-table :data="admins" :columns="columns" row-key="id" :loading="loading" />
    </div>

    <!-- 新增/编辑弹窗 -->
    <t-dialog v-model:visible="dialogVisible" :header="editingId ? '编辑管理员' : '新增管理员'"
      width="480px" @confirm="onSave">
      <t-form :data="formData" label-width="90px" class="space-y-2">
        <t-form-item label="用户名">
          <t-input v-model="formData.username" :disabled="!!editingId" placeholder="登录用户名" />
        </t-form-item>
        <t-form-item label="显示名称">
          <t-input v-model="formData.displayName" placeholder="管理员显示名" />
        </t-form-item>
        <t-form-item label="角色">
          <t-select v-model="formData.role" class="w-full">
            <t-option value="admin" label="普通管理员" />
            <t-option value="superadmin" label="超级管理员" />
          </t-select>
        </t-form-item>
        <t-form-item v-if="!editingId" label="初始密码">
          <t-input v-model="formData.password" type="password" placeholder="不少于6位" />
        </t-form-item>
      </t-form>
    </t-dialog>

    <!-- 重置密码弹窗 -->
    <t-dialog v-model:visible="resetPwdVisible" header="重置密码" width="400px" @confirm="onResetPassword">
      <t-form :data="resetForm" label-width="90px">
        <t-form-item label="新密码">
          <t-input v-model="resetForm.newPassword" type="password" placeholder="不少于6位" />
        </t-form-item>
      </t-form>
    </t-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, h } from 'vue'
import { Plus, Edit, Key, Ban, CheckCircle, Trash2 } from 'lucide-vue-next'
import api from '../api'
import { MessagePlugin, DialogPlugin } from 'tdesign-vue-next'

const admins = ref<any[]>([])
const loading = ref(false)
const dialogVisible = ref(false)
const resetPwdVisible = ref(false)
const editingId = ref<number | null>(null)
const resetTargetId = ref<number | null>(null)

const formData = reactive({
  username: '', displayName: '', role: 'admin', password: ''
})
const resetForm = reactive({ newPassword: '' })

const columns = [
  { colKey: 'id', title: 'ID', width: 60 },
  { colKey: 'username', title: '用户名', width: 140 },
  { colKey: 'displayName', title: '显示名称' },
  {
    colKey: 'role', title: '角色', width: 120,
    cell: (_: any, { row }: any) => h('t-tag', {
      theme: row.role === 'superadmin' ? 'warning' : 'primary', size: 'small'
    }, row.role === 'superadmin' ? '超级管理员' : '普通管理员')
  },
  {
    colKey: 'isDisabled', title: '状态', width: 80,
    cell: (_: any, { row }: any) => h('t-tag', {
      theme: row.isDisabled ? 'danger' : 'success', size: 'small'
    }, row.isDisabled ? '禁用' : '正常')
  },
  {
    colKey: 'lastLoginAt', title: '最后登录', width: 160,
    cell: (_: any, { row }: any) => row.lastLoginAt?.slice(0, 19).replace('T', ' ') || '未登录'
  },
  {
    colKey: 'action', title: '操作', width: 160, fixed: 'right',
    cell: (_: any, { row }: any) => h('div', { class: 'flex gap-2 items-center' }, [
      // 编辑
      h('button', {
        class: 'text-blue-500 hover:text-blue-700', title: '编辑',
        onClick: () => openEdit(row)
      }, h(Edit, { size: 15 })),
      // 重置密码
      h('button', {
        class: 'text-yellow-500 hover:text-yellow-700', title: '重置密码',
        onClick: () => openResetPwd(row)
      }, h(Key, { size: 15 })),
      // 启用/禁用
      h('button', {
        class: row.isDisabled ? 'text-green-500 hover:text-green-700' : 'text-orange-400 hover:text-orange-600',
        title: row.isDisabled ? '启用' : '禁用',
        onClick: () => toggleDisable(row)
      }, h(row.isDisabled ? CheckCircle : Ban, { size: 15 })),
      // 删除
      h('button', {
        class: 'text-red-400 hover:text-red-600', title: '删除',
        onClick: () => deleteAdmin(row)
      }, h(Trash2, { size: 15 }))
    ])
  }
]

async function loadAdmins() {
  loading.value = true
  const res: any = await api.get('/admin/accounts').catch(() => [])
  admins.value = Array.isArray(res) ? res : []
  loading.value = false
}

function openAdd() {
  editingId.value = null
  Object.assign(formData, { username: '', displayName: '', role: 'admin', password: '' })
  dialogVisible.value = true
}

function openEdit(row: any) {
  editingId.value = row.id
  Object.assign(formData, { username: row.username, displayName: row.displayName, role: row.role, password: '' })
  dialogVisible.value = true
}

async function onSave() {
  if (editingId.value) {
    await api.put(`/admin/accounts/${editingId.value}`, {
      displayName: formData.displayName,
      role: formData.role
    }).catch(console.error)
    MessagePlugin.success('已更新')
  } else {
    const res: any = await api.post('/admin/accounts', {
      username: formData.username,
      password: formData.password,
      displayName: formData.displayName,
      role: formData.role
    }).catch((e: any) => { MessagePlugin.error(e?.response?.data?.error || '新增失败'); return null })
    if (res) MessagePlugin.success('管理员已创建')
  }
  dialogVisible.value = false
  loadAdmins()
}

function openResetPwd(row: any) {
  resetTargetId.value = row.id
  resetForm.newPassword = ''
  resetPwdVisible.value = true
}

async function onResetPassword() {
  if (!resetForm.newPassword || resetForm.newPassword.length < 6) {
    MessagePlugin.error('密码不能少于6位')
    return
  }
  await api.put(`/admin/accounts/${resetTargetId.value}/reset-password`, {
    newPassword: resetForm.newPassword
  }).catch(console.error)
  MessagePlugin.success('密码已重置')
  resetPwdVisible.value = false
}

async function toggleDisable(row: any) {
  await api.put(`/admin/accounts/${row.id}/disable`, { isDisabled: !row.isDisabled }).catch(console.error)
  MessagePlugin.success(row.isDisabled ? '账号已启用' : '账号已禁用')
  loadAdmins()
}

async function deleteAdmin(row: any) {
  const confirm = DialogPlugin.confirm({
    header: '确认删除',
    body: `确定要删除管理员「${row.displayName}」吗？此操作不可恢复。`,
    confirmBtn: { content: '删除', theme: 'danger' },
    onConfirm: async () => {
      await api.delete(`/admin/accounts/${row.id}`).catch((e: any) => {
        MessagePlugin.error(e?.response?.data?.error || '删除失败')
      })
      MessagePlugin.success('已删除')
      confirm.destroy()
      loadAdmins()
    },
    onClose: () => confirm.destroy()
  })
}

onMounted(loadAdmins)
</script>
