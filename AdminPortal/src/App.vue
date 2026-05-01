<template>
  <router-view v-if="$route.meta.noAuth" />
  <div v-else class="flex h-screen bg-gray-50">
    <!-- 侧边栏 -->
    <aside class="w-56 bg-[#1a1a1a] flex flex-col">
      <div class="p-6 border-b border-gray-700">
        <div class="text-white text-2xl font-bold">🍳 小厨师</div>
        <div class="text-gray-400 text-xs mt-1">后台管理系统</div>
      </div>
      <nav class="flex-1 p-4 space-y-1">
        <router-link v-for="item in visibleNavItems" :key="item.path" :to="item.path"
          class="flex items-center gap-3 px-4 py-3 rounded-lg text-gray-300 hover:bg-gray-700 hover:text-white transition-colors"
          active-class="bg-gray-700 text-white">
          <component :is="item.icon" :size="18" />
          <span class="text-sm">{{ item.label }}</span>
        </router-link>
      </nav>
      <div class="p-4 border-t border-gray-700">
        <button @click="logout" class="w-full flex items-center gap-2 px-4 py-2 text-gray-400 hover:text-white text-sm">
          <LogOut :size="16" /> 退出登录
        </button>
      </div>
    </aside>

    <!-- 主内容区 -->
    <div class="flex-1 flex flex-col overflow-hidden">
      <!-- 顶栏 -->
      <header class="bg-white shadow-sm px-6 py-4 flex items-center justify-between">
        <h1 class="text-lg font-semibold text-gray-800">{{ currentTitle }}</h1>
        <div class="flex items-center gap-3 text-sm text-gray-500">
          <span>{{ adminName }}</span>
          <t-tag :theme="roleTheme" size="small">{{ roleLabel }}</t-tag>
          <div class="w-8 h-8 rounded-full bg-gray-800 text-white flex items-center justify-center text-xs font-bold">
            {{ adminName?.charAt(0) || 'A' }}
          </div>
        </div>
      </header>
      <!-- 页面内容 -->
      <main class="flex-1 overflow-auto p-6">
        <router-view />
      </main>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { LayoutDashboard, Package, ShoppingCart, BrainCircuit, Users, Shield, Truck, Key, LogOut } from 'lucide-vue-next'

const router = useRouter()
const route = useRoute()

const adminName = computed(() => localStorage.getItem('admin_name') || '管理员')
const role = computed(() => localStorage.getItem('admin_role') || '')
const isSuperAdmin = computed(() => role.value === 'superadmin')
const isLogistics = computed(() => role.value === 'logistics')

const roleLabel = computed(() => ({
  superadmin: '超级管理员',
  admin: '管理员',
  logistics: '物流员'
}[role.value] || role.value))

const roleTheme = computed(() => ({
  superadmin: 'warning',
  admin: 'primary',
  logistics: 'success'
}[role.value] || 'default'))

const navItems = [
  { path: '/dashboard', label: '数据总览', icon: LayoutDashboard },
  { path: '/products', label: '商品管理', icon: Package, roles: ['admin', 'superadmin'] },
  { path: '/orders', label: '订单管理', icon: ShoppingCart },
  { path: '/logistics', label: '物流配送', icon: Truck, roles: ['logistics', 'admin', 'superadmin'] },
  { path: '/ai-pricing', label: 'AI智能定价', icon: BrainCircuit, roles: ['admin', 'superadmin'] },
  { path: '/users', label: '用户管理', icon: Users, roles: ['admin', 'superadmin'] },
  { path: '/admins', label: '管理员账户', icon: Shield, roles: ['superadmin'] },
  { path: '/roles', label: '角色权限', icon: Key, roles: ['superadmin'] }
]

const visibleNavItems = computed(() =>
  navItems.filter(item => {
    const allowed = item.roles || []
    return allowed.length === 0 || allowed.includes(role.value)
  })
)

const titleMap: Record<string, string> = {
  '/dashboard': '数据总览',
  '/products': '商品管理',
  '/orders': '订单管理',
  '/logistics': '物流配送',
  '/ai-pricing': 'AI 智能定价',
  '/users': '用户管理',
  '/admins': '管理员账户',
  '/roles': '角色权限'
}
const currentTitle = computed(() => titleMap[route.path] || '管理后台')

function logout() {
  localStorage.removeItem('admin_token')
  localStorage.removeItem('admin_role')
  localStorage.removeItem('admin_name')
  router.push('/login')
}
</script>
