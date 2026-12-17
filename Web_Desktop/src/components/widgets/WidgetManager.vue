<script setup lang="ts">
import { computed, ref, onMounted, onUnmounted } from 'vue';
import { useOsWidgetsStore } from '/@/stores/os.widgets';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { useOsAppsStore } from '/@/stores/os.apps';
import StatisticsWidget from './StatisticsWidget.vue';
import QuickActionsWidget from './QuickActionsWidget.vue';
import LineChartWidget from './LineChartWidget.vue';
import BarChartWidget from './BarChartWidget.vue';
import PieChartWidget from './PieChartWidget.vue';
import WeatherWidget from './WeatherWidget.vue';
import { WidgetConfig, WidgetType } from '/@/types/widgets';

const widgetsStore = useOsWidgetsStore();
const windowsStore = useOsWindowsStore();
const appsStore = useOsAppsStore();

const enabledWidgets = computed(() => widgetsStore.enabledWidgets);

const getWidgetComponent = (type: WidgetType) => {
  switch (type) {
    case WidgetType.STATISTICS:
      return StatisticsWidget;
    case WidgetType.QUICK_ACTIONS:
      return QuickActionsWidget;
    case WidgetType.LINE_CHART:
      return LineChartWidget;
    case WidgetType.BAR_CHART:
      return BarChartWidget;
    case WidgetType.PIE_CHART:
      return PieChartWidget;
    case WidgetType.WEATHER:
      return WeatherWidget;
    default:
      return StatisticsWidget;
  }
};

const handleUpdate = (widget: WidgetConfig, updates: Partial<WidgetConfig>) => {
  widgetsStore.updateWidget(widget.id, updates);
};

const handleRemove = (widget: WidgetConfig) => {
  widgetsStore.removeWidget(widget.id);
};

const handleBringToFront = (widget: WidgetConfig) => {
  widgetsStore.bringToFront(widget.id);
};

const handleConfigure = (widget: WidgetConfig) => {
  // 获取 widget-config 应用
  const widgetConfigApp = appsStore.apps.find((a) => a.id === 'widget-config');
  if (!widgetConfigApp) {
    console.error('Widget config app not found');
    return;
  }

  // 每次都打开新的配置窗口
  windowsStore.openWindow(widgetConfigApp, {
    title: `${widget.icon || '⚙️'} 挂件配置 - ${widget.title}`,
    width: 310,
    height: 470,
    minWidth: 310,
    minHeight: 470,
    windowParams: {
      widget,
    },
    allowMultiple: true,
  });
};
</script>

<template>
  <div class="widget-manager">
    <component
      v-for="widget in enabledWidgets"
      :key="widget.id"
      :is="getWidgetComponent(widget.type)"
      :widget="widget"
      @update="handleUpdate(widget, $event)"
      @remove="handleRemove(widget)"
      @bring-to-front="handleBringToFront(widget)"
      @configure="handleConfigure(widget)"
    />
  </div>
</template>

<style scoped>
.widget-manager {
  position: absolute;
  inset: 0;
  pointer-events: none;
}

.widget-manager > * {
  pointer-events: auto;
}
</style>
