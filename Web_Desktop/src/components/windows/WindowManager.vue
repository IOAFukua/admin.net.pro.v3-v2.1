<script setup lang="ts">
import { computed, onMounted, onUnmounted } from 'vue';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { useOsSystemStore } from '/@/stores/os.system';

// 获取窗口 store
const windowsStore = useOsWindowsStore();
const systemStore = useOsSystemStore();

// 窗口管理器状态
const isVisible = computed(() => systemStore.isWindowManagerVisible);

// 显示窗口管理器
function show() {
  systemStore.showWindowManager();
}

// 隐藏窗口管理器
function hide() {
  systemStore.hideWindowManager();
}

// 过滤后的窗口列表（排除隐藏的窗口）
const visibleWindows = computed(() => {
  return windowsStore.windows.filter((window) => !window.isMinimized);
});

// 按 z-index 排序的窗口列表（最上层的窗口在最前面）
const sortedWindows = computed(() => {
  return [...visibleWindows.value].sort((a, b) => b.zIndex - a.zIndex);
});

// 激活窗口
function activateWindow(windowId: string) {
  windowsStore.activateWindow(windowId);
  hide();
}

// 最小化窗口
function minimizeWindow(windowId: string) {
  windowsStore.minimizeWindow(windowId);
}

// 最大化窗口
function maximizeWindow(windowId: string) {
  windowsStore.maximizeWindow(windowId);
}

// 关闭窗口
function closeWindow(windowId: string) {
  windowsStore.closeWindow(windowId);
}

// 快捷键处理
function handleKeydown(e: KeyboardEvent) {
  if (e.key === 'Escape') {
    hide();
  }
}

onMounted(() => {
  window.addEventListener('keydown', handleKeydown);
});

onUnmounted(() => {
  window.removeEventListener('keydown', handleKeydown);
});

// 暴露方法给父组件
defineExpose({
  show,
  hide,
});
</script>

<template>
  <div v-if="isVisible" class="window-manager-overlay" @click="hide">
    <div class="window-manager" @click.stop>
      <!-- 窗口标题栏 -->
      <div class="window-titlebar">
        <div class="window-title">窗口管理器</div>
        <div class="window-controls">
          <button class="control-button close" @click="hide">×</button>
        </div>
      </div>

      <!-- 窗口内容 -->
      <div class="window-manager-content">
        <!-- 窗口列表 -->
        <div class="window-list">
          <div v-if="sortedWindows.length === 0" class="no-windows">没有打开的窗口</div>
          <div
            v-for="window in sortedWindows"
            :key="window.id"
            class="window-item"
            :class="{ active: window.id === windowsStore.activeWindow?.id }"
            @click="activateWindow(window.id)"
          >
            <!-- 窗口图标 -->
            <div class="window-icon">
              <svg v-if="!window.icon" width="32" height="32" viewBox="0 0 32 32" fill="none">
                <rect x="4" y="4" width="24" height="24" rx="4" fill="#667eea" />
                <path d="M8 12h16M8 16h16M8 20h16" stroke="white" stroke-width="2" stroke-linecap="round" />
              </svg>
              <img v-else :src="`/icons/${window.icon}.svg`" :alt="window.title" />
            </div>

            <!-- 窗口信息 -->
            <div class="window-info">
              <div class="window-item-title">{{ window.title }}</div>
              <div class="window-item-app">{{ window.appId }}</div>
            </div>

            <!-- 窗口控制按钮 -->
            <div class="window-item-controls">
              <button class="control-btn" @click.stop="minimizeWindow(window.id)" title="最小化">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
                  <rect x="3" y="7" width="10" height="2" rx="1" fill="currentColor" />
                </svg>
              </button>
              <button class="control-btn" @click.stop="maximizeWindow(window.id)" title="最大化">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
                  <rect x="3" y="3" width="10" height="10" rx="2" fill="none" stroke="currentColor" stroke-width="2" />
                </svg>
              </button>
              <button class="control-btn close" @click.stop="closeWindow(window.id)" title="关闭">
                <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
                  <path
                    d="M12 4L4 12M4 4l8 8"
                    stroke="currentColor"
                    stroke-width="2"
                    stroke-linecap="round"
                    stroke-linejoin="round"
                  />
                </svg>
              </button>
            </div>
          </div>
        </div>

        <!-- 统计信息 -->
        <div class="window-stats">共 {{ visibleWindows.length }} 个窗口</div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.window-manager-overlay {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 10000;
  backdrop-filter: blur(8px);
}

.window-manager {
  width: 560px;
  max-height: 80vh;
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
  display: flex;
  flex-direction: column;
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

.window-manager-content {
  flex: 1;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.window-list {
  flex: 1;
  overflow-y: auto;
  padding: 8px;
}

.no-windows {
  padding: 48px 24px;
  text-align: center;
  color: #6e6e73;
  font-size: 14px;
}

.window-item {
  display: flex;
  align-items: center;
  padding: 12px;
  border-radius: 8px;
  cursor: pointer;
  transition: all 0.2s ease;
  margin-bottom: 4px;
}

.window-item:hover {
  background: rgba(0, 0, 0, 0.05);
}

.window-item.active {
  background: rgba(139, 92, 246, 0.1);
  border: 1px solid rgba(139, 92, 246, 0.2);
}

.window-icon {
  width: 32px;
  height: 32px;
  border-radius: 6px;
  overflow: hidden;
  margin-right: 12px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(0, 0, 0, 0.05);
}

.window-icon img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.window-info {
  flex: 1;
  min-width: 0;
}

.window-item-title {
  font-size: 14px;
  font-weight: 500;
  color: #1d1d1f;
  margin-bottom: 2px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.window-item-app {
  font-size: 12px;
  color: #6e6e73;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.window-item-controls {
  display: flex;
  gap: 8px;
  opacity: 0;
  transition: opacity 0.2s ease;
}

.window-item:hover .window-item-controls {
  opacity: 1;
}

.control-btn {
  width: 24px;
  height: 24px;
  border: none;
  border-radius: 4px;
  background: rgba(0, 0, 0, 0.05);
  color: #6e6e73;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.2s ease;
}

.control-btn:hover {
  background: rgba(0, 0, 0, 0.1);
  color: #1d1d1f;
}

.control-btn.close:hover {
  background: rgba(255, 95, 86, 0.1);
  color: #ff5f56;
}

.window-stats {
  padding: 12px 16px;
  border-top: 1px solid rgba(0, 0, 0, 0.05);
  font-size: 12px;
  color: #6e6e73;
  text-align: right;
}

/* 滚动条样式 */
.window-list::-webkit-scrollbar {
  width: 6px;
}

.window-list::-webkit-scrollbar-track {
  background: rgba(0, 0, 0, 0.05);
  border-radius: 3px;
}

.window-list::-webkit-scrollbar-thumb {
  background: rgba(0, 0, 0, 0.2);
  border-radius: 3px;
}

.window-list::-webkit-scrollbar-thumb:hover {
  background: rgba(0, 0, 0, 0.3);
}

/* 响应式设计 */
@media (max-width: 640px) {
  .window-manager {
    width: 90%;
    max-width: 480px;
  }

  .window-item {
    padding: 10px;
  }

  .window-icon {
    width: 28px;
    height: 28px;
    margin-right: 10px;
  }

  .window-item-title {
    font-size: 13px;
  }

  .window-item-app {
    font-size: 11px;
  }
}
</style>
