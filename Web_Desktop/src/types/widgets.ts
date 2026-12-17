import type { DataModuleConfig } from './common';

// Widget 类型枚举
export enum WidgetType {
  STATISTICS = 'statistics',
  QUICK_ACTIONS = 'quickActions',
  RECENT_ACTIVITY = 'recentActivity',
  LINE_CHART = 'lineChart',
  BAR_CHART = 'barChart',
  PIE_CHART = 'pieChart',
  WEATHER = 'weather',
  CUSTOM = 'custom',
}

// 图表数据集配置
export interface ChartDatasetConfig {
  label: string;
  data: number[];
  borderColor?: string;
  backgroundColor?: string;
  tension?: number;
  fill?: boolean;
}

// 图表数据配置
export interface ChartDataConfig {
  labels: string[];
  datasets: ChartDatasetConfig[];
}

// 饼图数据项配置
export interface PieChartItemConfig {
  label: string;
  value: number;
  color?: string;
}

// 天气预报数据配置
export interface WeatherForecastConfig {
  day: string;
  temp: number;
  icon: string;
}

// 天气数据配置
export interface WeatherDataConfig {
  location: string;
  temperature: number;
  condition: string;
  humidity: number;
  windSpeed: number;
  forecast: WeatherForecastConfig[];
}

// 快捷操作配置
export interface QuickActionConfig {
  label: string;
  icon: string;
  action: string;
}

// 单个 Widget 的配置
export interface WidgetConfig {
  id: string;
  type: WidgetType;
  title: string;
  icon?: string;
  width?: number;
  height?: number;
  x?: number;
  y?: number;
  zIndex?: number;
  isEnabled?: boolean;
  hideTitle?: boolean;
  config?: WidgetSpecificConfig;
}

// Widget 特定配置联合类型
export type WidgetSpecificConfig =
  | StatisticsConfig
  | ChartConfig
  | WeatherConfig
  | QuickActionsConfig
  | Record<string, any>;

// 基础配置（所有挂件共享）
export interface BaseConfig {
  refreshInterval?: number;
}

// 数据来源配置
export interface DataSourceConfig extends BaseConfig {
  dataSource?: 'mock' | 'api';
  apiUrl?: string;
  apiMethod?: 'GET' | 'POST';
  apiHeaders?: string;
  apiParams?: string;
  apiFilter?: string;
  dataConfig?: string;
}

// 统计配置
export interface StatisticsConfig extends DataSourceConfig {
  dataItems?: WidgetData[];
  showTrends?: boolean;
  moduleConfigIds?: string[];
  displayMode?: 'grid' | 'list' | 'card';
  [key: string]: any;
}

// 图表配置
export interface ChartConfig extends DataSourceConfig {
  chartData?: ChartDataConfig;
  showLegend?: boolean;
  showTooltip?: boolean;
  [key: string]: any;
}

// 天气配置
export interface WeatherConfig extends DataSourceConfig {
  location?: string;
  showForecast?: boolean;
  weatherData?: WeatherDataConfig;
  [key: string]: any;
}

// 快捷操作配置
export interface QuickActionsConfig {
  actions?: QuickActionConfig[];
  [key: string]: any;
}

// Widget 数据类型（用于统计展示）
export interface WidgetData {
  id: string;
  label: string;
  value: number | string;
  unit?: string;
  trend?: 'up' | 'down' | 'stable';
  trendValue?: number | string;
  icon?: string;
  color?: 'primary' | 'success' | 'warning' | 'error' | 'info';
}

// Widget 预设配置（默认 Widget 模板）
export const widgetPresets: Record<string, Partial<WidgetConfig>> = {
  materialStats: {
    type: WidgetType.STATISTICS,
    title: '物料统计',
    icon: '📊',
    width: 235,
    height: 155,
    hideTitle: true,
    config: {
      showTrends: true,
      displayMode: 'grid',
      dataSource: 'mock',
      dataConfig: JSON.stringify({
        items: [
          { label: '入库量', value: 120, unit: '件', icon: '📦', color: 'primary', trend: 'up', trendValue: 12 },
          { label: '出库量', value: 80, unit: '件', icon: '📤', color: 'success', trend: 'stable', trendValue: 0 },
          { label: '库存量', value: 520, unit: '件', icon: '📦', color: 'info', trend: 'up', trendValue: 5 },
          { label: '预警数', value: 15, unit: '件', icon: '⚠️', color: 'warning', trend: 'down', trendValue: -3 },
        ],
      }),
    },
  },
  productionStats: {
    type: WidgetType.STATISTICS,
    title: '生产统计',
    icon: '🏭',
    width: 235,
    height: 155,
    hideTitle: true,
    config: {
      showTrends: true,
      displayMode: 'grid',
      dataSource: 'mock',
      dataConfig: JSON.stringify({
        items: [
          { label: '今日产量', value: 245, unit: '件', icon: '🏭', color: 'primary', trend: 'up', trendValue: 8 },
          { label: '良品率', value: 98.5, unit: '%', icon: '✅', color: 'success', trend: 'stable', trendValue: 0.2 },
          { label: '生产中', value: 12, unit: '批', icon: '🔄', color: 'info', trend: 'stable', trendValue: 0 },
          { label: '待检验', value: 8, unit: '批', icon: '🔬', color: 'warning', trend: 'up', trendValue: 2 },
        ],
      }),
    },
  },
  inspectStats: {
    type: WidgetType.STATISTICS,
    title: '检验统计',
    icon: '🔬',
    width: 235,
    height: 155,
    hideTitle: true,
    config: {
      showTrends: true,
      displayMode: 'grid',
      dataSource: 'mock',
      dataConfig: JSON.stringify({
        items: [
          { label: '待检验', value: 24, unit: '批', icon: '📋', color: 'warning', trend: 'down', trendValue: -5 },
          { label: '检验中', value: 8, unit: '批', icon: '🔬', color: 'info', trend: 'stable', trendValue: 0 },
          { label: '合格', value: 156, unit: '批', icon: '✅', color: 'success', trend: 'up', trendValue: 10 },
          { label: '不合格', value: 3, unit: '批', icon: '❌', color: 'error', trend: 'down', trendValue: -2 },
        ],
      }),
    },
  },
  qualityStats: {
    type: WidgetType.STATISTICS,
    title: '质量统计',
    icon: '🏥',
    width: 235,
    height: 155,
    hideTitle: true,
    config: {
      showTrends: true,
      displayMode: 'grid',
      dataSource: 'mock',
      dataConfig: JSON.stringify({
        items: [
          { label: '合格率', value: 98.1, unit: '%', icon: '📊', color: 'success', trend: 'up', trendValue: 0.5 },
          { label: '不良率', value: 1.9, unit: '%', icon: '⚠️', color: 'warning', trend: 'down', trendValue: -0.3 },
          { label: '退货率', value: 0.5, unit: '%', icon: '🔄', color: 'info', trend: 'stable', trendValue: 0 },
          { label: '投诉数', value: 2, unit: '件', icon: '📝', color: 'error', trend: 'down', trendValue: -3 },
        ],
      }),
    },
  },
  quickActions: {
    type: WidgetType.QUICK_ACTIONS,
    title: '快捷操作',
    icon: '⚡',
    width: 125,
    height: 255,
    hideTitle: true,
    config: {
      actions: [
        { label: '新建物料', icon: '📦', action: 'material-new' },
        { label: '库存入库', icon: '📥', action: 'stock-in' },
        { label: '检验登记', icon: '🔬', action: 'inspect' },
        { label: '生产记录', icon: '🏭', action: 'production' },
      ],
    },
  },
  lineChart: {
    type: WidgetType.LINE_CHART,
    title: '销售趋势',
    icon: '📈',
    width: 280,
    height: 200,
    hideTitle: true,
    config: {
      showLegend: true,
      showTooltip: true,
      refreshInterval: 30000,
      dataSource: 'mock',
      dataConfig: JSON.stringify({
        labels: ['1月', '2月', '3月', '4月', '5月', '6月'],
        datasets: [
          { label: '销售额', color: '#0a84ff', data: [120, 190, 300, 500, 200, 300] },
          { label: '利润', color: '#00cc55', data: [50, 120, 200, 300, 150, 200] },
        ],
      }),
    },
  },
  barChart: {
    type: WidgetType.BAR_CHART,
    title: '产品销量',
    icon: '📊',
    width: 280,
    height: 200,
    hideTitle: true,
    config: {
      showLegend: true,
      showTooltip: true,
      refreshInterval: 30000,
      dataSource: 'mock',
      dataConfig: JSON.stringify({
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
      }),
    },
  },
  pieChart: {
    type: WidgetType.PIE_CHART,
    title: '库存分布',
    icon: '🥧',
    width: 220,
    height: 220,
    hideTitle: true,
    config: {
      showLegend: true,
      showTooltip: true,
      refreshInterval: 30000,
      dataSource: 'mock',
      dataConfig: JSON.stringify({
        labels: ['原材料', '半成品', '成品', '配件', '包装', '其他'],
        data: [300, 500, 200, 100, 100, 600],
      }),
    },
  },
  weather: {
    type: WidgetType.WEATHER,
    title: '天气预报',
    icon: '🌤️',
    width: 210,
    height: 250,
    hideTitle: true,
    config: {
      location: '北京',
      showForecast: true,
      refreshInterval: 1800000,
      dataSource: 'mock',
      dataConfig: JSON.stringify({
        temperature: 22,
        condition: '☀️ 晴朗',
        humidity: 45,
        windSpeed: 12,
        forecast: [
          { day: '今天', icon: '☀️', temp: 22 },
          { day: '明天', icon: '⛅', temp: 24 },
          { day: '后天', icon: '🌧️', temp: 20 },
          { day: '周四', icon: '🌥️', temp: 18 },
        ],
      }),
    },
  },
};

// 默认 Widgets 配置
export const defaultWidgets: WidgetConfig[] = [
  {
    ...widgetPresets.materialStats,
    id: 'widget-material-stats',
    x: 700,
    y: 20,
    hideTitle: true,
    zIndex: 1000,
    isEnabled: true,
  } as WidgetConfig,
  {
    ...widgetPresets.productionStats,
    id: 'widget-production-stats',
    x: 700,
    y: 140,
    hideTitle: true,
    zIndex: 999,
    isEnabled: true,
  } as WidgetConfig,
  {
    ...widgetPresets.quickActions,
    id: 'widget-quick-actions',
    x: 700,
    y: 260,
    hideTitle: true,
    zIndex: 998,
    isEnabled: true,
  } as WidgetConfig,
];
