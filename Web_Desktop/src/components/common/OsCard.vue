<script setup lang="ts">
import { ref, computed } from 'vue';

const props = defineProps<{
  title?: string;
  subtitle?: string;
  padding?: 'none' | 'small' | 'medium' | 'large';
  elevation?: 'none' | 'low' | 'medium' | 'high';
  bordered?: boolean;
  collapsible?: boolean;
  collapsed?: boolean;
}>();

const emit = defineEmits<{
  (e: 'collapse', collapsed: boolean): void;
}>();

const isCollapsed = ref(props.collapsed || false);

const paddingMap = {
  none: '0',
  small: '12px',
  medium: '16px',
  large: '24px',
};

const elevationMap = {
  none: '0',
  low: '0 2px 4px rgba(0, 0, 0, 0.1)',
  medium: '0 4px 8px rgba(0, 0, 0, 0.15)',
  high: '0 8px 16px rgba(0, 0, 0, 0.2)',
};

const cardPadding = computed(() => paddingMap[props.padding || 'medium']);
const cardElevation = computed(() => elevationMap[props.elevation || 'low']);

const toggleCollapse = () => {
  if (props.collapsible) {
    isCollapsed.value = !isCollapsed.value;
    emit('collapse', isCollapsed.value);
  }
};
</script>

<template>
  <div class="os-card" :class="{ 'os-card--bordered': bordered }" :style="{ boxShadow: cardElevation }">
    <!-- Card Header -->
    <div v-if="title || subtitle || collapsible" class="os-card__header" :style="{ padding: cardPadding }">
      <div class="os-card__header-content">
        <h3 v-if="title" class="os-card__title">{{ title }}</h3>
        <p v-if="subtitle" class="os-card__subtitle">{{ subtitle }}</p>
      </div>
      <button v-if="collapsible" class="os-card__collapse-btn" @click="toggleCollapse">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
          <polyline v-if="!isCollapsed" points="6 9 12 15 18 9"></polyline>
          <polyline v-else points="6 15 12 9 18 15"></polyline>
        </svg>
      </button>
    </div>

    <!-- Card Content -->
    <div v-show="!isCollapsed" class="os-card__content" :style="{ padding: cardPadding }">
      <slot></slot>
    </div>

    <!-- Card Footer -->
    <div v-if="$slots.footer" class="os-card__footer" :style="{ padding: cardPadding }">
      <slot name="footer"></slot>
    </div>
  </div>
</template>

<style scoped>
.os-card {
  background: var(--os-bg-secondary);
  border-radius: 8px;
  overflow: hidden;
  transition: all 0.2s ease;
}

.os-card--bordered {
  border: 1px solid rgba(255, 255, 255, 0.1);
}

.os-card__header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  border-bottom: 1px solid rgba(255, 255, 255, 0.05);
}

.os-card__header-content {
  flex: 1;
}

.os-card__title {
  font-size: 16px;
  font-weight: 600;
  color: rgba(255, 255, 255, 0.9);
  margin: 0 0 4px 0;
}

.os-card__subtitle {
  font-size: 14px;
  color: rgba(255, 255, 255, 0.6);
  margin: 0;
}

.os-card__collapse-btn {
  width: 24px;
  height: 24px;
  border: none;
  background: transparent;
  color: rgba(255, 255, 255, 0.6);
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 4px;
  transition: all 0.2s ease;
}

.os-card__collapse-btn:hover {
  background: rgba(255, 255, 255, 0.1);
  color: rgba(255, 255, 255, 0.9);
}

.os-card__content {
  transition: all 0.3s ease;
}

.os-card__footer {
  border-top: 1px solid rgba(255, 255, 255, 0.05);
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 8px;
}
</style>
