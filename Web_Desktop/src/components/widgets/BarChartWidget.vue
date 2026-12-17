<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { WidgetConfig, WidgetType, ChartDataConfig } from '/@/types/widgets';
import WidgetBase from './WidgetBase.vue';

const hoveredBar = ref<number | null>(null);
const tooltipPosition = ref({ x: 0, y: 0 });
const tooltipData = ref<{ label: string; value: number } | null>(null);

const props = defineProps<{
  widget: WidgetConfig;
}>();

const emit = defineEmits<{
  (e: 'update', updates: Partial<WidgetConfig>): void;
  (e: 'remove'): void;
  (e: 'bring-to-front'): void;
  (e: 'configure'): void;
}>();

const defaultChartData: ChartDataConfig = {
  labels: ['产品A', '产品B', '产品C', '产品D', '产品E'],
  datasets: [
    {
      label: '销量',
      data: [1200, 1900, 3000, 5000, 2000],
      backgroundColor: [
        'rgba(10, 132, 255, 0.8)',
        'rgba(0, 204, 85, 0.8)',
        'rgba(255, 193, 7, 0.8)',
        'rgba(255, 87, 34, 0.8)',
        'rgba(156, 39, 176, 0.8)',
      ],
      borderColor: [
        'rgba(10, 132, 255, 1)',
        'rgba(0, 204, 85, 1)',
        'rgba(255, 193, 7, 1)',
        'rgba(255, 87, 34, 1)',
        'rgba(156, 39, 176, 1)',
      ],
      borderWidth: 0,
    },
  ],
};

const apiChartData = ref<ChartDataConfig | null>(null);
const isLoading = ref(false);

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

const hexToRgba = (hex: string, alpha: number): string => {
  if (!hex.startsWith('#')) return hex;
  const r = parseInt(hex.slice(1, 3), 16);
  const g = parseInt(hex.slice(3, 5), 16);
  const b = parseInt(hex.slice(5, 7), 16);
  return `rgba(${r}, ${g}, ${b}, ${alpha})`;
};

const loadApiData = async () => {
  if (props.widget.config?.dataSource !== 'api' || !props.widget.config?.apiUrl) {
    apiChartData.value = null;
    return;
  }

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

      if (config && config.labelsField) {
        const labels = getNestedValue(result, config.labelsField);
        const datasets = getNestedValue(result, config.datasetsField);

        if (Array.isArray(labels) && Array.isArray(datasets)) {
          apiChartData.value = {
            labels,
            datasets: datasets.map((ds: any) => ({
              label: ds.label || '数据',
              data: ds.data || [],
              backgroundColor: ds.backgroundColor || 'rgba(10, 132, 255, 0.8)',
              borderColor: ds.borderColor || 'rgba(10, 132, 255, 1)',
              borderWidth: ds.borderWidth ?? 0,
            })),
          };
        }
      } else if (result.labels && result.datasets) {
        apiChartData.value = result;
      }
    }
  } catch (error) {
    console.error('Failed to fetch API data:', error);
    apiChartData.value = null;
  } finally {
    isLoading.value = false;
  }
};

const chartData = computed((): ChartDataConfig => {
  if (apiChartData.value) {
    return apiChartData.value;
  }

  const config = getDataConfig();
  if (config && config.labels && config.datasets) {
    return {
      labels: config.labels,
      datasets: config.datasets.map((ds: any) => {
        const color = ds.color || '#0a84ff';
        return {
          label: ds.label || '数据',
          data: ds.data || [],
          backgroundColor: ds.backgroundColor || hexToRgba(color, 0.8),
          borderColor: ds.borderColor || color,
          borderWidth: ds.borderWidth ?? 0,
        };
      }),
    };
  }

  if (props.widget.config?.chartData) {
    return props.widget.config.chartData;
  }

  return defaultChartData;
});

const maxValue = computed(() => {
  return Math.max(...chartData.value.datasets.flatMap((ds) => ds.data));
});

const barHeights = computed(() => {
  return chartData.value.datasets[0].data.map((value) => {
    return (value / maxValue.value) * 100;
  });
});

let refreshInterval: number | null = null;

const refreshData = () => {
  const updates: Partial<WidgetConfig> = {
    config: {
      ...props.widget.config,
      chartData: {
        ...chartData.value,
        datasets: chartData.value.datasets.map((ds) => ({
          ...ds,
          data: ds.data.map((v) => Math.max(0, v + Math.floor(Math.random() * 200 - 100))),
        })),
      },
    },
  };
  emit('update', updates);
};

const loadData = () => {
  if (props.widget.config?.dataSource === 'api') {
    loadApiData();
  } else {
    apiChartData.value = null;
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
  () => props.widget.config?.refreshInterval,
  (newInterval) => {
    if (refreshInterval) {
      clearInterval(refreshInterval);
      refreshInterval = null;
    }
    if (newInterval) {
      refreshInterval = window.setInterval(refreshData, newInterval);
    }
  }
);

watch(
  () => props.widget.dataConfig,
  () => {
    loadData();
  }
);

watch(
  () => props.widget.dataSource,
  () => {
    loadData();
  }
);

const handleBarHover = (index: number, event: MouseEvent) => {
  hoveredBar.value = index;
  const value = chartData.value.datasets[0].data[index];
  const label = chartData.value.labels[index];
  tooltipData.value = { label, value };
  handleBarMove(event);
};

const handleBarMove = (event: MouseEvent) => {
  const rect = (event.currentTarget as HTMLElement).closest('.bar-chart-container')?.getBoundingClientRect();
  if (rect) {
    tooltipPosition.value = {
      x: event.clientX - rect.left - 40,
      y: event.clientY - rect.top - 45,
    };
  }
};

const handleBarLeave = () => {
  hoveredBar.value = null;
  tooltipData.value = null;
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
    <div class="bar-chart-container">
      <svg class="chart-svg" viewBox="0 0 200 100" preserveAspectRatio="none">
        <defs>
          <linearGradient
            v-for="(color, idx) in chartData.datasets[0].backgroundColor"
            :key="'barGradient-' + idx"
            :id="'barGradient' + idx"
            x1="0%"
            y1="0%"
            x2="0%"
            y2="100%"
          >
            <stop offset="0%" :stop-color="color" />
            <stop offset="100%" :stop-color="color.replace(/0\.8\)$/, '0.5)')" />
          </linearGradient>
        </defs>

        <line x1="0" y1="90" x2="200" y2="90" stroke="rgba(255,255,255,0.2)" stroke-width="0.5" />
        <line
          x1="0"
          y1="65"
          x2="200"
          y2="65"
          stroke="rgba(255,255,255,0.1)"
          stroke-width="0.5"
          stroke-dasharray="2,2"
        />
        <line
          x1="0"
          y1="40"
          x2="200"
          y2="40"
          stroke="rgba(255,255,255,0.1)"
          stroke-width="0.5"
          stroke-dasharray="2,2"
        />
        <line
          x1="0"
          y1="15"
          x2="200"
          y2="15"
          stroke="rgba(255,255,255,0.1)"
          stroke-width="0.5"
          stroke-dasharray="2,2"
        />

        <g
          v-for="(height, index) in barHeights"
          :key="index"
          class="bar-group"
          @mouseenter="handleBarHover(index, $event)"
          @mousemove="handleBarMove($event)"
          @mouseleave="handleBarLeave"
        >
          <rect
            :x="10 + index * 36"
            :y="90 - height * 0.75"
            width="26"
            :height="height * 0.75"
            :fill="'url(#barGradient' + index + ')'"
            rx="2"
            :class="['chart-bar', { 'chart-bar-hovered': hoveredBar === index }]"
          >
            <animate
              attributeName="height"
              from="0"
              :to="height * 0.75"
              dur="0.8s"
              fill="freeze"
              :begin="`${0.1 + index * 0.1}s`"
            />
            <animate
              attributeName="y"
              from="90"
              :to="90 - height * 0.75"
              dur="0.8s"
              fill="freeze"
              :begin="`${0.1 + index * 0.1}s`"
            />
          </rect>
        </g>

        <text
          v-for="(label, index) in chartData.labels"
          :key="index"
          :x="23 + index * 36"
          y="98"
          fill="rgba(255,255,255,0.6)"
          font-size="6"
          text-anchor="middle"
        >
          {{ label }}
        </text>
      </svg>

      <div v-if="widget.config?.showLegend !== false" class="chart-legend">
        <div v-for="(dataset, dsIdx) in chartData.datasets" :key="dsIdx" class="legend-item">
          <span class="legend-color" :style="{ backgroundColor: dataset.backgroundColor[0] }"></span>
          <span>{{ dataset.label }}</span>
        </div>
      </div>

      <div
        v-if="tooltipData && widget.config?.showTooltip !== false"
        class="chart-tooltip"
        :style="{ left: tooltipPosition.x + 'px', top: tooltipPosition.y + 'px' }"
      >
        <div class="tooltip-label">{{ tooltipData.label }}</div>
        <div class="tooltip-value">{{ tooltipData.value }}</div>
      </div>
    </div>
  </WidgetBase>
</template>

<style scoped>
.bar-chart-container {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  padding: 4px;
  box-sizing: border-box;
}

.chart-svg {
  flex: 1;
  width: 100%;
  min-height: 0;
}

.chart-bar {
  filter: drop-shadow(0 2px 4px rgba(0, 0, 0, 0.2));
}

.chart-legend {
  display: flex;
  justify-content: center;
  gap: 8px;
  flex-wrap: wrap;
}

.legend-item {
  display: flex;
  align-items: center;
  gap: 3px;
  font-size: 9px;
  color: rgba(255, 255, 255, 0.7);
}

.legend-color {
  width: 8px;
  height: 8px;
  border-radius: 2px;
}

.bar-group {
  cursor: pointer;
}

.chart-bar {
  filter: drop-shadow(0 2px 4px rgba(0, 0, 0, 0.2));
  transition: filter 0.2s ease;
}

.chart-bar-hovered {
  filter: drop-shadow(0 4px 8px rgba(0, 0, 0, 0.4)) brightness(1.1);
}

.chart-tooltip {
  position: absolute;
  background: rgba(30, 30, 32, 0.95);
  border: 1px solid rgba(255, 255, 255, 0.15);
  border-radius: 8px;
  padding: 8px 12px;
  pointer-events: none;
  z-index: 100;
  backdrop-filter: blur(10px);
}

.tooltip-label {
  font-size: 11px;
  color: rgba(255, 255, 255, 0.7);
  margin-bottom: 4px;
}

.tooltip-value {
  font-size: 16px;
  font-weight: 700;
  color: #fff;
}
</style>
