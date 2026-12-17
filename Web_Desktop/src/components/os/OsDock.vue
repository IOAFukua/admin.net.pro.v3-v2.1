<script setup lang="ts">
import { ref, computed } from 'vue';
import { useOsAppsStore } from '/@/stores/os.apps';
import { useOsSettingsStore } from '/@/stores/os.settings';
import { useOsSystemStore } from '/@/stores/os.system';
import type { OsApp } from '/@/types';

const appsStore = useOsAppsStore();
const settingsStore = useOsSettingsStore();
const systemStore = useOsSystemStore();
const hoveredApp = ref<string | null>(null);
const clickedApp = ref<string | null>(null);
const isMouseOverDock = ref(false);

// 根据设置过滤Dock中显示的应用
const dockApps = computed(() => {
  const allApps = appsStore.apps;
  const dockSettings = settingsStore.systemSettings.dock;

  // 如果apps为空数组，表示显示全部应用，并且 showOnDock 为 true
  if (!dockSettings.apps || dockSettings.apps.length === 0) {
    return allApps.filter((app) => app.showOnDock !== false);
  }

  // 只显示设置中的应用，并且 showOnDock 为 true
  return allApps.filter((app) => dockSettings.apps.includes(app.id) && app.showOnDock !== false);
});

const apps = computed(() => dockApps.value);

// 获取程序坞位置样式
const dockPositionStyle = computed(() => {
  const position = settingsStore.systemSettings.dock.position;
  const autoHide = settingsStore.systemSettings.dock.autoHide;

  const baseStyle: any = {
    transform: autoHide && !isMouseOverDock.value ? 'translateY(100%)' : 'translateY(0)',
    transition: 'transform 0.3s ease',
  };

  switch (position) {
    case 'left':
      return {
        ...baseStyle,
        bottom: 'auto',
        top: '50%',
        left: '10px',
        right: 'auto',
        transform: autoHide && !isMouseOverDock.value ? 'translateX(-100%)' : 'translateX(0)',
      };
    case 'right':
      return {
        ...baseStyle,
        bottom: 'auto',
        top: '50%',
        left: 'auto',
        right: '10px',
        transform: autoHide && !isMouseOverDock.value ? 'translateX(100%)' : 'translateX(0)',
      };
    default: // bottom
      return baseStyle;
  }
});

// 获取图标大小
const iconSize = computed(() => settingsStore.systemSettings.dock.iconSize);

// 获取放大效果
const magnifyEnabled = computed(() => settingsStore.systemSettings.dock.magnify);

function launchApp(app: OsApp) {
  clickedApp.value = app.id;
  systemStore.launchApp(app);

  // Bounce animation
  setTimeout(() => {
    clickedApp.value = null;
  }, 500);
}

function isAppRunning(appId: string) {
  return systemStore.isAppRunning(appId);
}

function isAppActive(appId: string) {
  return systemStore.isAppActive(appId);
}

// @ts-ignore
function minimizeApp(appId: string) {
  systemStore.minimizeApp(appId);
}

function handleMouseEnter() {
  isMouseOverDock.value = true;
}

function handleMouseLeave() {
  isMouseOverDock.value = false;
}

function getDockItemStyle() {
  return {
    width: `${iconSize.value}px`,
    height: `${iconSize.value}px`,
  };
}

function getDockIconStyle() {
  const size = iconSize.value * 0.8; // 图标大小为dock项的80%
  return {
    width: `${size}px`,
    height: `${size}px`,
  };
}
</script>

<template>
  <div class="os-dock" :style="dockPositionStyle" @mouseenter="handleMouseEnter" @mouseleave="handleMouseLeave">
    <div class="dock-container" :class="{ vertical: settingsStore.systemSettings.dock.position !== 'bottom' }">
      <div class="dock-items">
        <div
          v-for="app in apps"
          :key="app.id"
          class="dock-item"
          :class="{
            'is-running': isAppRunning(app.id),
            'is-active': isAppActive(app.id),
            'is-hovered': hoveredApp === app.id,
            'is-clicked': clickedApp === app.id,
            'no-magnify': !magnifyEnabled,
          }"
          :style="getDockItemStyle()"
          @mouseenter="hoveredApp = app.id"
          @mouseleave="hoveredApp = null"
          @click="launchApp(app)"
        >
          <div class="dock-icon" :style="getDockIconStyle()">
            <img :src="`/icons/${app.icon}.svg`" :alt="app.name" />
          </div>
          <transition name="tooltip">
            <div v-if="hoveredApp === app.id" class="dock-tooltip">
              {{ app.name }}
            </div>
          </transition>
          <div v-if="isAppRunning(app.id)" class="dock-indicator"></div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.os-dock {
  position: absolute;
  bottom: 10px;
  left: 0;
  right: 0;
  display: flex;
  justify-content: center;
  z-index: 9999;
  pointer-events: none;
}

.dock-container {
  pointer-events: auto;
  background: rgba(255, 255, 255, 0.15);
  backdrop-filter: blur(20px) saturate(200%);
  -webkit-backdrop-filter: blur(20px) saturate(200%);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 16px;
  padding: 4px 8px;
  box-shadow:
    0 10px 40px rgba(0, 0, 0, 0.4),
    inset 0 1px 0 rgba(255, 255, 255, 0.2);
}

.dock-container.vertical {
  padding: 8px 4px;
}

.dock-items {
  display: flex;
  align-items: center;
  gap: 3px;
}

.dock-container.vertical .dock-items {
  flex-direction: column;
}

.dock-item {
  position: relative;
  width: 48px;
  height: 48px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 12px;
  cursor: pointer;
  transition:
    transform 0.2s cubic-bezier(0.34, 1.56, 0.64, 1),
    margin 0.2s ease;
}

.dock-item:hover {
  margin: 0 6px;
}

.dock-container.vertical .dock-item:hover {
  margin: 6px 0;
}

.dock-item.is-hovered {
  transform: scale(1.15) translateY(-8px);
}

.dock-container.vertical .dock-item.is-hovered {
  transform: scale(1.15) translateX(8px);
}

.dock-item.is-hovered:hover {
  margin: 0 6px;
}

.dock-container.vertical .dock-item.is-hovered:hover {
  margin: 6px 0;
}

.dock-item.no-magnify.is-hovered {
  transform: none;
}

.dock-item.no-magnify:hover {
  margin: 0;
}

.dock-item.is-clicked .dock-icon {
  animation: bounce 0.5s ease;
}

.dock-item.is-active .dock-icon {
  filter: drop-shadow(0 0 8px rgba(10, 132, 255, 0.6));
}

.dock-icon {
  width: 40px;
  height: 40px;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: transform var(--os-transition-fast);
}

.dock-icon img {
  width: 100%;
  height: 100%;
  object-fit: contain;
  filter: drop-shadow(0 2px 4px rgba(0, 0, 0, 0.3));
}

.dock-tooltip {
  position: absolute;
  top: -40px;
  left: 50%;
  transform: translateX(-50%);
  background: var(--os-bg-tertiary);
  color: var(--os-text-primary);
  padding: 6px 12px;
  border-radius: var(--os-radius-sm);
  font-size: 12px;
  font-weight: 500;
  white-space: nowrap;
  box-shadow: var(--os-shadow-sm);
  pointer-events: none;
}

.dock-tooltip::after {
  content: '';
  position: absolute;
  bottom: -4px;
  left: 50%;
  transform: translateX(-50%);
  border: 4px solid transparent;
  border-top-color: var(--os-bg-tertiary);
}

.dock-indicator {
  position: absolute;
  bottom: 2px;
  width: 4px;
  height: 4px;
  border-radius: 50%;
  background: var(--os-accent-blue);
}

.dock-separator {
  width: 1px;
  height: 40px;
  background: var(--os-glass-border);
  margin: 0 var(--os-space-xs);
}

/* Tooltip Transition */
.tooltip-enter-active,
.tooltip-leave-active {
  transition:
    opacity 0.15s,
    transform 0.15s;
}

.tooltip-enter-from,
.tooltip-leave-to {
  opacity: 0;
  transform: translateX(-50%) translateY(4px);
}
</style>
