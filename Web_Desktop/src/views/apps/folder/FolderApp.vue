<script setup lang="ts">
import { ref, computed, onMounted, nextTick } from 'vue';
import { useOsAppsStore } from '/@/stores/os.apps';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { useAppMenu } from '/@/composables/useAppMenu';
import type { OsApp } from '/@/types';

const appsStore = useOsAppsStore();
const windowsStore = useOsWindowsStore();

const props = defineProps<{
  appId: string;
}>();

// 获取当前文件夹应用
const folderApp = computed(() => {
  const app = appsStore.getAppById(props.appId);
  console.log('Folder app:', app);
  return app;
});

// 获取文件夹内的应用
const folderApps = computed(() => {
  const apps = folderApp.value?.children || [];
  console.log('Folder apps:', apps);
  return apps;
});

// 动态菜单
const menus = computed(() => [
  {
    id: folderApp.value?.id || 'folder',
    label: folderApp.value?.name || '文件夹',
    items: [
      { label: `关于${folderApp.value?.name || ''}`, shortcut: '' },
      { type: 'separator' },
      { label: '退出', shortcut: '⌘Q', action: 'close-window' },
    ],
  },
  {
    id: 'file',
    label: '文件',
    items: [{ label: '刷新', shortcut: '⌘R' }, { type: 'separator' }, { label: '关闭窗口', shortcut: '⌘W' }],
  },
  { id: 'window', label: '窗口', items: [{ label: '最小化', shortcut: '⌘M' }] },
]);

useAppMenu(menus);

// 打开应用
function openApp(app: OsApp) {
  if (app.type === 'app') {
    windowsStore.openWindow({
      id: `window-${Date.now()}`,
      title: app.name,
      icon: app.icon,
      component: app.component,
      appId: app.id,
      x: 100,
      y: 100,
      width: 800,
      height: 600,
      minWidth: 600,
      minHeight: 400,
      zIndex: 1,
      isMinimized: false,
      isMaximized: false,
      isFullscreen: false,
    });
  } else if (app.type === 'folder') {
    // 打开子文件夹
    windowsStore.openWindow({
      id: `window-${Date.now()}`,
      title: app.name,
      icon: app.icon,
      component: app.component,
      appId: app.id,
      x: 150,
      y: 150,
      width: 600,
      height: 400,
      minWidth: 400,
      minHeight: 300,
      zIndex: 1,
      isMinimized: false,
      isMaximized: false,
      isFullscreen: false,
    });
  }
}

// 自动调整窗口大小
function autoResizeWindow() {
  nextTick(() => {
    const appCount = folderApps.value.length;
    if (appCount === 0) return;

    // 根据应用数量计算窗口大小
    const appsPerRow = 4;
    const rows = Math.ceil(appCount / appsPerRow);
    const width = Math.min(Math.max(appsPerRow * 120 + 40, 600), 1000);
    const height = Math.min(Math.max(rows * 140 + 100, 400), 800);

    const activeWin = windowsStore.windows.find((w) => w.id === windowsStore.activeWindowId);
    if (activeWin && activeWin.appId === props.appId) {
      windowsStore.updateWindow(activeWin.id, {
        width: width,
        height: height,
      });
    }
  });
}

onMounted(() => {
  autoResizeWindow();
});
</script>

<template>
  <div class="folder-app">
    <div v-if="!folderApp" class="no-folder">
      <p>未找到文件夹</p>
      <p>Folder ID: {{ props.appId }}</p>
    </div>

    <template v-else>
      <!-- 工具栏 -->
      <div class="toolbar">
        <div class="toolbar-left">
          <h2>{{ folderApp.name }}</h2>
          <p class="folder-description">{{ folderApp.description || '文件夹' }}</p>
          <p class="folder-info">应用数量: {{ folderApps.length }}</p>
        </div>
        <div class="toolbar-right">
          <button class="btn-icon" @click="autoResizeWindow" title="调整大小">
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
              <rect x="4" y="4" width="16" height="16" rx="2" ry="2" />
              <path d="M4 10h16M10 4v16" />
            </svg>
          </button>
        </div>
      </div>

      <!-- 应用网格 -->
      <div class="apps-grid">
        <div v-for="app in folderApps" :key="app.id" class="app-item" @click="openApp(app)">
          <div class="app-icon">
            <img :src="`/icons/${app.icon}.svg`" :alt="app.name" />
          </div>
          <div class="app-name">{{ app.name }}</div>
        </div>
        <div v-if="folderApps.length === 0" class="no-apps">
          <p>文件夹为空</p>
          <p>文件夹ID: {{ folderApp.id }}</p>
          <p>子应用: {{ JSON.stringify(folderApp.children) }}</p>
        </div>
      </div>
    </template>
  </div>
</template>

<style scoped>
.folder-app {
  display: flex;
  flex-direction: column;
  height: 100%;
  background: var(--os-bg-secondary);
  color: var(--os-text-primary);
}

.no-folder {
  display: flex;
  align-items: center;
  justify-content: center;
  height: 100%;
  color: var(--os-text-tertiary);
}

.toolbar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: var(--os-space-md) var(--os-space-lg);
  border-bottom: 1px solid var(--os-glass-border-light);
}

.toolbar-left h2 {
  font-size: 18px;
  font-weight: 500;
  margin: 0 0 4px 0;
  color: var(--os-text-primary);
}

.folder-description {
  font-size: 13px;
  color: var(--os-text-tertiary);
  margin: 0;
}

.toolbar-right {
  display: flex;
  gap: var(--os-space-sm);
}

.btn-icon {
  width: 32px;
  height: 32px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-sm);
  color: var(--os-text-secondary);
  cursor: pointer;
}

.btn-icon:hover {
  color: var(--os-text-primary);
}

.apps-grid {
  flex: 1;
  padding: var(--os-space-lg);
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(100px, 1fr));
  gap: var(--os-space-md);
  overflow: auto;
}

.app-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: var(--os-space-sm);
  padding: var(--os-space-sm);
  border-radius: var(--os-radius-md);
  cursor: pointer;
  transition: all var(--os-transition-fast);
}

.app-item:hover {
  background: var(--os-glass-bg-hover);
  transform: translateY(-2px);
}

.app-icon {
  width: 64px;
  height: 64px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-lg);
  overflow: hidden;
}

.app-icon img {
  width: 48px;
  height: 48px;
  object-fit: contain;
}

.app-name {
  font-size: 13px;
  color: var(--os-text-primary);
  text-align: center;
  max-width: 100px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.no-apps {
  grid-column: 1 / -1;
  display: flex;
  align-items: center;
  justify-content: center;
  height: 200px;
  color: var(--os-text-tertiary);
}

/* 滚动条样式 */
.apps-grid::-webkit-scrollbar {
  width: 6px;
  height: 6px;
}

.apps-grid::-webkit-scrollbar-track {
  background: var(--os-glass-bg);
  border-radius: 3px;
}

.apps-grid::-webkit-scrollbar-thumb {
  background: var(--os-glass-border);
  border-radius: 3px;
}

.apps-grid::-webkit-scrollbar-thumb:hover {
  background: var(--os-text-tertiary);
}
</style>
