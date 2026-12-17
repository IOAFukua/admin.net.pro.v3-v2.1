<script setup lang="ts">
import WidgetBase from './WidgetBase.vue';
import type { WidgetConfig } from '/@/types/widgets';
import { useOsSystemStore } from '/@/stores/os.system';
import { computed } from 'vue';

const props = defineProps<{
  widget: WidgetConfig;
}>();

const emit = defineEmits<{
  (e: 'update', updates: Partial<WidgetConfig>): void;
  (e: 'remove'): void;
  (e: 'bring-to-front'): void;
  (e: 'configure'): void;
}>();

const systemStore = useOsSystemStore();

const defaultActions = [
  { label: '新建物料', icon: '📦', action: 'material' },
  { label: '库存入库', icon: '📥', action: 'material' },
  { label: '检验登记', icon: '🔬', action: 'inspect' },
  { label: '生产记录', icon: '🏭', action: 'production' },
];

const actions = computed(() => {
  return props.widget.config?.actions?.length ? props.widget.config.actions : defaultActions;
});

const handleAction = (action: string) => {
  switch (action) {
    case 'material':
      systemStore.openApp('material');
      break;
    case 'inspect':
      systemStore.openApp('inspect');
      break;
    case 'production':
      systemStore.openApp('production');
      break;
    default:
      systemStore.openApp(action);
      console.log('Action:', action);
      break;
  }
};
</script>

<template>
  <WidgetBase
    :widget="widget"
    @update="emit('update', $event)"
    @remove="emit('remove')"
    @bring-to-front="emit('bring-to-front')"
    @configure="emit('configure')"
  >
    <div class="quick-actions">
      <button v-for="(action, index) in actions" :key="index" class="action-btn" @click="handleAction(action.action)">
        <span class="action-icon">{{ action.icon }}</span>
        <span class="action-label">{{ action.label }}</span>
      </button>
    </div>
  </WidgetBase>
</template>

<style scoped>
.quick-actions {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(50px, 1fr));
  gap: 4px;
  height: 100%;
  align-content: center;
}

.action-btn {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 3px;
  padding: clamp(4px, 0.5vw, 8px) clamp(2px, 0.25vw, 6px);
  background: rgba(255, 255, 255, 0.08);
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 8px;
  cursor: pointer;
  transition: all 0.2s ease;
  min-height: 30px;
}

.action-btn:hover {
  background: rgba(255, 255, 255, 0.15);
  border-color: rgba(255, 255, 255, 0.2);
  transform: translateY(-2px);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.2);
}

.action-btn:active {
  transform: translateY(0);
}

.action-icon {
  font-size: clamp(12px, 3vw, 18px);
}

.action-label {
  font-size: clamp(8px, 1.5vw, 10px);
  font-weight: 500;
  color: #fff;
  text-align: center;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  max-width: 100%;
}
</style>
