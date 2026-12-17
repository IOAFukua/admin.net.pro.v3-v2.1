<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { useOsAuthStore } from '/@/stores/os.auth';
import { getAPI } from '/@/utils/axios-utils';
import { SysAuthApi } from '/@/api-services/_system/api';
import type { LoginCredentials } from '/@/types';

const USE_REAL_API = true;

const authStore = useOsAuthStore();

const credentials = reactive<LoginCredentials>({
  username: 'superAdmin.NET',
  password: 'Admin.NET++010101',
  remember: false,
});

// 验证码相关
const captchaImage = ref('');
const captchaId = ref('');
const captchaCode = ref('');
const captchaExpiry = ref(60);
let captchaTimer: ReturnType<typeof setInterval> | null = null;

const loading = ref(false);
const error = ref('');
const showPassword = ref(false);

// 获取验证码
async function fetchCaptcha() {
  try {
    // 先清空验证码图片，确保能够触发刷新
    captchaImage.value = '';

    // 添加随机参数，避免浏览器缓存
    const timestamp = new Date().getTime();
    const response = await getAPI(SysAuthApi).apiSysAuthCaptchaGet({
      params: { t: timestamp },
    });

    const result = response.data.result;
    if (!result) {
      console.error('获取验证码失败：结果为空');
      return;
    }

    captchaImage.value = 'data:image/png;base64,' + (result.img ?? '');
    captchaId.value = result.id ?? '';
    captchaExpiry.value = result.expirySeconds ?? 60;

    // 清空验证码输入框
    captchaCode.value = '';

    // 启动倒计时
    if (captchaTimer) clearInterval(captchaTimer);
    captchaTimer = setInterval(() => {
      if (captchaExpiry.value > 0) {
        captchaExpiry.value--;
      } else {
        fetchCaptcha();
      }
    }, 1000);
  } catch (e) {
    console.error('获取验证码失败', e);
  }
}

onMounted(() => {
  if (USE_REAL_API) {
    fetchCaptcha();
  }
});

async function handleLogin() {
  if (!credentials.username || !credentials.password) {
    error.value = '请输入用户名和密码';
    return;
  }

  // 如果使用真实 API，需要验证码
  if (!captchaCode.value) {
    error.value = '请输入验证码';
    return;
  }

  loading.value = true;
  error.value = '';

  try {
    await authStore.login({
      username: credentials.username,
      password: credentials.password,
      remember: credentials.remember,
      captcha: captchaCode.value,
      captchaId: captchaId.value,
    });
  } catch (e: any) {
    error.value = e.message || '登录失败，请重试';
  } finally {
    loading.value = false;
  }
}

function handleKeydown(e: KeyboardEvent) {
  if (e.key === 'Enter') {
    handleLogin();
  }
}
</script>

<template>
  <div class="login-screen">
    <!-- macOS 风格的背景 -->
    <div class="login-background"></div>

    <!-- 登录内容 -->
    <div class="login-container">
      <!-- 顶部标题 -->
      <div class="login-header">
        <div class="login-logo">
          <svg width="64" height="64" viewBox="0 0 64 64" fill="none">
            <circle cx="32" cy="32" r="28" fill="url(#logoGrad)" />
            <path d="M32 16v32M16 32h32" stroke="white" stroke-width="4" stroke-linecap="round" />
            <defs>
              <linearGradient id="logoGrad" x1="0" y1="0" x2="64" y2="64">
                <stop offset="0%" stop-color="#667eea" />
                <stop offset="100%" stop-color="#764ba2" />
              </linearGradient>
            </defs>
          </svg>
        </div>
        <h1 class="login-title">WebOS</h1>
        <p class="login-subtitle">登录以继续</p>
      </div>

      <!-- 登录表单 -->
      <div class="login-form">
        <!-- 错误提示 -->
        <div v-if="error" class="error-message">
          <span>{{ error }}</span>
        </div>

        <!-- 用户名输入 -->
        <div class="form-item">
          <input
            v-model="credentials.username"
            type="text"
            class="form-input"
            autocomplete="username"
            placeholder="用户名"
          />
        </div>

        <!-- 密码输入 -->
        <div class="form-item">
          <input
            v-model="credentials.password"
            :type="showPassword ? 'text' : 'password'"
            class="form-input"
            autocomplete="current-password"
            placeholder="密码"
          />
          <button type="button" class="password-toggle" @click="showPassword = !showPassword">
            {{ showPassword ? '隐藏' : '显示' }}
          </button>
        </div>

        <!-- 验证码输入 -->
        <div class="form-item captcha-item">
          <input
            v-model="captchaCode"
            type="text"
            class="form-input captcha-input"
            maxlength="4"
            autocomplete="off"
            placeholder="验证码"
          />
          <div class="captcha-image" @click="fetchCaptcha" style="cursor: pointer">
            <img v-if="captchaImage" :src="captchaImage" alt="验证码" style="cursor: pointer" />
            <span v-else class="captcha-loading">加载中...</span>
          </div>
        </div>
        <div class="captcha-hint" v-if="captchaExpiry < 30">验证码 {{ captchaExpiry }}秒后过期</div>

        <!-- 记住我选项 -->
        <div class="form-options">
          <label class="checkbox-label">
            <input type="checkbox" v-model="credentials.remember" />
            <span>记住此设备</span>
          </label>
        </div>

        <!-- 登录按钮 -->
        <button type="button" class="login-button" :disabled="loading" @click="handleLogin">
          <span v-if="loading" class="loading-spinner"></span>
          <span v-else>登录</span>
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped>
/* macOS 风格登录界面 */
.login-screen {
  position: fixed;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  background: linear-gradient(180deg, #2c1a4a 0%, #1a1035 30%, #0d0d1a 100%);
  z-index: 100000;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
}

/* 背景效果 */
.login-background {
  position: absolute;
  inset: 0;
  background:
    radial-gradient(ellipse at 20% 20%, rgba(139, 92, 246, 0.25) 0%, transparent 50%),
    radial-gradient(ellipse at 80% 80%, rgba(59, 130, 246, 0.2) 0%, transparent 50%),
    radial-gradient(ellipse at 50% 50%, rgba(20, 20, 30, 0.8) 0%, transparent 100%);
}

/* 登录容器 */
.login-container {
  width: 100%;
  max-width: 360px;
  padding: 32px;
  background: rgba(255, 255, 255, 0.1);
  backdrop-filter: blur(20px) saturate(200%);
  -webkit-backdrop-filter: blur(20px) saturate(200%);
  border-radius: 12px;
  box-shadow:
    0 8px 24px rgba(0, 0, 0, 0.4),
    inset 0 1px 0 rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.15);
  transition: all 0.3s ease;
}

/* 顶部标题 */
.login-header {
  text-align: center;
  margin-bottom: 28px;
}

.login-logo {
  margin-bottom: 16px;
  display: flex;
  justify-content: center;
}

.login-title {
  font-size: 20px;
  font-weight: 600;
  color: #ffffff;
  margin: 0 0 6px 0;
  letter-spacing: -0.3px;
  text-shadow: 0 1px 3px rgba(0, 0, 0, 0.6);
}

.login-subtitle {
  font-size: 13px;
  color: rgba(255, 255, 255, 0.7);
  margin: 0;
  font-weight: 400;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
}

/* 登录表单 */
.login-form {
  display: flex;
  flex-direction: column;
  gap: 14px;
}

/* 错误消息 */
.error-message {
  padding: 10px 14px;
  background-color: rgba(255, 69, 58, 0.2);
  border: 1px solid rgba(255, 69, 58, 0.3);
  border-radius: 6px;
  color: #ff453a;
  font-size: 12px;
  font-weight: 400;
  line-height: 1.4;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
}

/* 表单项目 */
.form-item {
  position: relative;
  display: flex;
  align-items: center;
}

/* 验证码项目 */
.captcha-item {
  gap: 10px;
}

/* 表单输入 */
.form-input {
  flex: 1;
  padding: 12px 14px;
  background-color: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 6px;
  color: #ffffff;
  font-size: 15px;
  font-weight: 400;
  outline: none;
  transition: all 0.2s ease;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
}

/* 验证码输入 */
.captcha-input {
  flex: 1;
  width: 160px;
}

/* 输入聚焦效果 */
.form-input:focus {
  background-color: rgba(255, 255, 255, 0.15);
  border-color: #8b5cf6;
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.2);
}

/* 输入占位符 */
.form-input::placeholder {
  color: rgba(255, 255, 255, 0.5);
  font-weight: 400;
}

/* 密码切换按钮 */
.password-toggle {
  position: absolute;
  right: 10px;
  background: none;
  border: none;
  color: #8b5cf6;
  font-size: 12px;
  font-weight: 500;
  cursor: pointer;
  padding: 4px 6px;
  border-radius: 4px;
  transition: background-color 0.2s ease;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
}

.password-toggle:hover {
  background-color: rgba(139, 92, 246, 0.2);
}

/* 验证码图片 */
.captcha-image {
  width: 140px;
  height: 44px;
  border-radius: 6px;
  overflow: hidden;
  cursor: pointer;
  border: 1px solid rgba(255, 255, 255, 0.2);
  background-color: rgba(255, 255, 255, 0.1);
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.2s ease;
}

.captcha-image:hover {
  border-color: #8b5cf6;
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.2);
}

.captcha-image img {
  width: 100%;
  height: 100%;
  object-fit: contain;
}

.captcha-loading {
  font-size: 11px;
  color: rgba(255, 255, 255, 0.5);
  font-weight: 400;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
}

.captcha-hint {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.5);
  margin-top: 2px;
  text-align: right;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
}

/* 表单选项 */
.form-options {
  display: flex;
  align-items: center;
  margin-top: 2px;
}

/* 复选框标签 */
.checkbox-label {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 13px;
  color: rgba(255, 255, 255, 0.8);
  cursor: pointer;
  font-weight: 400;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
}

.checkbox-label input {
  accent-color: #8b5cf6;
  width: 14px;
  height: 14px;
  cursor: pointer;
}

/* 登录按钮 */
.login-button {
  display: flex;
  align-items: center;
  justify-content: center;
  height: 44px;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  border: none;
  border-radius: 6px;
  color: white;
  font-size: 15px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.2s ease;
  margin-top: 6px;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
  box-shadow: 0 4px 12px rgba(139, 92, 246, 0.3);
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
}

.login-button:hover:not(:disabled) {
  background: linear-gradient(135deg, #764ba2 0%, #667eea 100%);
  transform: translateY(-1px);
  box-shadow: 0 6px 16px rgba(139, 92, 246, 0.4);
}

.login-button:disabled {
  background: rgba(139, 92, 246, 0.5);
  cursor: not-allowed;
  transform: none;
  box-shadow: none;
}

/* 加载动画 */
.loading-spinner {
  width: 18px;
  height: 18px;
  border: 2px solid rgba(255, 255, 255, 0.3);
  border-top-color: white;
  border-radius: 50%;
  animation: spin 0.8s linear infinite;
}

/* 加载动画 */
@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

/* 响应式设计 */
@media (max-width: 480px) {
  .login-container {
    width: 90%;
    padding: 28px 20px;
  }

  .login-title {
    font-size: 18px;
  }

  .form-input {
    font-size: 14px;
  }
}

/* macOS 风格的滚动条 */
::-webkit-scrollbar {
  width: 8px;
  height: 8px;
}

::-webkit-scrollbar-track {
  background: rgba(255, 255, 255, 0.1);
  border-radius: 4px;
}

::-webkit-scrollbar-thumb {
  background: rgba(255, 255, 255, 0.2);
  border-radius: 4px;
}

::-webkit-scrollbar-thumb:hover {
  background: rgba(255, 255, 255, 0.3);
}
</style>
