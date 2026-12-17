<script setup lang="ts">
import { ref, onErrorCaptured } from 'vue';

const props = defineProps<{
  fallback?: string;
  fallbackComponent?: any;
}>();

const emit = defineEmits<{
  (e: 'error', error: Error, instance: any): void;
}>();

const error = ref<Error | null>(null);
const errorInfo = ref<any>(null);

onErrorCaptured((err: Error, instance: any, info: string) => {
  error.value = err;
  errorInfo.value = {
    instance,
    info,
  };
  emit('error', err, instance);
  return false;
});
</script>

<template>
  <div v-if="error" class="error-boundary">
    <div v-if="props.fallbackComponent" class="error-fallback">
      <component :is="props.fallbackComponent" :error="error" :errorInfo="errorInfo" />
    </div>
    <div v-else class="error-content">
      <div class="error-icon">
        <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
          <circle cx="12" cy="12" r="10"></circle>
          <line x1="12" y1="8" x2="12" y2="12"></line>
          <line x1="12" y1="16" x2="12.01" y2="16"></line>
        </svg>
      </div>
      <h3 class="error-title">组件渲染错误</h3>
      <p class="error-message">{{ error.message }}</p>
      <div v-if="props.fallback" class="error-fallback-text">
        {{ props.fallback }}
      </div>
    </div>
  </div>
  <slot v-else></slot>
</template>

<style scoped>
.error-boundary {
  width: 100%;
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  background: var(--os-bg-secondary);
  border-radius: 8px;
}

.error-content {
  text-align: center;
  padding: 24px;
  max-width: 400px;
}

.error-icon {
  color: var(--os-error-color);
  margin-bottom: 16px;
}

.error-title {
  font-size: 16px;
  font-weight: 600;
  color: rgba(255, 255, 255, 0.9);
  margin-bottom: 8px;
}

.error-message {
  font-size: 14px;
  color: rgba(255, 255, 255, 0.6);
  margin-bottom: 16px;
  word-break: break-word;
}

.error-fallback-text {
  font-size: 14px;
  color: rgba(255, 255, 255, 0.7);
  background: rgba(255, 255, 255, 0.05);
  padding: 12px;
  border-radius: 4px;
}
</style>
