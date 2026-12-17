<script setup lang="ts">
const props = defineProps<{
  title?: string;
  message?: string;
  icon?: string;
  actionText?: string;
}>();

const emit = defineEmits<{
  (e: 'action'): void;
}>();

const defaultTitle = props.title || '暂无数据';
const defaultMessage = props.message || '当前没有可用数据';
const defaultIcon = props.icon || '📭';
</script>

<template>
  <div class="empty-state">
    <div class="empty-icon">{{ defaultIcon }}</div>
    <h3 class="empty-title">{{ defaultTitle }}</h3>
    <p class="empty-message">{{ defaultMessage }}</p>
    <button v-if="actionText" class="empty-action" @click="emit('action')">
      {{ actionText }}
    </button>
  </div>
</template>

<style scoped>
.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 48px 24px;
  text-align: center;
  background: var(--os-bg-secondary);
  border-radius: 8px;
}

.empty-icon {
  font-size: 48px;
  margin-bottom: 16px;
  opacity: 0.5;
}

.empty-title {
  font-size: 16px;
  font-weight: 600;
  color: rgba(255, 255, 255, 0.9);
  margin-bottom: 8px;
}

.empty-message {
  font-size: 14px;
  color: rgba(255, 255, 255, 0.6);
  margin-bottom: 24px;
  max-width: 300px;
}

.empty-action {
  padding: 8px 16px;
  background: var(--os-accent-blue);
  color: white;
  border: none;
  border-radius: 4px;
  font-size: 14px;
  cursor: pointer;
  transition: all 0.2s ease;
}

.empty-action:hover {
  background: var(--os-accent-blue-dark);
  transform: translateY(-1px);
}
</style>
