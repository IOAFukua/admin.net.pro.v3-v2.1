<script setup lang="ts">
import { ref, onMounted, onUnmounted, watch } from 'vue';
import { useAppMenu } from '/@/composables/useAppMenu';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { useOsWidgetsStore } from '/@/stores/os.widgets';
import type {
  WidgetConfig,
  ChartDataConfig,
  ChartDatasetConfig,
  WeatherDataConfig,
  WeatherForecastConfig,
} from '/@/types/widgets';
import { WidgetType } from '/@/types/widgets';

const windowsStore = useOsWindowsStore();
const widgetsStore = useOsWidgetsStore();

const props = defineProps<{
  widget: WidgetConfig;
}>();

const emit = defineEmits<{
  (e: 'close'): void;
}>();

const localWidget = ref<WidgetConfig>({ ...props.widget });
const isModified = ref(false);
const activeTab = ref('general');

const availableIcons = [
  '📊',
  '🏭',
  '🔬',
  '⚡',
  '📦',
  '📥',
  '✅',
  '⏳',
  '📈',
  '📉',
  '🏷️',
  '🎯',
  '💎',
  '🔔',
  '📌',
  '🌤️',
  '☀️',
  '⛅',
  '🌧️',
  '🌥️',
];

const actionPresets = [
  { label: '新建物料', icon: '📦', action: 'material-new' },
  { label: '库存入库', icon: '📥', action: 'stock-in' },
  { label: '检验登记', icon: '🔬', action: 'inspect' },
  { label: '生产记录', icon: '🏭', action: 'production' },
  { label: '质量检查', icon: '✅', action: 'quality-check' },
  { label: '待办事项', icon: '⏳', action: 'todo-list' },
  { label: '数据分析', icon: '📈', action: 'data-analysis' },
  { label: '快速笔记', icon: '📌', action: 'quick-note' },
];

const weatherIcons = ['☀️', '⛅', '🌤️', '🌥️', '☁️', '🌧️', '⛈️', '🌨️', '❄️', '🌈', '🌤️', '💨'];

const defaultLineChartData: ChartDataConfig = {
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

const defaultBarChartData: ChartDataConfig = {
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

const defaultPieChartData: ChartDataConfig = {
  labels: ['类别A', '类别B', '类别C', '类别D', '类别E'],
  datasets: [
    {
      data: [300, 500, 200, 100, 400],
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

const defaultWeatherData: WeatherDataConfig = {
  location: '北京',
  temperature: 22,
  condition: '晴朗',
  humidity: 45,
  windSpeed: 12,
  forecast: [
    { day: '今天', temp: 22, icon: '☀️' },
    { day: '明天', temp: 24, icon: '⛅' },
    { day: '后天', temp: 20, icon: '🌧️' },
    { day: '周四', temp: 18, icon: '🌥️' },
  ],
};

watch(
  localWidget,
  () => {
    isModified.value = true;
  },
  { deep: true }
);

watch(
  () => props.widget,
  (newVal) => {
    localWidget.value = { ...newVal };
    isModified.value = false;
  },
  { deep: true }
);

const menus = [
  {
    id: 'widget-config',
    label: '挂件配置',
    items: [
      { label: '关于挂件配置', shortcut: '' },
      { type: 'separator' },
      { label: '保存', shortcut: '⌘S', action: 'save' },
      { label: '重置', shortcut: '⌘R', action: 'reset' },
      { type: 'separator' },
      { label: '退出', shortcut: '⌘Q', action: 'close-window' },
    ],
  },
  {
    id: 'file',
    label: '文件',
    items: [
      { label: '保存', shortcut: '⌘S', action: 'save' },
      { label: '重置', shortcut: '⌘R', action: 'reset' },
      { type: 'separator' },
      { label: '关闭', shortcut: '⌘W', action: 'close-window' },
    ],
  },
];

useAppMenu(menus);

const save = () => {
  widgetsStore.updateWidget(props.widget.id, localWidget.value);
  isModified.value = false;
};

const reset = () => {
  localWidget.value = { ...props.widget };
  isModified.value = false;
};

const close = () => {
  if (isModified.value) {
    if (confirm('配置已修改，是否保存？')) {
      save();
    }
  }
  emit('close');
};

const addAction = () => {
  if (!localWidget.value.config?.actions) {
    localWidget.value.config = { ...localWidget.value.config, actions: [] };
  }
  localWidget.value.config!.actions!.push({ label: '', icon: '⚡', action: '' });
};

const removeAction = (index: number) => {
  if (localWidget.value.config?.actions) {
    localWidget.value.config.actions!.splice(index, 1);
  }
};

const selectPresetAction = (index: number, preset: any) => {
  if (localWidget.value.config?.actions?.[index]) {
    localWidget.value.config.actions[index] = { ...preset };
  }
};

const addDataItem = () => {
  if (!localWidget.value.config?.dataItems) {
    localWidget.value.config = { ...localWidget.value.config, dataItems: [] };
  }
  localWidget.value.config!.dataItems!.push({
    id: `data-${Date.now()}`,
    label: '新指标',
    value: 0,
    unit: '',
    trend: 'stable',
    trendValue: 0,
    icon: '📊',
    color: 'info',
  });
};

const removeDataItem = (index: number) => {
  if (localWidget.value.config?.dataItems) {
    localWidget.value.config.dataItems!.splice(index, 1);
  }
};

const getChartData = (): ChartDataConfig => {
  if (!localWidget.value.config?.chartData) {
    const defaultData =
      localWidget.value.type === WidgetType.PIE_CHART
        ? defaultPieChartData
        : localWidget.value.type === WidgetType.BAR_CHART
          ? defaultBarChartData
          : defaultLineChartData;
    localWidget.value.config = { ...localWidget.value.config, chartData: { ...defaultData } };
  }
  return localWidget.value.config.chartData as ChartDataConfig;
};

const updateChartLabel = (index: number, newLabel: string) => {
  const chartData = getChartData();
  chartData.labels[index] = newLabel;
};

const updateChartValue = (datasetIndex: number, valueIndex: number, newValue: number) => {
  const chartData = getChartData();
  if (chartData.datasets[datasetIndex]) {
    chartData.datasets[datasetIndex].data[valueIndex] = newValue;
  }
};

const addChartLabel = () => {
  const chartData = getChartData();
  chartData.labels.push(`标签${chartData.labels.length + 1}`);
  chartData.datasets.forEach((ds) => {
    ds.data.push(Math.floor(Math.random() * 500));
  });
};

const removeChartLabel = (index: number) => {
  const chartData = getChartData();
  chartData.labels.splice(index, 1);
  chartData.datasets.forEach((ds) => {
    ds.data.splice(index, 1);
  });
};

const addDataset = () => {
  const chartData = getChartData();
  const colors = [
    { border: '#ff6b6b', bg: 'rgba(255, 107, 107, 0.2)' },
    { border: '#ffd93d', bg: 'rgba(255, 217, 61, 0.2)' },
    { border: '#6bcb77', bg: 'rgba(107, 203, 119, 0.2)' },
    { border: '#4d96ff', bg: 'rgba(77, 150, 255, 0.2)' },
    { border: '#9b59b6', bg: 'rgba(155, 89, 182, 0.2)' },
  ];
  const colorIndex = chartData.datasets.length % colors.length;
  chartData.datasets.push({
    label: `数据集${chartData.datasets.length + 1}`,
    data: chartData.labels.map(() => Math.floor(Math.random() * 500)),
    borderColor: colors[colorIndex].border,
    backgroundColor: colors[colorIndex].bg,
    tension: 0.4,
    fill: true,
  });
};

const removeDataset = (index: number) => {
  const chartData = getChartData();
  if (chartData.datasets.length > 1) {
    chartData.datasets.splice(index, 1);
  }
};

const updateDatasetLabel = (index: number, newLabel: string) => {
  const chartData = getChartData();
  if (chartData.datasets[index]) {
    chartData.datasets[index].label = newLabel;
  }
};

const getWeatherData = (): WeatherDataConfig => {
  if (!localWidget.value.config?.weatherData) {
    localWidget.value.config = { ...localWidget.value.config, weatherData: { ...defaultWeatherData } };
  }
  return localWidget.value.config.weatherData as WeatherDataConfig;
};

const updateForecastDay = (index: number, field: 'day' | 'temp' | 'icon', value: string | number) => {
  const weatherData = getWeatherData();
  if (weatherData.forecast[index]) {
    (weatherData.forecast[index] as any)[field] = value;
  }
};

const handleAppAction = (event: any) => {
  if (event.detail.action === 'save') {
    save();
  } else if (event.detail.action === 'reset') {
    reset();
  } else if (event.detail.action === 'close-window') {
    close();
  }
};

window.addEventListener('app.action', handleAppAction);

onUnmounted(() => {
  window.removeEventListener('app.action', handleAppAction);
});
</script>

<template>
  <div class="widget-config-dialog">
    <!-- Tab Navigation -->
    <div class="tab-nav">
      <button class="tab-btn" :class="{ active: activeTab === 'general' }" @click="activeTab = 'general'">
        基本设置
      </button>
      <button class="tab-btn" :class="{ active: activeTab === 'content' }" @click="activeTab = 'content'">
        内容设置
      </button>
    </div>

    <!-- General Settings -->
    <div v-show="activeTab === 'general'" class="config-section">
      <div class="config-item">
        <label>标题</label>
        <input type="text" v-model="localWidget.title" class="input-field" />
      </div>
      <div class="config-item">
        <label>图标</label>
        <div class="icon-picker">
          <button
            v-for="icon in availableIcons"
            :key="icon"
            class="icon-option"
            :class="{ active: localWidget.icon === icon }"
            @click="localWidget.icon = icon"
          >
            {{ icon }}
          </button>
        </div>
      </div>
      <div class="config-item">
        <label>位置和尺寸</label>
        <div class="position-controls">
          <div class="control-group">
            <span class="control-label">X</span>
            <input type="number" v-model.number="localWidget.x" class="input-number" />
          </div>
          <div class="control-group">
            <span class="control-label">Y</span>
            <input type="number" v-model.number="localWidget.y" class="input-number" />
          </div>
          <div class="control-group">
            <span class="control-label">宽度</span>
            <input type="number" v-model.number="localWidget.width" class="input-number" min="200" max="800" />
          </div>
          <div class="control-group">
            <span class="control-label">高度</span>
            <input type="number" v-model.number="localWidget.height" class="input-number" min="100" max="600" />
          </div>
        </div>
      </div>
      <div class="config-item config-item-row">
        <label>启用此挂件</label>
        <label class="toggle-switch">
          <input type="checkbox" v-model="localWidget.isEnabled" />
          <span class="toggle-track">
            <span class="toggle-thumb"></span>
          </span>
        </label>
      </div>
      <div class="config-item config-item-row">
        <label>隐藏标题</label>
        <label class="toggle-switch">
          <input type="checkbox" v-model="localWidget.hideTitle" />
          <span class="toggle-track">
            <span class="toggle-thumb"></span>
          </span>
        </label>
      </div>
    </div>

    <!-- Content Settings -->
    <div v-show="activeTab === 'content'" class="config-section">
      <!-- Statistics Widget Content -->
      <template v-if="localWidget.type === WidgetType.STATISTICS">
        <div class="config-item">
          <label>显示模式</label>
          <el-select v-model="localWidget.config.displayMode" class="select-field">
            <el-option label="网格布局" value="grid" />
            <el-option label="列表布局" value="list" />
            <el-option label="卡片布局" value="card" />
          </el-select>
        </div>
        <div class="config-item">
          <label>自动刷新间隔 (毫秒，0 为关闭)</label>
          <input
            type="number"
            v-model.number="localWidget.refreshInterval"
            class="input-number"
            min="0"
            max="300000"
            step="5000"
          />
        </div>
        <div class="config-item">
          <label>数据来源</label>
          <el-select v-model="localWidget.config.dataSource" class="select-field">
            <el-option label="模拟数据" value="mock" />
            <el-option label="API接口" value="api" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>API接口地址</label>
          <input type="text" v-model="localWidget.config.apiUrl" class="input-field" placeholder="https://..." />
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求方式</label>
          <el-select v-model="localWidget.config.apiMethod" class="select-field">
            <el-option label="GET" value="GET" />
            <el-option label="POST" value="POST" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求头（JSON格式）</label>
          <textarea
            v-model="localWidget.config.apiHeaders"
            class="input-field"
            placeholder='{"Authorization": "Bearer token"}'
            rows="2"
          ></textarea>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求参数（JSON格式）</label>
          <textarea
            v-model="localWidget.config.apiParams"
            class="input-field"
            placeholder='{"key": "value"}'
            rows="2"
          ></textarea>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>数据过滤（JSON格式）</label>
          <textarea
            v-model="localWidget.config.apiFilter"
            class="input-field"
            placeholder='{"status": "active"}'
            rows="2"
          ></textarea>
        </div>
        <div class="config-item">
          <label>数据配置（JSON格式）</label>
          <textarea
            v-model="localWidget.config.dataConfig"
            class="input-field"
            placeholder='使用API时：&#10;{&#10;  "dataField": "data.list",&#10;  "labelField": "name",&#10;  "valueField": "count",&#10;  "iconField": "icon"&#10;}&#10;&#10;模拟数据：&#10;{&#10;  "items": [&#10;    {"label": "入库量", "value": 120, "icon": "📦", "color": "primary"},&#10;    {"label": "出库量", "value": 80, "icon": "📤", "color": "success"}&#10;  ]&#10;}'
            rows="8"
          ></textarea>
        </div>
      </template>

      <!-- Quick Actions Widget Content -->
      <template v-if="localWidget.type === WidgetType.QUICK_ACTIONS">
        <div class="config-item">
          <div class="section-header">
            <label>自定义操作按钮</label>
            <button class="btn btn-primary btn-sm" @click="addAction">+ 添加</button>
          </div>
          <div v-if="localWidget.config?.actions?.length" class="actions-list">
            <div v-for="(action, index) in localWidget.config.actions" :key="index" class="action-editor">
              <div class="action-item-row">
                <el-select v-model="action.icon" class="select-field input-sm">
                  <el-option v-for="icon in availableIcons" :key="icon" :label="icon" :value="icon" />
                </el-select>
                <input type="text" v-model="action.label" class="input-field input-sm" placeholder="按钮名称" />
                <input type="text" v-model="action.action" class="input-field input-sm" placeholder="操作标识" />
                <button class="btn btn-danger btn-sm" @click="removeAction(index)">×</button>
              </div>
              <div class="preset-selector">
                <span class="preset-label">快速选择:</span>
                <button
                  v-for="preset in actionPresets"
                  :key="preset.action"
                  class="preset-option"
                  @click="selectPresetAction(index, preset)"
                >
                  {{ preset.icon }} {{ preset.label }}
                </button>
              </div>
            </div>
          </div>
        </div>
      </template>

      <!-- Line Chart Widget Content -->
      <template v-if="localWidget.type === WidgetType.LINE_CHART">
        <div class="config-item config-item-row">
          <label>显示图例</label>
          <label class="toggle-switch">
            <input type="checkbox" v-model="localWidget.config.showLegend" />
            <span class="toggle-track">
              <span class="toggle-thumb"></span>
            </span>
          </label>
        </div>
        <div class="config-item config-item-row">
          <label>显示工具提示</label>
          <label class="toggle-switch">
            <input type="checkbox" v-model="localWidget.config.showTooltip" />
            <span class="toggle-track">
              <span class="toggle-thumb"></span>
            </span>
          </label>
        </div>
        <div class="config-item">
          <label>自动刷新间隔 (毫秒，0 为关闭)</label>
          <input
            type="number"
            v-model.number="localWidget.refreshInterval"
            class="input-number"
            min="0"
            max="300000"
            step="5000"
          />
        </div>
        <div class="config-item">
          <label>数据来源</label>
          <el-select v-model="localWidget.config.dataSource" class="select-field">
            <el-option label="模拟数据" value="mock" />
            <el-option label="API接口" value="api" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>API接口地址</label>
          <input type="text" v-model="localWidget.config.apiUrl" class="input-field" placeholder="https://..." />
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求方式</label>
          <el-select v-model="localWidget.config.apiMethod" class="select-field">
            <el-option label="GET" value="GET" />
            <el-option label="POST" value="POST" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求参数（JSON格式）</label>
          <textarea
            v-model="localWidget.config.apiParams"
            class="input-field"
            placeholder='{"key": "value"}'
            rows="2"
          ></textarea>
        </div>
        <div class="config-item">
          <label>数据配置（JSON格式）</label>
          <textarea
            v-model="localWidget.config.dataConfig"
            class="input-field"
            placeholder='使用API时：&#10;{&#10;  "labelsField": "data.labels",&#10;  "datasetsField": "data.datasets"&#10;}&#10;&#10;模拟数据：&#10;{&#10;  "labels": ["周一", "周二", "周三"],&#10;  "datasets": [&#10;    {"label": "产量", "color": "#007aff", "data": [120, 150, 130]}&#10;  ]&#10;}'
            rows="8"
          ></textarea>
        </div>
      </template>

      <!-- Bar Chart Widget Content -->
      <template v-if="localWidget.type === WidgetType.BAR_CHART">
        <div class="config-item config-item-row">
          <label>显示图例</label>
          <label class="toggle-switch">
            <input type="checkbox" v-model="localWidget.config.showLegend" />
            <span class="toggle-track">
              <span class="toggle-thumb"></span>
            </span>
          </label>
        </div>
        <div class="config-item config-item-row">
          <label>显示工具提示</label>
          <label class="toggle-switch">
            <input type="checkbox" v-model="localWidget.config.showTooltip" />
            <span class="toggle-track">
              <span class="toggle-thumb"></span>
            </span>
          </label>
        </div>
        <div class="config-item">
          <label>自动刷新间隔 (毫秒，0 为关闭)</label>
          <input
            type="number"
            v-model.number="localWidget.refreshInterval"
            class="input-number"
            min="0"
            max="300000"
            step="5000"
          />
        </div>
        <div class="config-item">
          <label>数据来源</label>
          <el-select v-model="localWidget.config.dataSource" class="select-field">
            <el-option label="模拟数据" value="mock" />
            <el-option label="API接口" value="api" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>API接口地址</label>
          <input type="text" v-model="localWidget.config.apiUrl" class="input-field" placeholder="https://..." />
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求方式</label>
          <el-select v-model="localWidget.config.apiMethod" class="select-field">
            <el-option label="GET" value="GET" />
            <el-option label="POST" value="POST" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求参数（JSON格式）</label>
          <textarea
            v-model="localWidget.config.apiParams"
            class="input-field"
            placeholder='{"key": "value"}'
            rows="2"
          ></textarea>
        </div>
        <div class="config-item">
          <label>数据配置（JSON格式）</label>
          <textarea
            v-model="localWidget.config.dataConfig"
            class="input-field"
            placeholder='使用API时：&#10;{&#10;  "labelsField": "data.labels",&#10;  "datasetsField": "data.datasets"&#10;}&#10;&#10;模拟数据：&#10;{&#10;  "labels": ["产品A", "产品B", "产品C"],&#10;  "datasets": [&#10;    {"label": "销量", "color": "#34c759", "data": [200, 180, 150]}&#10;  ]&#10;}'
            rows="8"
          ></textarea>
        </div>
      </template>

      <!-- Pie Chart Widget Content -->
      <template v-if="localWidget.type === WidgetType.PIE_CHART">
        <div class="config-item config-item-row">
          <label>显示图例</label>
          <label class="toggle-switch">
            <input type="checkbox" v-model="localWidget.config.showLegend" />
            <span class="toggle-track">
              <span class="toggle-thumb"></span>
            </span>
          </label>
        </div>
        <div class="config-item config-item-row">
          <label>显示工具提示</label>
          <label class="toggle-switch">
            <input type="checkbox" v-model="localWidget.config.showTooltip" />
            <span class="toggle-track">
              <span class="toggle-thumb"></span>
            </span>
          </label>
        </div>
        <div class="config-item">
          <label>自动刷新间隔 (毫秒，0 为关闭)</label>
          <input
            type="number"
            v-model.number="localWidget.refreshInterval"
            class="input-number"
            min="0"
            max="300000"
            step="5000"
          />
        </div>
        <div class="config-item">
          <label>数据来源</label>
          <el-select v-model="localWidget.config.dataSource" class="select-field">
            <el-option label="模拟数据" value="mock" />
            <el-option label="API接口" value="api" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>API接口地址</label>
          <input type="text" v-model="localWidget.config.apiUrl" class="input-field" placeholder="https://..." />
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求方式</label>
          <el-select v-model="localWidget.config.apiMethod" class="select-field">
            <el-option label="GET" value="GET" />
            <el-option label="POST" value="POST" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求参数（JSON格式）</label>
          <textarea
            v-model="localWidget.config.apiParams"
            class="input-field"
            placeholder='{"key": "value"}'
            rows="2"
          ></textarea>
        </div>
        <div class="config-item">
          <label>数据配置（JSON格式）</label>
          <textarea
            v-model="localWidget.config.dataConfig"
            class="input-field"
            placeholder='使用API时：&#10;{&#10;  "labelsField": "data.labels",&#10;  "dataField": "data.values"&#10;}&#10;&#10;模拟数据：&#10;{&#10;  "labels": ["分类A", "分类B", "分类C"],&#10;  "data": [30, 40, 30]&#10;}'
            rows="8"
          ></textarea>
        </div>
      </template>

      <!-- Weather Widget Content -->
      <template v-if="localWidget.type === WidgetType.WEATHER">
        <div class="config-item">
          <label>城市</label>
          <input type="text" v-model="localWidget.config.location" class="input-field" />
        </div>
        <div class="config-item config-item-row">
          <label>显示天气预报</label>
          <label class="toggle-switch">
            <input type="checkbox" v-model="localWidget.config.showForecast" />
            <span class="toggle-track">
              <span class="toggle-thumb"></span>
            </span>
          </label>
        </div>
        <div class="config-item">
          <label>数据来源</label>
          <el-select v-model="localWidget.config.dataSource" class="select-field">
            <el-option label="模拟数据" value="mock" />
            <el-option label="API接口" value="api" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>API接口地址</label>
          <input type="text" v-model="localWidget.config.apiUrl" class="input-field" placeholder="https://..." />
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求方式</label>
          <el-select v-model="localWidget.config.apiMethod" class="select-field">
            <el-option label="GET" value="GET" />
            <el-option label="POST" value="POST" />
          </el-select>
        </div>
        <div v-if="localWidget.config.dataSource === 'api'" class="config-item">
          <label>请求参数（JSON格式）</label>
          <textarea
            v-model="localWidget.config.apiParams"
            class="input-field"
            placeholder='{"city": "Beijing"}'
            rows="2"
          ></textarea>
        </div>
        <div class="config-item">
          <label>数据配置（JSON格式）</label>
          <textarea
            v-model="localWidget.config.dataConfig"
            class="input-field"
            placeholder='使用API时：&#10;{&#10;  "tempField": "data.temp",&#10;  "conditionField": "data.weather",&#10;  "humidityField": "data.humidity",&#10;  "windField": "data.windSpeed"&#10;}&#10;&#10;模拟数据：&#10;{&#10;  "temperature": 26,&#10;  "condition": "☀️ 晴天",&#10;  "humidity": 65,&#10;  "windSpeed": 12,&#10;  "forecast": [&#10;    {"day": "明天", "icon": "⛅", "temp": 24},&#10;    {"day": "后天", "icon": "🌧️", "temp": 22}&#10;  ]&#10;}'
            rows="10"
          ></textarea>
        </div>
        <div class="config-item">
          <label>自动刷新间隔 (毫秒，0 为关闭)</label>
          <input
            type="number"
            v-model.number="localWidget.refreshInterval"
            class="input-number"
            min="0"
            max="300000"
            step="5000"
          />
        </div>
      </template>

      <!-- Fallback Info -->
      <div
        v-if="
          localWidget.type !== WidgetType.STATISTICS &&
          localWidget.type !== WidgetType.QUICK_ACTIONS &&
          localWidget.type !== WidgetType.LINE_CHART &&
          localWidget.type !== WidgetType.BAR_CHART &&
          localWidget.type !== WidgetType.PIE_CHART &&
          localWidget.type !== WidgetType.WEATHER
        "
        class="config-item"
      >
        <div class="help-text">此挂件类型不支持自定义内容设置</div>
      </div>
    </div>

    <!-- Action Buttons -->
    <div class="config-actions">
      <button class="btn btn-secondary" @click="reset" :disabled="!isModified">重置</button>
      <button class="btn btn-primary" @click="save" :disabled="!isModified">保存</button>
    </div>
  </div>
</template>

<style scoped>
.widget-config-dialog {
  width: 100%;
  height: 100%;
  padding: 8px;
  overflow: auto;
  background: transparent;
  display: flex;
  flex-direction: column;
}

.tab-nav {
  display: flex;
  gap: 4px;
  margin-bottom: 8px;
  padding-bottom: 6px;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.tab-btn {
  padding: 4px 8px;
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid transparent;
  border-radius: 4px;
  color: rgba(255, 255, 255, 0.7);
  font-size: 11px;
  cursor: pointer;
  transition: all 0.15s ease;
}

.tab-btn:hover {
  background: rgba(255, 255, 255, 0.1);
  color: white;
}

.tab-btn.active {
  background: rgba(10, 132, 255, 0.2);
  border-color: rgba(10, 132, 255, 0.3);
  color: white;
}

.config-section {
  flex: 1;
  overflow-y: auto;
  padding: 8px 0;
}

.config-section h3 {
  font-size: 14px;
  font-weight: 600;
  color: #fff;
  margin-bottom: 8px;
  padding-bottom: 4px;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.config-item {
  margin-bottom: 10px;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.config-item label {
  font-size: 11px;
  font-weight: 500;
  color: rgba(255, 255, 255, 0.8);
  display: flex;
  align-items: center;
  gap: 4px;
}

.section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.input-field,
.input-number {
  width: 100%;
  padding: 5px 7px;
  font-size: 12px;
  color: #fff;
  background: rgba(255, 255, 255, 0.06);
  border: 1px solid rgba(255, 255, 255, 0.15);
  border-radius: 4px;
  outline: none;
  transition: all 0.2s ease;
  font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', 'Segoe UI', Roboto, sans-serif;
}

/* input number 特殊样式 */
.input-number {
  -moz-appearance: textfield;
  appearance: textfield;
}

.input-number::-webkit-outer-spin-button,
.input-number::-webkit-inner-spin-button {
  -webkit-appearance: none;
  margin: 0;
}

/* 为普通原生 select 保留的样式（如果还有使用） */
select.select-field-native {
  cursor: pointer;
  padding-right: 40px;
  background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='rgba(255,255,255,0.5)' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpolyline points='6 9 12 15 18 9'%3E%3C/polyline%3E%3C/svg%3E");
  background-repeat: no-repeat;
  background-position: right 12px center;
  background-size: 14px;
  -webkit-appearance: none;
  -moz-appearance: none;
  appearance: none;
}

/* 聚焦状态 */
.input-field:focus,
.input-number:focus {
  background: rgba(255, 255, 255, 0.1);
  border-color: rgba(10, 132, 255, 0.6);
  box-shadow: 0 0 0 3px rgba(10, 132, 255, 0.2);
}

/* 悬停状态 */
.input-field:hover:not(:focus),
.input-number:hover:not(:focus) {
  background: rgba(255, 255, 255, 0.08);
  border-color: rgba(255, 255, 255, 0.2);
}

/* 占位符颜色 */
.input-field::placeholder,
.input-number::placeholder {
  color: rgba(255, 255, 255, 0.4);
}

.input-sm {
  padding: 3px 5px;
  font-size: 10px;
}

.icon-picker {
  display: flex;
  flex-wrap: wrap;
  gap: 4px;
}

.icon-option {
  width: 24px;
  height: 24px;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 14px;
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 4px;
  cursor: pointer;
  transition: all 0.15s ease;
}

.icon-option:hover {
  background: rgba(255, 255, 255, 0.12);
  transform: scale(1.05);
}

.icon-option.active {
  background: rgba(10, 132, 255, 0.2);
  border-color: rgba(10, 132, 255, 0.4);
}

.position-controls {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 6px;
}

.control-group {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.control-label {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.5);
}

.data-items-list,
.actions-list {
  display: flex;
  flex-direction: column;
  gap: 6px;
  margin-top: 4px;
}

.data-item-editor,
.action-editor {
  background: rgba(255, 255, 255, 0.03);
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 6px;
  padding: 6px;
}

.data-item-row,
.action-item-row {
  display: flex;
  gap: 4px;
  align-items: center;
}

.preset-selector {
  margin-top: 5px;
  display: flex;
  flex-wrap: wrap;
  gap: 3px;
  align-items: center;
}

.preset-label {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.5);
  margin-right: 2px;
}

.preset-option {
  padding: 2px 4px;
  font-size: 10px;
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 3px;
  color: rgba(255, 255, 255, 0.8);
  cursor: pointer;
  transition: all 0.15s ease;
}

.preset-option:hover {
  background: rgba(255, 255, 255, 0.12);
  color: white;
}

.help-text {
  font-size: 11px;
  color: rgba(255, 255, 255, 0.6);
  padding: 6px;
  background: rgba(255, 255, 255, 0.03);
  border-radius: 4px;
  border: 1px solid rgba(255, 255, 255, 0.06);
}

.config-actions {
  display: flex;
  justify-content: flex-end;
  gap: 6px;
  margin-top: 8px;
  padding-top: 8px;
  border-top: 1px solid rgba(255, 255, 255, 0.1);
}

.btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 3px;
  padding: 5px 9px;
  font-size: 12px;
  font-weight: 500;
  border-radius: 4px;
  border: none;
  cursor: pointer;
  transition: all 0.2s ease;
  outline: none;
}

.btn:disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.btn-primary {
  background: rgba(10, 132, 255, 0.9);
  color: white;
  box-shadow: 0 2px 8px rgba(10, 132, 255, 0.3);
}

.btn-primary:hover:not(:disabled) {
  transform: translateY(-1px);
  box-shadow: 0 4px 12px rgba(10, 132, 255, 0.4);
}

.btn-secondary {
  background: rgba(255, 255, 255, 0.1);
  color: #fff;
  border: 1px solid rgba(255, 255, 255, 0.15);
}

.btn-secondary:hover:not(:disabled) {
  background: rgba(255, 255, 255, 0.15);
}

.btn-danger {
  background: rgba(255, 69, 58, 0.2);
  color: #fff;
  border: 1px solid rgba(255, 69, 58, 0.3);
}

.btn-danger:hover:not(:disabled) {
  background: rgba(255, 69, 58, 0.3);
}

.btn-sm {
  padding: 6px 10px;
  font-size: 11px;
}

/* 适配 el-select 的样式 - 与文本框保持一致 */
.select-field {
  all: unset;
  display: inline-block;
  width: 100%;
}

/* 确保 el-select 内部样式正确应用 */
:deep(.select-field .el-input__wrapper),
:deep(.select-field .el-select__wrapper) {
  background-color: var(--os-glass-bg) !important;
  border: 1px solid var(--os-glass-border) !important;
  border-radius: var(--os-radius-sm) !important;
  box-shadow: none !important;
  padding: 5px 7px !important;
  min-height: 28px !important;
  height: auto !important;
  transition: all var(--os-transition-fast) !important;
}

:deep(.select-field:hover .el-input__wrapper),
:deep(.select-field:hover .el-select__wrapper) {
  background-color: var(--os-glass-bg-hover) !important;
  border-color: var(--os-glass-border-light) !important;
}

:deep(.select-field.is-focus .el-input__wrapper),
:deep(.select-field.is-focused .el-select__wrapper) {
  background-color: var(--os-glass-bg) !important;
  border-color: var(--os-accent-blue) !important;
  box-shadow: 0 0 0 3px rgba(10, 132, 255, 0.2) !important;
}

:deep(.select-field .el-input__inner),
:deep(.select-field .el-select__selected-item) {
  color: var(--os-text-primary) !important;
  font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', 'Segoe UI', Roboto, sans-serif !important;
  font-size: 12px !important;
  line-height: 1.4 !important;
  padding: 0 !important;
  height: auto !important;
}

:deep(.select-field .el-input__suffix),
:deep(.select-field .el-select__caret) {
  color: var(--os-text-tertiary) !important;
}

/* 小尺寸下拉框 - 与 input-sm 保持一致 */
:deep(.select-field.input-sm .el-input__wrapper),
:deep(.select-field.input-sm .el-select__wrapper) {
  padding: 3px 5px !important;
  min-height: 24px !important;
}

:deep(.select-field.input-sm .el-input__inner),
:deep(.select-field.input-sm .el-select__selected-item) {
  font-size: 10px !important;
}

:deep(.select-field .el-input__inner::placeholder),
:deep(.select-field .el-select__placeholder) {
  color: var(--os-text-tertiary) !important;
}

/* Chart config styles */
.chart-config-section {
  display: flex;
  flex-direction: column;
  gap: 8px;
  margin-top: 6px;
  padding: 6px;
  background: rgba(255, 255, 255, 0.03);
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 6px;
}

.chart-labels-list {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.chart-label-row {
  display: flex;
  gap: 4px;
  align-items: center;
}

.datasets-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.dataset-editor {
  background: rgba(255, 255, 255, 0.02);
  border: 1px solid rgba(255, 255, 255, 0.06);
  border-radius: 4px;
  padding: 6px;
}

.dataset-header {
  display: flex;
  gap: 4px;
  align-items: center;
  margin-bottom: 4px;
}

.dataset-values {
  display: flex;
  flex-direction: column;
  gap: 3px;
}

.value-item {
  display: flex;
  align-items: center;
  gap: 6px;
}

.value-label {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.6);
  min-width: 40px;
  flex-shrink: 0;
}

/* Pie chart config styles */
.pie-data-list {
  display: flex;
  flex-direction: column;
  gap: 4px;
  margin-top: 6px;
}

.pie-data-item {
  background: rgba(255, 255, 255, 0.02);
  border: 1px solid rgba(255, 255, 255, 0.06);
  border-radius: 4px;
  padding: 4px;
}

.pie-data-row {
  display: flex;
  gap: 6px;
  align-items: center;
}

/* Weather config styles */
.weather-current {
  display: flex;
  gap: 6px;
  align-items: center;
  margin-top: 4px;
}

.weather-details-row {
  display: flex;
  gap: 12px;
  margin-top: 4px;
}

.weather-detail-item {
  display: flex;
  align-items: center;
  gap: 4px;
}

.weather-detail-item .detail-label {
  font-size: 11px;
  color: rgba(255, 255, 255, 0.7);
}

.weather-detail-item .detail-unit {
  font-size: 10px;
  color: rgba(255, 255, 255, 0.5);
}

.forecast-list {
  display: flex;
  flex-direction: column;
  gap: 6px;
  margin-top: 6px;
}

.forecast-item {
  background: rgba(255, 255, 255, 0.02);
  border: 1px solid rgba(255, 255, 255, 0.06);
  border-radius: 4px;
  padding: 6px;
}

.forecast-row {
  display: flex;
  gap: 6px;
  align-items: center;
}

.icon-picker-mini {
  display: flex;
  flex-wrap: wrap;
  gap: 2px;
}

.icon-option-mini {
  width: 20px;
  height: 20px;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 11px;
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: 3px;
  cursor: pointer;
  transition: all 0.15s ease;
}

.icon-option-mini:hover {
  background: rgba(255, 255, 255, 0.1);
  transform: scale(1.1);
}

.icon-option-mini.active {
  background: rgba(10, 132, 255, 0.3);
  border-color: rgba(10, 132, 255, 0.5);
}

.config-item-row {
  display: flex;
  flex-direction: row;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.toggle-switch {
  position: relative;
  display: inline-flex;
  align-items: center;
  cursor: pointer;
}

.toggle-switch input {
  position: absolute;
  opacity: 0;
  width: 0;
  height: 0;
}

.toggle-track {
  width: 40px;
  height: 20px;
  background: rgba(255, 255, 255, 0.15);
  border-radius: 10px;
  position: relative;
  transition: background 0.2s ease;
}

.toggle-switch input:checked + .toggle-track {
  background: rgba(10, 132, 255, 0.8);
}

.toggle-thumb {
  position: absolute;
  width: 16px;
  height: 16px;
  background: white;
  border-radius: 50%;
  top: 2px;
  left: 2px;
  transition: transform 0.2s ease;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.2);
}

.toggle-switch input:checked + .toggle-track .toggle-thumb {
  transform: translateX(20px);
}

.toggle-switch input:focus + .toggle-track {
  box-shadow: 0 0 0 3px rgba(10, 132, 255, 0.3);
}

.return-format-section {
  display: flex;
  flex-direction: column;
  gap: 6px;
  margin-top: 4px;
  padding: 6px;
  background: rgba(255, 255, 255, 0.03);
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 6px;
}

.format-item {
  display: flex;
  align-items: center;
  gap: 8px;
}

.format-label {
  font-size: 11px;
  color: rgba(255, 255, 255, 0.6);
  min-width: 80px;
  flex-shrink: 0;
}
</style>
