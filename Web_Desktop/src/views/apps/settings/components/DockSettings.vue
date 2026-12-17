<script setup lang="ts">
import { ref, computed } from 'vue';
import { useOsSettingsStore } from '/@/stores/os.settings';

const settingsStore = useOsSettingsStore();
const settings = computed(() => settingsStore.systemSettings);

// 程序坞位置选项
const dockPositionOptions = [
  { value: 'bottom', label: '底部' },
  { value: 'left', label: '左侧' },
  { value: 'right', label: '右侧' },
];

function updateDock(key: string, value: any) {
  settingsStore.updateSettings('dock', { [key]: value });
}

function isDockAppSelected(appId: string): boolean {
  return settings.value.dock.apps.includes(appId);
}

function toggleDockApp(appId: string) {
  const currentApps = settings.value.dock.apps;
  const newApps = currentApps.includes(appId) ? currentApps.filter((id) => id !== appId) : [...currentApps, appId];
  updateDock('apps', newApps);
}

// 根据 showOnDock 配置过滤的可用应用
const dockApps = computed(() => {
  return settingsStore.availableApps.filter((app) => {
    return app.showOnDock !== false;
  });
});
</script>

<template>
  <div class="settings-section">
    <div class="setting-item">
      <div class="setting-info">
        <h3>自动隐藏</h3>
        <p>鼠标离开时自动隐藏程序坞</p>
      </div>
      <button
        class="toggle-switch"
        :class="{ 'is-on': settings.dock?.autoHide }"
        @click="updateDock('autoHide', !settings.dock?.autoHide)"
      >
        <span class="toggle-knob"></span>
      </button>
    </div>
    <div class="setting-item">
      <div class="setting-info">
        <h3>放大效果</h3>
        <p>鼠标悬停时放大图标</p>
      </div>
      <button
        class="toggle-switch"
        :class="{ 'is-on': settings.dock?.magnify }"
        @click="updateDock('magnify', !settings.dock?.magnify)"
      >
        <span class="toggle-knob"></span>
      </button>
    </div>
    <div class="setting-item">
      <div class="setting-info">
        <h3>位置</h3>
        <p>程序坞显示位置</p>
      </div>
      <select
        class="setting-select"
        :value="settings.dock?.position"
        @change="updateDock('position', ($event.target as HTMLSelectElement).value as 'bottom' | 'left' | 'right')"
      >
        <option v-for="opt in dockPositionOptions" :key="opt.value" :value="opt.value">{{ opt.label }}</option>
      </select>
    </div>
    <div class="setting-item">
      <div class="setting-info">
        <h3>图标大小</h3>
        <p>{{ settings.dock?.iconSize }} 像素</p>
      </div>
      <input
        type="range"
        min="32"
        max="64"
        :value="settings.dock?.iconSize"
        @input="updateDock('iconSize', Number(($event.target as HTMLInputElement).value))"
        class="setting-slider"
      />
    </div>
    <div class="setting-item">
      <div class="setting-info">
        <h3>显示最近使用</h3>
        <p>在程序坞显示最近使用的应用</p>
      </div>
      <button
        class="toggle-switch"
        :class="{ 'is-on': settings.dock?.showRecent }"
        @click="updateDock('showRecent', !settings.dock?.showRecent)"
      >
        <span class="toggle-knob"></span>
      </button>
    </div>

    <!-- 程序坞应用选择 -->
    <div class="dock-apps-section">
      <div class="setting-item">
        <div class="setting-info">
          <h3>程序坞应用</h3>
          <p>选择要在程序坞中显示的应用（留空显示全部）</p>
        </div>
      </div>
      <div class="dock-apps-grid">
        <div v-for="app in dockApps" :key="app.id" class="dock-app-item" @click="toggleDockApp(app.id)">
          <input type="checkbox" :checked="isDockAppSelected(app.id)" style="display: none" />
          <span class="dock-app-icon"><img :src="`/icons/${app.icon}.svg`" /></span>
          <span class="dock-app-name">{{ app.name }}</span>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
</style>
