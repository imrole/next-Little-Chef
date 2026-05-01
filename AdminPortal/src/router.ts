import { createRouter, createWebHistory } from 'vue-router'
import Dashboard from './views/Dashboard.vue'
import Products from './views/Products.vue'
import Orders from './views/Orders.vue'
import AiPricing from './views/AiPricing.vue'
import Login from './views/Login.vue'
import Users from './views/Users.vue'
import Admins from './views/Admins.vue'
import Logistics from './views/Logistics.vue'
import Roles from './views/Roles.vue'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/login', component: Login, meta: { noAuth: true } },
    { path: '/', redirect: '/dashboard' },
    { path: '/dashboard', component: Dashboard },
    { path: '/products', component: Products, meta: { roles: ['admin', 'superadmin'] } },
    { path: '/orders', component: Orders },
    { path: '/ai-pricing', component: AiPricing, meta: { roles: ['admin', 'superadmin'] } },
    { path: '/users', component: Users, meta: { roles: ['admin', 'superadmin'] } },
    { path: '/admins', component: Admins, meta: { roles: ['superadmin'] } },
    { path: '/logistics', component: Logistics, meta: { roles: ['logistics', 'admin', 'superadmin'] } },
    { path: '/roles', component: Roles, meta: { roles: ['superadmin'] } }
  ]
})

function getRole(): string {
  return localStorage.getItem('admin_role') || ''
}

router.beforeEach((to) => {
  const token = localStorage.getItem('admin_token')
  if (!to.meta.noAuth && !token) return '/login'

  // 角色白名单：meta.roles 为空表示所有角色可访问
  const allowed = (to.meta.roles as string[] | undefined) || []
  const role = getRole()
  if (allowed.length > 0 && !allowed.includes(role)) {
    return '/dashboard'
  }
})

export default router
