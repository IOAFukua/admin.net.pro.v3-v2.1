<script setup lang="ts">
import { ref, onMounted, onUnmounted, watch } from 'vue';
import WidgetBase from './WidgetBase.vue';
import type { WidgetConfig, WidgetData } from '/@/types/widgets';

const props = defineProps<{
  widget: WidgetConfig;
}>();

const emit = defineEmits<{
  (e: 'update', updates: Partial<WidgetConfig>): void;
  (e: 'remove'): void;
  (e: 'bring-to-front'): void;
  (e: 'configure'): void;
}>();

const defaultData: WidgetData[] = [
  { id: 'total', label: '总数', value: 1234, unit: '个', trend: 'up', trendValue: 12, icon: '📊', color: 'primary' },
  { id: 'active', label: '活跃', value: 892, unit: '个', trend: 'stable', trendValue: 0, icon: '⚡', color: 'success' },
  {
    id: 'pending',
    label: '待处理',
    value: 45,
    unit: '个',
    trend: 'down',
    trendValue: -8,
    icon: '⏳',
    color: 'warning',
  },
  { id: 'completed', label: '已完成', value: 2048, unit: '个', trend: 'up', trendValue: 15, icon: '✅', color: 'info' },
];

const widgetData = ref<WidgetData[]>([]);
const isLoading = ref(false);

let refreshInterval: number | null = null;

const getDataConfig = (): any => {
  if (!props.widget.config?.dataConfig) return null;
  try {
    return JSON.parse(props.widget.config.dataConfig);
  } catch {
    return null;
  }
};

const getNestedValue = (obj: any, path: string): any => {
  if (!obj || !path) return obj;
  return path.split('.').reduce((current, key) => current?.[key], obj);
};

const loadData = () => {
  const config = getDataConfig();

  if (props.widget.config?.dataSource === 'api' && props.widget.config?.apiUrl) {
    fetchApiData();
  } else if (config && config.items) {
    widgetData.value = config.items.map((item: any, index: number) => ({
      id: item.id || `item-${index}`,
      label: item.label || '未命名',
      value: item.value ?? 0,
      unit: item.unit || '',
      trend: item.trend || 'stable',
      trendValue: item.trendValue || 0,
      icon: item.icon || '📊',
      color: item.color || 'info',
    }));
  } else {
    widgetData.value = [...(props.widget.config?.dataItems || defaultData)];
  }
};

const fetchApiData = async () => {
  if (!props.widget.config?.apiUrl) return;

  isLoading.value = true;
  try {
    const headers: Record<string, string> = {};
    if (props.widget.config?.apiHeaders) {
      try {
        Object.assign(headers, JSON.parse(props.widget.config.apiHeaders));
      } catch {
        console.error('Invalid API headers JSON');
      }
    }

    const options: RequestInit = {
      method: props.widget.config?.apiMethod || 'GET',
      headers: {
        'Content-Type': 'application/json',
        ...headers,
      },
    };

    if (props.widget.config?.apiMethod === 'POST' && props.widget.config?.apiParams) {
      try {
        options.body = props.widget.config.apiParams;
      } catch {
        console.error('Invalid API params JSON');
      }
    }

    const response = await fetch(props.widget.config?.apiUrl || '', options);
    if (response.ok) {
      const result = await response.json();
      const config = getDataConfig();

      if (config && config.dataField) {
        const dataArray = getNestedValue(result, config.dataField);
        if (Array.isArray(dataArray)) {
          widgetData.value = dataArray.map((item: any, index: number) => ({
            id: item.id || `item-${index}`,
            label: item[config.labelField] || item.label || '未命名',
            value: item[config.valueField] ?? item.value ?? 0,
            unit: item[config.unitField] || item.unit || '',
            trend: item[config.trendField] || item.trend || 'stable',
            trendValue: item[config.trendValueField] || item.trendValue || 0,
            icon: item[config.iconField] || item.icon || '📊',
            color: item[config.colorField] || item.color || 'info',
          }));
        }
      } else if (result.data && Array.isArray(result.data)) {
        widgetData.value = result.data.map((item: any, index: number) => ({
          id: item.id || `item-${index}`,
          label: item.label || '未命名',
          value: item.value ?? 0,
          unit: item.unit || '',
          trend: item.trend || 'stable',
          trendValue: item.trendValue || 0,
          icon: item.icon || '📊',
          color: item.color || 'info',
        }));
      }
    }
  } catch (error) {
    console.error('Failed to fetch API data:', error);
  } finally {
    isLoading.value = false;
  }
};

const refreshData = () => {
  if (props.widget.dataSource === 'api') {
    fetchApiData();
  } else {
    widgetData.value = widgetData.value.map((item) => ({
      ...item,
      value: typeof item.value === 'number' ? item.value + Math.floor(Math.random() * 10 - 5) : item.value,
    }));
  }
};

onMounted(() => {
  loadData();
  if (props.widget.config?.refreshInterval) {
    refreshInterval = window.setInterval(refreshData, props.widget.config?.refreshInterval);
  }
});

onUnmounted(() => {
  if (refreshInterval) {
    clearInterval(refreshInterval);
    refreshInterval = null;
  }
});

watch(
  () => props.widget.dataConfig,
  () => {
    loadData();
  }
);

const getTrendIcon = (trend: string) => {
  switch (trend) {
    case 'up':
      return '↑';
    case 'down':
      return '↓';
    default:
      return '→';
  }
};

const getTrendColor = (trend: string) => {
  switch (trend) {
    case 'up':
      return '#30d158';
    case 'down':
      return '#ff453a';
    default:
      return '#8e8e93';
  }
};

const getBgColor = (color: string) => {
  const colors: Record<string, string> = {
    primary: 'rgba(10, 132, 255, 0.15)',
    success: 'rgba(48, 209, 88, 0.15)',
    warning: 'rgba(255, 149, 0, 0.15)',
    error: 'rgba(255, 69, 58, 0.15)',
    info: 'rgba(90, 200, 250, 0.15)',
  };
  return colors[color] || colors.info;
};

const getBorderColor = (color: string) => {
  const colors: Record<string, string> = {
    primary: 'rgba(10, 132, 255, 0.3)',
    success: 'rgba(48, 209, 88, 0.3)',
    warning: 'rgba(255, 149, 0, 0.3)',
    error: 'rgba(255, 69, 58, 0.3)',
    info: 'rgba(90, 200, 250, 0.3)',
  };
  return colors[color] || colors.info;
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
    <div :class="['statistics-container', `statistics-${widget.config?.displayMode || 'grid'}`]">
      <div
        v-for="item in widgetData"
        :key="item.id"
        :class="['stat-item', `stat-item-${widget.config?.displayMode || 'grid'}`]"
        :style="{
          background: getBgColor(item.color),
          borderColor: getBorderColor(item.color),
        }"
      >
        <div class="stat-icon">{{ item.icon }}</div>
        <div class="stat-info">
          <div class="stat-label">{{ item.label }}</div>
          <div class="stat-value">
            {{ item.value }}
            <span v-if="item.unit" class="stat-unit">{{ item.unit }}</span>
          </div>
          <div v-if="item.trend" class="stat-trend" :style="{ color: getTrendColor(item.trend) }">
            {{ getTrendIcon(item.trend) }}
            {{ item.trendValue > 0 ? '+' : '' }}{{ item.trendValue }}%
          </div>
        </div>
      </div>
    </div>
  </WidgetBase>
</template>

<style scoped>
.statistics-container {
  height: 100%;
  padding: 8px;
  box-sizing: border-box;
}

.statistics-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(70px, 1fr));
  gap: 5px;
  height: 100%;
  align-content: center;
}

.statistics-list {
  display: flex;
  flex-direction: column;
  gap: 6px;
  height: 100%;
  overflow-y: auto;
}

.statistics-card {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 8px;
  height: 100%;
  align-content: start;
}

.stat-item {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 8px;
  border-radius: 8px;
  border: 1px solid;
  transition: all 0.2s ease;
  min-width: 0;
}

.stat-item-grid {
  flex-direction: column;
  text-align: center;
}

.stat-item-list {
  justify-content: space-between;
}

.stat-item-card {
  flex-direction: column;
  text-align: center;
  padding: 12px 8px;
}

.stat-item:hover {
  transform: translateY(-2px);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.2);
}

.stat-icon {
  font-size: clamp(14px, 3vw, 24px);
  flex-shrink: 0;
}

.stat-item-grid .stat-icon {
  font-size: clamp(16px, 4vw, 28px);
}

.stat-item-card .stat-icon {
  font-size: clamp(20px, 5vw, 36px);
}

.stat-info {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.stat-item-grid .stat-info {
  align-items: center;
}

.stat-item-list .stat-info {
  align-items: flex-start;
}

.stat-item-card .stat-info {
  align-items: center;
}

.stat-label {
  font-size: clamp(10px, 1.5vw, 12px);
  color: rgba(255, 255, 255, 0.6);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.stat-item-card .stat-label {
  font-size: clamp(11px, 2vw, 14px);
}

.stat-value {
  font-size: clamp(14px, 2.5vw, 18px);
  font-weight: 700;
  color: #fff;
  white-space: nowrap;
}

.stat-item-card .stat-value {
  font-size: clamp(18px, 3vw, 24px);
}

.stat-unit {
  font-size: clamp(10px, 1.5vw, 12px);
  font-weight: 500;
  color: rgba(255, 255, 255, 0.7);
}

.stat-item-card .stat-unit {
  font-size: clamp(11px, 2vw, 14px);
}

.stat-trend {
  font-size: clamp(10px, 1.5vw, 12px);
  font-weight: 600;
  white-space: nowrap;
}

.stat-item-card .stat-trend {
  font-size: clamp(11px, 2vw, 14px);
}
</style>
