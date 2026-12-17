<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue';
import { on } from '../../utils/eventManager';

// Toast 状态
const showToast = ref(false);
const toastMessage = ref('');
const toastType = ref<'success' | 'error' | 'info' | 'warning'>('info');

// 监听 toast 事件
onMounted(() => {
  on('toast.show', (data: any) => {
    toastMessage.value = data.message;
    toastType.value = data.type;
    showToast.value = true;

    // 自动隐藏
    setTimeout(() => {
      showToast.value = false;
    }, data.duration || 3000);
  });
});

// 清理事件监听
onUnmounted(() => {
  // 这里可以清理事件监听，但 eventManager 目前没有提供 off 方法
  // 实际应用中应该添加 off 方法来清理事件监听
});
</script>

<template>
  <div v-if="showToast" class="os-toast-container">
    <div :class="['os-toast', toastType]" class="os-toast">
      <div class="toast-icon">
        <span v-if="toastType === 'success'">✓</span>
        <span v-else-if="toastType === 'error'">✗</span>
        <span v-else-if="toastType === 'warning'">⚠</span>
        <span v-else>ℹ</span>
      </div>
      <div class="toast-message">{{ toastMessage }}</div>
    </div>
  </div>
</template>

<style scoped>
.os-toast-container {
  position: fixed;
  top: 20px;
  right: 20px;
  z-index: 9999;
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.os-toast {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 12px 20px;
  border-radius: 8px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
  animation: slideIn 0.3s ease-out;
  min-width: 300px;
  background: rgba(255, 255, 255, 0.95);
  color: #333;
  backdrop-filter: blur(10px);
  border: 1px solid rgba(0, 0, 0, 0.1);
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
}

.os-toast.success {
  background: rgba(242, 249, 242, 0.95);
  border-color: rgba(52, 199, 89, 0.3);
  color: #34c759;
}

.os-toast.error {
  background: rgba(255, 242, 242, 0.95);
  border-color: rgba(255, 59, 48, 0.3);
  color: #ff3b30;
}

.os-toast.warning {
  background: rgba(255, 252, 245, 0.95);
  border-color: rgba(255, 149, 0, 0.3);
  color: #ff9500;
}

.os-toast.info {
  background: rgba(242, 247, 255, 0.95);
  border-color: rgba(0, 122, 255, 0.3);
  color: #007aff;
}

.toast-icon {
  font-size: 16px;
  font-weight: bold;
  min-width: 20px;
  text-align: center;
}

.toast-message {
  flex: 1;
  font-size: 14px;
  line-height: 1.4;
}

@keyframes slideIn {
  from {
    transform: translateX(100%);
    opacity: 0;
  }
  to {
    transform: translateX(0);
    opacity: 1;
  }
}
</style>
