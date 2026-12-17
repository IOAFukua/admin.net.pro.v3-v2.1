<template>
  <div class="os-pagination">
    <div class="page-info">
      {{ `共 ${total} 条记录，每页 ${pageSize} 条，共 ${totalPages} 页，当前 ${currentPage} 页` }}
    </div>
    <div class="page-buttons">
      <button class="page-button" :disabled="currentPage === 1" @click="$emit('update:currentPage', 1)">首页</button>
      <button class="page-button" :disabled="currentPage === 1" @click="$emit('update:currentPage', currentPage - 1)">
        上一页
      </button>
      <button
        class="page-button"
        :disabled="currentPage === totalPages"
        @click="$emit('update:currentPage', currentPage + 1)"
      >
        下一页
      </button>
      <button
        class="page-button"
        :disabled="currentPage === totalPages"
        @click="$emit('update:currentPage', totalPages)"
      >
        末页
      </button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue';

const props = defineProps<{
  total: number;
  pageSize: number;
  currentPage: number;
}>();

const emit = defineEmits<{
  (e: 'update:currentPage', value: number): void;
}>();

const totalPages = computed(() => {
  return Math.ceil(props.total / props.pageSize);
});
</script>

<style scoped>
.os-pagination {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: var(--os-space-sm);
  font-size: var(--os-font-size-xs-plus);
  color: var(--os-text-secondary);
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  position: sticky;
  bottom: 0;
  z-index: 10;
}

.page-buttons {
  display: flex;
  align-items: center;
  gap: var(--os-space-xs);
}

.page-button {
  padding: 2px 8px;
  background: rgba(255, 255, 255, 0.08);
  color: var(--os-text-primary);
  border: 1px solid var(--os-glass-border);
  border-radius: 4px;
  font-size: var(--os-font-size-xs-plus);
  cursor: pointer;
  transition: all 0.2s ease;
  font-family: var(--os-font-sans);
  height: 24px;
  display: flex;
  align-items: center;
  justify-content: center;
}

.page-button:hover:not(:disabled) {
  background: rgba(255, 255, 255, 0.12);
  border-color: rgba(255, 255, 255, 0.2);
  transform: translateY(-1px);
}

.page-button:disabled {
  opacity: 0.5;
  cursor: not-allowed;
  transform: none;
}

.page-info {
  padding: 0 var(--os-space-sm);
  color: var(--os-text-primary);
  font-family: var(--os-font-sans);
  font-size: var(--os-font-size-xs-plus);
}
</style>
