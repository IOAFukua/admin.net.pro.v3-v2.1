<script setup lang="ts">
import { computed } from 'vue';

interface Tab {
  id: string;
  label: string;
  disabled?: boolean;
}

interface Props {
  modelValue?: string;
  tabs?: Tab[];
  type?: 'default' | 'card' | 'underline';
}

const props = withDefaults(defineProps<Props>(), {
  tabs: () => [],
  type: 'underline',
});

const emit = defineEmits(['update:modelValue', 'change']);

const handleTabClick = (tab: Tab) => {
  if (tab.disabled) return;
  emit('update:modelValue', tab.id);
  emit('change', tab.id);
};
</script>

<template>
  <div class="os-tabs" :class="`os-tabs-${type}`">
    <div class="os-tabs-nav">
      <div
        v-for="tab in tabs"
        :key="tab.id"
        class="os-tabs-nav-item"
        :class="{ 'is-active': modelValue === tab.id, 'is-disabled': tab.disabled }"
        @click="handleTabClick(tab)"
      >
        {{ tab.label }}
      </div>
      <div v-if="type === 'underline'" class="os-tabs-nav-underline" :style="{ left: `0px` }"></div>
    </div>
  </div>
</template>

<style scoped>
.os-tabs {
  width: 100%;
}

.os-tabs-nav {
  position: relative;
  display: flex;
  gap: 4px;
  border-bottom: 1px solid var(--os-glass-border-light);
}

.os-tabs-nav-item {
  padding: 12px 16px;
  cursor: pointer;
  color: var(--os-text-secondary);
  font-size: var(--os-font-size-xs-plus);
  transition: all var(--os-transition-fast);
  border-bottom: 2px solid transparent;
}

.os-tabs-nav-item:hover:not(.is-disabled) {
  color: var(--os-text-primary);
}

.os-tabs-nav-item.is-active {
  color: var(--os-accent-blue);
  font-weight: 500;
}

.os-tabs-nav-item.is-disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.os-tabs-underline .os-tabs-nav-item {
  border-bottom-width: 2px;
}

.os-tabs-underline .os-tabs-nav-item.is-active {
  border-bottom-color: var(--os-accent-blue);
}

.os-tabs-card .os-tabs-nav-item {
  border: 1px solid var(--os-glass-border-light);
  border-bottom: none;
  border-radius: 8px 8px 0 0;
  background: var(--os-glass-bg);
  margin-bottom: -1px;
}

.os-tabs-card .os-tabs-nav-item.is-active {
  background: var(--os-accent-blue);
  color: white;
  border-color: var(--os-accent-blue);
}
</style>
