<script setup lang="ts">
import { computed } from 'vue';

const props = defineProps<{
  type?: 'primary' | 'secondary' | 'danger' | 'success' | 'warning';
  size?: 'small' | 'medium' | 'large';
  variant?: 'filled' | 'outlined' | 'text';
  disabled?: boolean;
  loading?: boolean;
  icon?: string;
}>();

const emit = defineEmits<{
  (e: 'click', event: MouseEvent): void;
}>();

const buttonClass = computed(() => {
  return [
    'os-button',
    `os-button--${props.type || 'primary'}`,
    `os-button--${props.size || 'medium'}`,
    `os-button--${props.variant || 'filled'}`,
    { 'os-button--disabled': props.disabled },
    { 'os-button--loading': props.loading },
  ];
});

const handleClick = (event: MouseEvent) => {
  if (!props.disabled && !props.loading) {
    emit('click', event);
  }
};
</script>

<template>
  <button class="os-button" :class="buttonClass" :disabled="disabled || loading" @click="handleClick">
    <span v-if="loading" class="os-button__loading"></span>
    <span v-if="icon && !loading" class="os-button__icon">{{ icon }}</span>
    <span class="os-button__text"><slot></slot></span>
  </button>
</template>

<style scoped>
.os-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border: none;
  border-radius: 6px;
  font-size: var(--os-font-size-xs-plus);
  font-weight: 500;
  cursor: pointer;
  transition: all 0.2s ease;
  position: relative;
  overflow: hidden;
}

.os-button--small {
  padding: 6px 12px;
  font-size: var(--os-font-size-xs-plus);
}

.os-button--medium {
  padding: 8px 16px;
  font-size: var(--os-font-size-lg);
}

.os-button--large {
  padding: 10px 20px;
  font-size: var(--os-font-size-xl);
}

.os-button--primary.os-button--filled {
  background: var(--os-accent-blue);
  color: white;
}

.os-button--primary.os-button--filled:hover {
  background: var(--os-accent-blue-dark);
  transform: translateY(-1px);
}

.os-button--primary.os-button--outlined {
  background: transparent;
  color: var(--os-accent-blue);
  border: 1px solid var(--os-accent-blue);
}

.os-button--primary.os-button--outlined:hover {
  background: rgba(10, 132, 255, 0.1);
}

.os-button--primary.os-button--text {
  background: transparent;
  color: var(--os-accent-blue);
  border: none;
}

.os-button--primary.os-button--text:hover {
  background: rgba(10, 132, 255, 0.1);
}

.os-button--secondary.os-button--filled {
  background: rgba(255, 255, 255, 0.1);
  color: rgba(255, 255, 255, 0.9);
}

.os-button--secondary.os-button--filled:hover {
  background: rgba(255, 255, 255, 0.15);
}

.os-button--danger.os-button--filled {
  background: #ff3b30;
  color: white;
}

.os-button--danger.os-button--filled:hover {
  background: #ff453a;
}

.os-button--success.os-button--filled {
  background: #34c759;
  color: white;
}

.os-button--success.os-button--filled:hover {
  background: #30b550;
}

.os-button--warning.os-button--filled {
  background: #ff9500;
  color: white;
}

.os-button--warning.os-button--filled:hover {
  background: #ff8e00;
}

.os-button--disabled {
  opacity: 0.5;
  cursor: not-allowed !important;
  transform: none !important;
}

.os-button--loading {
  width: 16px;
  height: 16px;
  border: 2px solid rgba(255, 255, 255, 0.3);
  border-top-color: white;
  border-radius: 50%;
  animation: spin 1s linear infinite;
}

.os-button__icon {
  font-size: var(--os-font-size-xl);
}

.os-button__text {
  white-space: nowrap;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}
</style>
