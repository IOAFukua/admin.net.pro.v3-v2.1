import { defineStore } from 'pinia';
import { ref, computed } from 'vue';
import type { WidgetConfig } from '/@/types/widgets';
import { defaultWidgets, WidgetType } from '/@/types/widgets';
import { useOsToast } from '/@/composables/useOsToast';

const LOCAL_STORAGE_KEY = 'webos:widgets';

export const useOsWidgetsStore = defineStore('os.widgets', () => {
  // 状态
  const widgets = ref<WidgetConfig[]>([]);
  const isLoading = ref(false);

  // 从 localStorage 加载
  function load() {
    try {
      const savedWidgets = localStorage.getItem(LOCAL_STORAGE_KEY);
      if (savedWidgets) {
        widgets.value = JSON.parse(savedWidgets);
      } else {
        widgets.value = [...defaultWidgets];
      }
    } catch (error) {
      console.error('Failed to load widgets:', error);
      widgets.value = [...defaultWidgets];
    }
  }

  // 保存到 localStorage
  function save() {
    try {
      localStorage.setItem(LOCAL_STORAGE_KEY, JSON.stringify(widgets.value));
    } catch (error) {
      console.error('Failed to save widgets:', error);
    }
  }

  // 计算属性：已启用的 Widgets
  const enabledWidgets = computed(() => widgets.value.filter((w) => w.isEnabled !== false));

  // 新增 Widget
  function addWidget(widget: WidgetConfig) {
    widget.zIndex = Math.max(...widgets.value.map((w) => w.zIndex || 0), 1000) + 1;
    widgets.value.push(widget);
    save();
  }

  // 更新 Widget
  function updateWidget(id: string, updates: Partial<WidgetConfig>) {
    const widget = widgets.value.find((w) => w.id === id);
    if (widget) {
      Object.assign(widget, updates);
      save();
    }
  }

  // 删除 Widget
  function removeWidget(id: string) {
    widgets.value = widgets.value.filter((w) => w.id !== id);
    save();
  }

  // 更新 Widget 位置
  function updateWidgetPosition(id: string, x: number, y: number) {
    const widget = widgets.value.find((w) => w.id === id);
    if (widget) {
      widget.x = x;
      widget.y = y;
      save();
    }
  }

  // 将 Widget 提到最前面（zIndex）
  function bringToFront(id: string) {
    const maxZ = Math.max(...widgets.value.map((w) => w.zIndex || 0), 1000) + 1;
    const widget = widgets.value.find((w) => w.id === id);
    if (widget) {
      widget.zIndex = maxZ;
      save();
    }
  }

  // 重置 Widgets 为默认值
  function resetWidgets() {
    widgets.value = [...defaultWidgets];
    save();
    const { toast } = useOsToast();
    toast('Widgets 已重置为默认', 'success');
  }

  // 初始化
  load();

  return {
    widgets,
    enabledWidgets,
    isLoading,
    defaultWidgets,
    load,
    save,
    addWidget,
    updateWidget,
    removeWidget,
    updateWidgetPosition,
    bringToFront,
    resetWidgets,
  };
});
