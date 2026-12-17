<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import { useOsSystemStore } from '/@/stores/os.system';

// 获取系统 store
const systemStore = useOsSystemStore();

// 关于窗口状态
const isVisible = computed(() => systemStore.isAboutWindowVisible);

// 显示关于窗口
function show() {
  systemStore.showAboutWindow();
}

// 隐藏关于窗口
function hide() {
  systemStore.hideAboutWindow();
}

// 系统信息
const systemInfo = ref({
  version: '1.0.0',
  build: '10A199k',
  kernel: 'Vue 3',
  shell: 'TypeScript',
  os: 'WebOS',
  browser: navigator.userAgent,
  memory: `${Math.round(performance.memory?.usedJSHeapSize / 1024 / 1024 || 0)} MB`,
  screen: `${window.screen.width}x${window.screen.height}`,
});

// 模拟系统启动时间
const uptime = ref(0);

onMounted(() => {
  // 计算系统启动时间（模拟）
  uptime.value = Math.floor((Date.now() - performance.timing.navigationStart) / 1000);
});

// 暴露方法给父组件
defineExpose({
  show,
  hide,
});
</script>

<template>
  <div v-if="isVisible" class="about-window-overlay" @click="hide">
    <div class="about-window" @click.stop>
      <!-- 窗口标题栏 -->
      <div class="window-titlebar">
        <div class="window-title">关于 WebOS</div>
        <div class="window-controls">
          <button class="control-button close" @click="hide">×</button>
        </div>
      </div>

      <!-- 窗口内容 -->
      <div class="about-content">
        <!-- 应用图标 -->
        <div class="app-icon">
          <svg width="128" height="128" viewBox="0 0 128 128" fill="none">
            <circle cx="64" cy="64" r="56" fill="url(#iconGrad)" />
            <path d="M64 28v72M28 64h72" stroke="white" stroke-width="8" stroke-linecap="round" />
            <defs>
              <linearGradient id="iconGrad" x1="0" y1="0" x2="128" y2="128">
                <stop offset="0%" stop-color="#667eea" />
                <stop offset="100%" stop-color="#764ba2" />
              </linearGradient>
            </defs>
          </svg>
        </div>

        <!-- 应用信息 -->
        <div class="app-info">
          <h1 class="app-name">WebOS</h1>
          <p class="app-version">版本 {{ systemInfo.version }} ({{ systemInfo.build }})</p>
          <p class="app-copyright">© 2026 WebOS Team. 保留所有权利。</p>
        </div>

        <!-- 系统信息 -->
        <div class="system-info">
          <div class="info-row">
            <span class="info-label">内核版本:</span>
            <span class="info-value">{{ systemInfo.kernel }}</span>
          </div>
          <div class="info-row">
            <span class="info-label">Shell:</span>
            <span class="info-value">{{ systemInfo.shell }}</span>
          </div>
          <div class="info-row">
            <span class="info-label">浏览器:</span>
            <span class="info-value">{{ systemInfo.browser.substring(0, 50) }}...</span>
          </div>
          <div class="info-row">
            <span class="info-label">内存使用:</span>
            <span class="info-value">{{ systemInfo.memory }}</span>
          </div>
          <div class="info-row">
            <span class="info-label">屏幕分辨率:</span>
            <span class="info-value">{{ systemInfo.screen }}</span>
          </div>
          <div class="info-row">
            <span class="info-label">系统运行时间:</span>
            <span class="info-value"
              >{{ Math.floor(uptime / 3600) }}:{{
                Math.floor((uptime % 3600) / 60)
                  .toString()
                  .padStart(2, '0')
              }}:{{ (uptime % 60).toString().padStart(2, '0') }}</span
            >
          </div>
        </div>

        <!-- 按钮 -->
        <div class="about-buttons">
          <button class="primary-button" @click="hide">好</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.about-window-overlay {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 10000;
  backdrop-filter: blur(8px);
}

.about-window {
  width: 480px;
  background: rgba(255, 255, 255, 0.95);
  backdrop-filter: blur(20px) saturate(200%);
  -webkit-backdrop-filter: blur(20px) saturate(200%);
  border-radius: 12px;
  box-shadow:
    0 20px 60px rgba(0, 0, 0, 0.3),
    inset 0 1px 0 rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.15);
  overflow: hidden;
  animation: slideIn 0.3s ease-out;
}

@keyframes slideIn {
  from {
    opacity: 0;
    transform: translateY(-20px) scale(0.95);
  }
  to {
    opacity: 1;
    transform: translateY(0) scale(1);
  }
}

.window-titlebar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 12px 16px;
  background: rgba(255, 255, 255, 0.1);
  border-bottom: 1px solid rgba(0, 0, 0, 0.05);
}

.window-title {
  font-size: 14px;
  font-weight: 500;
  color: #1d1d1f;
}

.window-controls {
  display: flex;
  gap: 8px;
}

.control-button {
  width: 12px;
  height: 12px;
  border: none;
  border-radius: 50%;
  cursor: pointer;
  font-size: 10px;
  display: flex;
  align-items: center;
  justify-content: center;
  color: white;
}

.control-button.close {
  background: #ff5f56;
}

.control-button:hover {
  opacity: 0.8;
}

.about-content {
  padding: 32px;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 24px;
}

.app-icon {
  margin-bottom: 8px;
}

.app-info {
  text-align: center;
  gap: 8px;
}

.app-name {
  font-size: 24px;
  font-weight: 600;
  color: #1d1d1f;
  margin: 0 0 8px 0;
}

.app-version {
  font-size: 14px;
  color: #6e6e73;
  margin: 0 0 4px 0;
}

.app-copyright {
  font-size: 12px;
  color: #86868b;
  margin: 0;
}

.system-info {
  width: 100%;
  background: rgba(0, 0, 0, 0.02);
  border-radius: 8px;
  padding: 16px;
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.info-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 4px 0;
}

.info-label {
  font-size: 13px;
  color: #6e6e73;
  font-weight: 400;
}

.info-value {
  font-size: 13px;
  color: #1d1d1f;
  font-weight: 500;
}

.about-buttons {
  margin-top: 8px;
}

.primary-button {
  padding: 8px 24px;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  border: none;
  border-radius: 6px;
  color: white;
  font-size: 14px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.2s ease;
  box-shadow: 0 4px 12px rgba(139, 92, 246, 0.3);
}

.primary-button:hover {
  background: linear-gradient(135deg, #764ba2 0%, #667eea 100%);
  transform: translateY(-1px);
  box-shadow: 0 6px 16px rgba(139, 92, 246, 0.4);
}

.primary-button:active {
  transform: translateY(0);
}

/* 响应式设计 */
@media (max-width: 540px) {
  .about-window {
    width: 90%;
    max-width: 400px;
  }

  .about-content {
    padding: 24px;
  }

  .app-icon svg {
    width: 96px;
    height: 96px;
  }

  .app-name {
    font-size: 20px;
  }
}
</style>
