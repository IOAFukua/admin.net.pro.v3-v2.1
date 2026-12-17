<script setup lang="ts">
import { ref } from 'vue';
import { useOsWidgetsStore } from '/@/stores/os.widgets';
import { widgetPresets, WidgetType } from '/@/types/widgets';

const widgetsStore = useOsWidgetsStore();

const addWidget = (presetKey: string) => {
  const preset = widgetPresets[presetKey];
  if (preset) {
    const id = `widget-${Date.now()}`;
    widgetsStore.addWidget({
      ...preset,
      id,
      x: 100 + Math.random() * 200,
      y: 100 + Math.random() * 200,
      zIndex: 1000 + widgetsStore.widgets.length,
      isEnabled: true,
    } as any);
  }
};

const toggleWidget = (widgetId: string) => {
  const widget = widgetsStore.widgets.find((w) => w.id === widgetId);
  if (widget) {
    widgetsStore.updateWidget(widgetId, { isEnabled: !widget.isEnabled });
  }
};

const resetWidgets = () => {
  if (confirm('确定要重置所有 Widget 为默认设置吗？')) {
    widgetsStore.resetWidgets();
  }
};
</script>

<template>
  <div class="widget-settings">
    <div class="settings-section">
      <h3 class="section-title">桌面挂件</h3>
      <p class="section-description">添加和管理桌面统计挂件</p>

      <div class="widget-presets">
        <h4 class="subsection-title">可用挂件</h4>
        <div class="preset-grid">
          <div v-for="(preset, key) in widgetPresets" :key="key" class="preset-card" @click="addWidget(key)">
            <span class="preset-icon">{{ preset.icon }}</span>
            <span class="preset-name">{{ preset.title }}</span>
          </div>
        </div>
      </div>

      <div class="widget-list-section">
        <div class="section-header">
          <h4 class="subsection-title">已添加的挂件</h4>
          <button class="btn btn-secondary btn-sm" @click="resetWidgets">重置默认</button>
        </div>
        <div class="widget-list">
          <div v-for="widget in widgetsStore.widgets" :key="widget.id" class="widget-item">
            <div class="widget-info">
              <span class="widget-item-icon">{{ widget.icon }}</span>
              <div class="widget-item-details">
                <div class="widget-item-title">{{ widget.title }}</div>
                <div class="widget-item-type">{{ widget.type }}</div>
              </div>
            </div>
            <div class="widget-item-actions">
              <button
                class="btn btn-secondary btn-sm"
                :class="{ active: widget.isEnabled }"
                @click="toggleWidget(widget.id)"
              >
                {{ widget.isEnabled ? '已启用' : '已禁用' }}
              </button>
              <button class="btn btn-danger btn-sm" @click="widgetsStore.removeWidget(widget.id)">删除</button>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.widget-settings {
  padding: 20px;
}

.settings-section {
  margin-bottom: 24px;
}

.section-title {
  font-size: 18px;
  font-weight: 600;
  color: #fff;
  margin-bottom: 8px;
}

.section-description {
  font-size: 13px;
  color: rgba(255, 255, 255, 0.6);
  margin-bottom: 20px;
}

.widget-presets {
  margin-bottom: 24px;
}

.subsection-title {
  font-size: 14px;
  font-weight: 600;
  color: rgba(255, 255, 255, 0.9);
  margin-bottom: 12px;
}

.preset-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(140px, 1fr));
  gap: 12px;
}

.preset-card {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 8px;
  padding: 16px 12px;
  background: rgba(255, 255, 255, 0.08);
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 12px;
  cursor: pointer;
  transition: all 0.2s ease;
}

.preset-card:hover {
  background: rgba(255, 255, 255, 0.15);
  border-color: rgba(255, 255, 255, 0.2);
  transform: translateY(-2px);
}

.preset-icon {
  font-size: 32px;
}

.preset-name {
  font-size: 13px;
  font-weight: 500;
  color: #fff;
}

.widget-list-section {
  background: rgba(255, 255, 255, 0.04);
  border-radius: 12px;
  padding: 16px;
}

.section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 12px;
}

.widget-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.widget-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 12px;
  background: rgba(255, 255, 255, 0.05);
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 10px;
}

.widget-info {
  display: flex;
  align-items: center;
  gap: 12px;
}

.widget-item-icon {
  font-size: 24px;
}

.widget-item-details {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.widget-item-title {
  font-size: 13px;
  font-weight: 500;
  color: #fff;
}

.widget-item-type {
  font-size: 11px;
  color: rgba(255, 255, 255, 0.5);
}

.widget-item-actions {
  display: flex;
  gap: 8px;
}

.btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  padding: 6px 12px;
  font-size: 12px;
  font-weight: 500;
  border-radius: 8px;
  border: none;
  cursor: pointer;
  transition: all 0.15s ease;
  outline: none;
}

.btn-secondary {
  background: rgba(255, 255, 255, 0.1);
  color: #fff;
  border: 1px solid rgba(255, 255, 255, 0.15);
}

.btn-secondary:hover {
  background: rgba(255, 255, 255, 0.18);
}

.btn-secondary.active {
  background: rgba(10, 132, 255, 0.3);
  border-color: rgba(10, 132, 255, 0.5);
}

.btn-danger {
  background: rgba(255, 69, 58, 0.2);
  color: #fff;
  border: 1px solid rgba(255, 69, 58, 0.3);
}

.btn-danger:hover {
  background: rgba(255, 69, 58, 0.3);
}

.btn-sm {
  padding: 4px 10px;
  font-size: 11px;
}
</style>
