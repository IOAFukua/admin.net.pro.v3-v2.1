<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { WidgetConfig, WidgetType, ChartDataConfig } from '/@/types/widgets';
import WidgetBase from './WidgetBase.vue';

const hoveredSlice = ref<number | null>(null);
const tooltipPosition = ref({ x: 0, y: 0 });
const tooltipData = ref<{ label: string; value: number; percentage: string } | null>(null);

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
  labels: ['产品A', '产品B', '产品C', '产品D', '产品E', '产品F'],
  datasets: [
    {
      data: [300, 500, 200, 100, 100, 600],
      backgroundColor: [
        'rgba(10, 132, 255, 0.8)',
        'rgba(0, 204, 85, 0.8)',
        'rgba(255, 193, 7, 0.8)',
        'rgba(255, 87, 34, 0.8)',
        'rgba(255, 166, 0, 0.8)',
        'rgba(255, 128, 0, 0.8)',
      ],
      borderColor: [
        'rgba(10, 132, 255, 1)',
        'rgba(0, 204, 85, 1)',
        'rgba(255, 193, 7, 1)',
        'rgba(255, 87, 34, 1)',
        'rgba(255, 166, 0, 1)',
        'rgba(255, 128, 0, 1)',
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
        const data = getNestedValue(result, config.dataField);

        if (Array.isArray(labels) && Array.isArray(data)) {
          const colors = [
            'rgba(10, 132, 255, 0.8)',
            'rgba(0, 204, 85, 0.8)',
            'rgba(255, 193, 7, 0.8)',
            'rgba(255, 87, 34, 0.8)',
            'rgba(255, 166, 0, 0.8)',
            'rgba(255, 128, 0, 0.8)',
          ];
          apiChartData.value = {
            labels,
            datasets: [
              {
                data,
                backgroundColor: data.map((_, i: number) => colors[i % colors.length]),
                borderColor: data.map((_, i: number) => colors[i % colors.length].replace('0.8', '1')),
                borderWidth: 0,
              },
            ],
          };
        }
      } else if (result.labels && result.data) {
        apiChartData.value = {
          labels: result.labels,
          datasets: [{ data: result.data, backgroundColor: [], borderColor: [], borderWidth: 0 }],
        };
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
  if (config && config.labels && config.data) {
    const colors = [
      'rgba(10, 132, 255, 0.8)',
      'rgba(0, 204, 85, 0.8)',
      'rgba(255, 193, 7, 0.8)',
      'rgba(255, 87, 34, 0.8)',
      'rgba(255, 166, 0, 0.8)',
      'rgba(255, 128, 0, 0.8)',
    ];
    return {
      labels: config.labels,
      datasets: [
        {
          data: config.data,
          backgroundColor: config.data.map((_, i: number) => colors[i % colors.length]),
          borderColor: config.data.map((_, i: number) => colors[i % colors.length].replace('0.8', '1')),
          borderWidth: 0,
        },
      ],
    };
  }

  if (props.widget.config?.chartData) {
    return props.widget.config.chartData;
  }

  return defaultChartData;
});

const total = computed(() => {
  return chartData.value.datasets[0].data.reduce((sum, val) => sum + val, 0);
});

const slices = computed(() => {
  const data = chartData.value.datasets[0].data;
  const colors = chartData.value.datasets[0].backgroundColor;
  let currentAngle = 0;

  return data.map((value, index) => {
    const percentage = (value / total.value) * 100;
    const angle = (percentage / 100) * 360;
    const startAngle = currentAngle;
    currentAngle += angle;

    return {
      label: chartData.value.labels[index],
      value,
      percentage,
      startAngle,
      endAngle: currentAngle - 0.5,
      color: colors[index],
      delay: index * 0.15,
    };
  });
});

const highlightedIndex = ref(0);
let highlightInterval: number | null = null;

function startHighlightAnimation() {
  highlightInterval = setInterval(() => {
    highlightedIndex.value = (highlightedIndex.value + 1) % slices.value.length;
  }, 2000);
}

let refreshInterval: number | null = null;

const refreshData = () => {
  const updates: Partial<WidgetConfig> = {
    config: {
      ...props.widget.config,
      chartData: {
        ...chartData.value,
        datasets: chartData.value.datasets.map((ds) => ({
          ...ds,
          data: ds.data.map((v) => Math.max(0, v + Math.floor(Math.random() * 100 - 50))),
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
  startHighlightAnimation();
  if (props.widget.config?.refreshInterval) {
    refreshInterval = window.setInterval(refreshData, props.widget.config?.refreshInterval);
  }
});

onUnmounted(() => {
  if (highlightInterval) {
    clearInterval(highlightInterval);
  }
  if (refreshInterval) {
    clearInterval(refreshInterval);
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

const handleSliceHover = (index: number, event: MouseEvent) => {
  hoveredSlice.value = index;
  const slice = slices.value[index];
  tooltipData.value = {
    label: slice.label,
    value: slice.value,
    percentage: `${Math.round(slice.percentage)}%`,
  };
  handleSliceMove(event);
};

const handleSliceMove = (event: MouseEvent) => {
  const rect = (event.currentTarget as HTMLElement).closest('.pie-chart-container')?.getBoundingClientRect();
  if (rect) {
    tooltipPosition.value = {
      x: event.clientX - rect.left - 50,
      y: event.clientY - rect.top - 55,
    };
  }
};

const handleSliceLeave = () => {
  hoveredSlice.value = null;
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
    <div class="pie-chart-container">
      <svg class="chart-svg" viewBox="0 0 100 100">
        <defs>
          <filter id="pieShadow" x="-20%" y="-20%" width="140%" height="140%">
            <feDropShadow dx="0" dy="1" stdDeviation="1" flood-opacity="0.3" />
          </filter>
        </defs>

        <g class="pie-slices" filter="url(#pieShadow)">
          <g
            v-for="(slice, index) in slices"
            :key="index"
            class="pie-slice-group"
            @mouseenter="handleSliceHover(index, $event)"
            @mousemove="handleSliceMove($event)"
            @mouseleave="handleSliceLeave"
          >
            <path
              :d="describeArc(50, 50, 35, slice.startAngle, slice.endAngle - 0.5)"
              :fill="slice.color"
              class="pie-slice"
              :class="{ 'pie-slice-highlighted': hoveredSlice === index }"
            >
              <animate attributeName="opacity" from="0" to="1" dur="0.5s" :begin="`${slice.delay}s`" fill="freeze" />
            </path>
          </g>
        </g>

        <circle cx="50" cy="50" r="20" fill="rgba(45, 45, 47, 0.9)" />
        <text x="50" y="53" fill="rgba(255,255,255,0.9)" font-size="8" text-anchor="middle" font-weight="600">
          {{ Math.round(slices[hoveredSlice ?? highlightedIndex]?.percentage || 0) }}%
        </text>
      </svg>

      <div
        v-if="tooltipData && widget.config?.showTooltip !== false"
        class="chart-tooltip"
        :style="{ left: tooltipPosition.x + 'px', top: tooltipPosition.y + 'px' }"
      >
        <div class="tooltip-label">{{ tooltipData.label }}</div>
        <div class="tooltip-value">{{ tooltipData.value }}</div>
        <div class="tooltip-percentage">{{ tooltipData.percentage }}</div>
      </div>

      <div v-if="widget.config?.showLegend !== false" class="chart-legend">
        <div
          v-for="(slice, index) in slices"
          :key="index"
          class="legend-item"
          :class="{ 'legend-item-highlighted': index === highlightedIndex }"
        >
          <span class="legend-color" :style="{ backgroundColor: slice.color }"></span>
          <span class="legend-label">{{ slice.label }}</span>
        </div>
      </div>
    </div>
  </WidgetBase>
</template>

<script lang="ts">
function polarToCartesian(centerX: number, centerY: number, radius: number, angleInDegrees: number) {
  const angleInRadians = ((angleInDegrees - 90) * Math.PI) / 180;
  return {
    x: centerX + radius * Math.cos(angleInRadians),
    y: centerY + radius * Math.sin(angleInRadians),
  };
}

function describeArc(x: number, y: number, radius: number, startAngle: number, endAngle: number) {
  const start = polarToCartesian(x, y, radius, endAngle);
  const end = polarToCartesian(x, y, radius, startAngle);
  const largeArcFlag = endAngle - startAngle <= 180 ? '0' : '1';

  return ['M', x, y, 'L', start.x, start.y, 'A', radius, radius, 0, largeArcFlag, 0, end.x, end.y, 'Z'].join(' ');
}
</script>

<style scoped>
.pie-chart-container {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 4px;
  box-sizing: border-box;
}

.chart-svg {
  width: 80%;
  max-width: 200px;
  aspect-ratio: 1;
}

.pie-slice {
  opacity: 0;
  filter: drop-shadow(0 2px 4px rgba(0, 0, 0, 0.3));
  transition: transform 0.2s ease;
}

.pie-slice:hover {
  transform: scale(1.02);
  transform-origin: center;
}

.pie-slice-highlighted {
  transform: scale(1.05);
  transform-origin: center;
  filter: drop-shadow(0 4px 8px rgba(255, 255, 255, 0.3));
  transition:
    transform 0.5s ease,
    filter 0.5s ease;
}

.legend-item-highlighted {
  font-weight: 600;
  color: rgba(255, 255, 255, 1);
  transition: all 0.5s ease;
}

.legend-item-highlighted .legend-color {
  box-shadow: 0 0 6px rgba(255, 255, 255, 0.8);
  transition: all 0.5s ease;
}

.chart-legend {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 3px;
  margin-top: 6px;
  width: 100%;
}

.legend-item {
  display: flex;
  align-items: center;
  gap: 3px;
  font-size: 8px;
  color: rgba(255, 255, 255, 0.7);
}

.legend-color {
  width: 8px;
  height: 8px;
  border-radius: 2px;
  flex-shrink: 0;
}

.legend-label {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.pie-slice-group {
  cursor: pointer;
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
  margin-bottom: 4px;
}

.tooltip-percentage {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.5);
}
</style>
