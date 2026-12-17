<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { WidgetConfig, WidgetType, ChartDataConfig } from '/@/types/widgets';
import WidgetBase from './WidgetBase.vue';

const hoveredPoint = ref<{ dsIdx: number; pointIdx: number } | null>(null);
const tooltipPosition = ref({ x: 0, y: 0 });
const tooltipData = ref<{ label: string; value: number; series: string } | null>(null);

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
  labels: ['1月', '2月', '3月', '4月', '5月', '6月'],
  datasets: [
    {
      label: '销售额',
      data: [120, 190, 300, 500, 200, 300],
      borderColor: '#0a84ff',
      backgroundColor: 'rgba(10, 132, 255, 0.2)',
      tension: 0.4,
      fill: true,
    },
    {
      label: '利润',
      data: [50, 120, 200, 300, 150, 200],
      borderColor: '#00cc55',
      backgroundColor: 'rgba(0, 204, 85, 0.2)',
      tension: 0.4,
      fill: true,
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
              borderColor: ds.borderColor || '#0a84ff',
              backgroundColor: ds.backgroundColor || 'rgba(10, 132, 255, 0.2)',
              tension: ds.tension ?? 0.4,
              fill: ds.fill ?? true,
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
      datasets: config.datasets.map((ds: any) => ({
        label: ds.label || '数据',
        data: ds.data || [],
        borderColor: ds.borderColor || '#0a84ff',
        backgroundColor: ds.backgroundColor || 'rgba(10, 132, 255, 0.2)',
        tension: ds.tension ?? 0.4,
        fill: ds.fill ?? true,
      })),
    };
  }

  if (props.widget.config?.chartData) {
    return props.widget.config.chartData;
  }

  return defaultChartData;
});

const maxValue = computed(() => {
  const allValues = chartData.value.datasets.flatMap((ds) => ds.data);
  return Math.max(...allValues);
});

const minValue = computed(() => {
  const allValues = chartData.value.datasets.flatMap((ds) => ds.data);
  return Math.min(...allValues);
});

const chartHeight = 75;
const chartTop = 10;

const getYPosition = (value: number) => {
  const range = maxValue.value - minValue.value || 1;
  const normalized = (value - minValue.value) / range;
  return chartTop + chartHeight * (1 - normalized);
};

const getXPosition = (index: number, total: number) => {
  const padding = 15;
  const width = 200 - padding * 2;
  return padding + (index / (total - 1)) * width;
};

const getLinePoints = (datasetIndex: number) => {
  const data = chartData.value.datasets[datasetIndex].data;
  return data.map((value, index) => ({
    x: getXPosition(index, data.length),
    y: getYPosition(value),
  }));
};

const getLinePath = (datasetIndex: number) => {
  const points = getLinePoints(datasetIndex);
  return points.map((p, i) => `${i === 0 ? 'M' : 'L'} ${p.x} ${p.y}`).join(' ');
};

const getLineAreaPath = (datasetIndex: number) => {
  const points = getLinePoints(datasetIndex);
  const linePath = points.map((p, i) => `${i === 0 ? 'M' : 'L'} ${p.x} ${p.y}`).join(' ');
  const lastX = points[points.length - 1].x;
  const firstX = points[0].x;
  return `${linePath} L ${lastX} 90 L ${firstX} 90 Z`;
};

let refreshInterval: number | null = null;

const refreshData = () => {
  const updates: Partial<WidgetConfig> = {
    config: {
      ...props.widget.config,
      chartData: {
        ...chartData.value,
        datasets: chartData.value.datasets.map((ds) => ({
          ...ds,
          data: ds.data.map((v) => v + Math.floor(Math.random() * 20 - 10)),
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

const handlePointHover = (dsIdx: number, pointIdx: number, event: MouseEvent) => {
  hoveredPoint.value = { dsIdx, pointIdx };
  const value = chartData.value.datasets[dsIdx].data[pointIdx];
  const label = chartData.value.labels[pointIdx];
  const series = chartData.value.datasets[dsIdx].label;
  tooltipData.value = { label, value, series };
  handlePointMove(event);
};

const handlePointMove = (event: MouseEvent) => {
  const rect = (event.currentTarget as HTMLElement).closest('.line-chart-container')?.getBoundingClientRect();
  if (rect) {
    tooltipPosition.value = {
      x: event.clientX - rect.left - 50,
      y: event.clientY - rect.top - 50,
    };
  }
};

const handlePointLeave = () => {
  hoveredPoint.value = null;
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
    <div class="line-chart-container">
      <svg class="chart-svg" viewBox="0 0 200 100" preserveAspectRatio="none">
        <defs>
          <linearGradient
            v-for="(dataset, dsIdx) in chartData.datasets"
            :key="'gradient-' + dsIdx"
            :id="'lineGradient' + dsIdx"
            x1="0%"
            y1="0%"
            x2="0%"
            y2="100%"
          >
            <stop offset="0%" :stop-color="dataset.borderColor" stop-opacity="0.3" />
            <stop offset="100%" :stop-color="dataset.borderColor" stop-opacity="0" />
          </linearGradient>
          <filter
            v-for="(dataset, dsIdx) in chartData.datasets"
            :key="'filter-' + dsIdx"
            :id="'lineShadow' + dsIdx"
            x="-20%"
            y="-20%"
            width="140%"
            height="140%"
          >
            <feDropShadow dx="0" dy="1" stdDeviation="1" flood-opacity="0.3" />
          </filter>
        </defs>

        <line x1="15" y1="10" x2="185" y2="10" stroke="rgba(255,255,255,0.1)" stroke-width="0.5" />
        <line x1="15" y1="30" x2="185" y2="30" stroke="rgba(255,255,255,0.1)" stroke-width="0.5" />
        <line x1="15" y1="50" x2="185" y2="50" stroke="rgba(255,255,255,0.1)" stroke-width="0.5" />
        <line x1="15" y1="70" x2="185" y2="70" stroke="rgba(255,255,255,0.1)" stroke-width="0.5" />
        <line x1="15" y1="90" x2="185" y2="90" stroke="rgba(255,255,255,0.2)" stroke-width="0.5" />

        <template v-for="(dataset, dsIdx) in chartData.datasets" :key="'area-' + dsIdx">
          <path :d="getLineAreaPath(dsIdx)" :fill="'url(#lineGradient' + dsIdx + ')'" class="chart-area" />
        </template>

        <template v-for="(dataset, dsIdx) in chartData.datasets" :key="'line-' + dsIdx">
          <path
            :d="getLinePath(dsIdx)"
            fill="none"
            :stroke="dataset.borderColor"
            stroke-width="2"
            stroke-linecap="round"
            stroke-linejoin="round"
            class="chart-path"
            :filter="'url(#lineShadow' + dsIdx + ')'"
          />
        </template>

        <template v-for="(dataset, dsIdx) in chartData.datasets" :key="'points-' + dsIdx">
          <g
            v-for="(point, index) in getLinePoints(dsIdx)"
            :key="'p' + dsIdx + '-' + index"
            class="point-group"
            @mouseenter="handlePointHover(dsIdx, index, $event)"
            @mousemove="handlePointMove($event)"
            @mouseleave="handlePointLeave"
          >
            <circle
              :cx="point.x"
              :cy="point.y"
              r="6"
              :fill="dataset.borderColor"
              fill-opacity="0"
              class="point-hit-area"
            />
            <circle
              :cx="point.x"
              :cy="point.y"
              :r="hoveredPoint?.dsIdx === dsIdx && hoveredPoint?.pointIdx === index ? 4 : 2.5"
              :fill="dataset.borderColor"
              class="data-point"
            />
          </g>
        </template>
      </svg>

      <div class="chart-labels">
        <span v-for="(label, index) in chartData.labels" :key="index">{{ label }}</span>
      </div>

      <div v-if="widget.config?.showLegend !== false" class="chart-legend">
        <div v-for="(dataset, index) in chartData.datasets" :key="index" class="legend-item">
          <span class="legend-color" :style="{ backgroundColor: dataset.borderColor }"></span>
          <span>{{ dataset.label }}</span>
        </div>
      </div>

      <div
        v-if="tooltipData && widget.config?.showTooltip !== false"
        class="chart-tooltip"
        :style="{ left: tooltipPosition.x + 'px', top: tooltipPosition.y + 'px' }"
      >
        <div class="tooltip-series">{{ tooltipData.series }}</div>
        <div class="tooltip-label">{{ tooltipData.label }}</div>
        <div class="tooltip-value">{{ tooltipData.value }}</div>
      </div>
    </div>
  </WidgetBase>
</template>

<style scoped>
.line-chart-container {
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

.chart-path {
  animation: drawLine 1.5s ease forwards;
}

.chart-area {
  animation: fadeIn 1s ease forwards;
  animation-delay: 0.5s;
  opacity: 0;
}

.data-point {
  animation: popIn 0.3s ease forwards;
  opacity: 0;
}

.data-point:nth-child(10) {
  animation-delay: 0.1s;
}
.data-point:nth-child(12) {
  animation-delay: 0.2s;
}
.data-point:nth-child(14) {
  animation-delay: 0.3s;
}
.data-point:nth-child(16) {
  animation-delay: 0.4s;
}
.data-point:nth-child(18) {
  animation-delay: 0.5s;
}
.data-point:nth-child(20) {
  animation-delay: 0.6s;
}
.data-point:nth-child(22) {
  animation-delay: 0.7s;
}
.data-point:nth-child(24) {
  animation-delay: 0.8s;
}
.data-point:nth-child(26) {
  animation-delay: 0.9s;
}
.data-point:nth-child(28) {
  animation-delay: 1s;
}
.data-point:nth-child(30) {
  animation-delay: 1.1s;
}
.data-point:nth-child(32) {
  animation-delay: 1.2s;
}

@keyframes drawLine {
  from {
    stroke-dashoffset: 500;
  }
  to {
    stroke-dashoffset: 0;
  }
}

@keyframes fadeIn {
  from {
    opacity: 0;
  }
  to {
    opacity: 1;
  }
}

@keyframes popIn {
  from {
    opacity: 0;
    transform: scale(0);
  }
  to {
    opacity: 1;
    transform: scale(1);
  }
}

.chart-labels {
  display: flex;
  justify-content: space-between;
  margin: 4px 0;
  padding: 0 4px;
}

.chart-labels span {
  font-size: 8px;
  color: rgba(255, 255, 255, 0.6);
  flex: 1;
  text-align: center;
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

.point-group {
  cursor: pointer;
}

.point-hit-area {
  cursor: pointer;
}

.data-point {
  transition: r 0.2s ease;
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

.tooltip-series {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.5);
  margin-bottom: 4px;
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
