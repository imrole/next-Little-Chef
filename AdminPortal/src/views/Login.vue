<template>
  <div class="min-h-screen flex items-center justify-center bg-gray-50">
    <div class="w-96 bg-white rounded-2xl shadow-lg p-8">
      <div class="text-center mb-8">
        <div class="text-5xl mb-3">🍳</div>
        <h1 class="text-2xl font-bold text-gray-900">小厨师管理后台</h1>
        <p class="text-gray-500 text-sm mt-1">请使用管理员账号登录</p>
      </div>

      <t-form :data="form" @submit="onSubmit">
        <t-form-item label="用户名" name="username">
          <t-input v-model="form.username" placeholder="admin" autocomplete="username" />
        </t-form-item>
        <t-form-item label="密码" name="password">
          <t-input v-model="form.password" type="password" placeholder="••••••••" autocomplete="current-password"
            @keydown.enter="onSubmit" />
        </t-form-item>
        <t-form-item>
          <t-button theme="default" type="submit" block :loading="loading"
            class="!bg-gray-900 !text-white !border-0 mt-2" @click="onSubmit">
            登录
          </t-button>
        </t-form-item>
      </t-form>

      <p v-if="errorMsg" class="text-center text-sm text-red-500 mt-3">{{ errorMsg }}</p>
      <p class="text-center text-xs text-gray-400 mt-4">默认账号：admin / admin123</p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive } from 'vue'
import { useRouter } from 'vue-router'
import api from '../api'

const router = useRouter()
const loading = ref(false)
const errorMsg = ref('')
const form = reactive({ username: 'admin', password: 'admin123' })

async function onSubmit() {
  errorMsg.value = ''
  if (!form.username || !form.password) {
    errorMsg.value = '请输入用户名和密码'
    return
  }

  loading.value = true
  try {
    // OAuth2 Resource Owner Password Credentials
    const res: any = await api.post('/admin-auth/token', {
      username: form.username,
      password: form.password
    })

    // 存储 access_token 和管理员信息
    localStorage.setItem('admin_token', res.access_token)
    localStorage.setItem('admin_role', res.role)
    localStorage.setItem('admin_name', res.display_name)

    router.push('/dashboard')
  } catch (err: any) {
    const msg = err?.response?.data?.error_description || err?.response?.data?.error || '登录失败，请检查账号密码'
    errorMsg.value = msg
  } finally {
    loading.value = false
  }
}
</script>
