<script setup lang="ts">
import { computed } from 'vue';

const props = defineProps<{
  message?: string;
  size?: 'small' | 'medium' | 'large';
  fullscreen?: boolean;
}>();

const sizeMap = {
  small: '16px',
  medium: '32px',
  large: '48px',
};

const loadingSize = computed(() => sizeMap[props.size || 'medium']);
</script>

<template>
  <div class="loading-state" :class="{ fullscreen: fullscreen }">
    <div class="loading-spinner" :style="{ width: loadingSize, height: loadingSize }"></div>
    <p v-if="message" class="loading-message">{{ message }}</p>
  </div>
</template>

<style scoped>
.loading-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 24px;
  gap: 16px;
}

.loading-state.fullscreen {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.8);
  z-index: 9999;
}

.loading-spinner {
  border: 3px solid rgba(255, 255, 255, 0.3);
  border-top-color: var(--os-accent-blue);
  border-radius: 50%;
  animation: spin 1s linear infinite;
}

.loading-message {
  font-size: 14px;
  color: rgba(255, 255, 255, 0.7);
  margin: 0;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}
</style>
