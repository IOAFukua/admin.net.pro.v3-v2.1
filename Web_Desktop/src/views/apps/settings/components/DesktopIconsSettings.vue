<script setup lang="ts">
import { ref, onMounted, computed } from 'vue';
import { useOsSettingsStore } from '/@/stores/os.settings';

const settingsStore = useOsSettingsStore();

// 桌面图标设置
const desktopIconsSettings = ref({
  showIcons: true,
  iconSize: 48,
  iconSpacing: 20,
  autoArrange: true,
  snapToGrid: true,
  showItemInfo: false,
  apps: [] as string[],
});

// 折叠状态
const isAppsListCollapsed = ref(false);

// 切换应用列表折叠状态
function toggleAppsList() {
  isAppsListCollapsed.value = !isAppsListCollapsed.value;
}

// 图标大小选项
const iconSizeOptions = [
  { label: '小', value: 32 },
  { label: '中', value: 48 },
  { label: '大', value: 64 },
  { label: '特大', value: 80 },
];

// 图标间距选项
const iconSpacingOptions = [
  { label: '紧凑', value: 10 },
  { label: '标准', value: 20 },
  { label: '宽松', value: 30 },
];

// 所有可用应用（根据 showOnDesktop 配置过滤）
const allApps = computed(() => {
  return settingsStore.availableApps.filter((app) => {
    return app.showOnDesktop !== false;
  });
});

// 检查应用是否在桌面图标列表中
function isDesktopAppSelected(appId: string): boolean {
  return desktopIconsSettings.value.apps.includes(appId);
}

// 切换应用在桌面图标列表中的状态
function toggleDesktopApp(appId: string) {
  const currentApps = desktopIconsSettings.value.apps;
  if (currentApps.includes(appId)) {
    desktopIconsSettings.value.apps = currentApps.filter((id) => id !== appId);
  } else {
    desktopIconsSettings.value.apps = [...currentApps, appId];
  }
  updateSetting('apps', desktopIconsSettings.value.apps);
}

// 立即更新设置
function updateSetting(key: string, value: any) {
  settingsStore.updateSettings('desktop', { [key]: value });
}

// 加载设置
onMounted(() => {
  // 从 store 加载设置
  const desktopSettings = settingsStore.systemSettings.desktop;
  desktopIconsSettings.value = {
    ...desktopSettings,
    apps: desktopSettings.apps || [],
  };
});
</script>

<template>
  <div class="settings-section">
    <div class="setting-item">
      <div class="setting-info">
        <h3>显示桌面图标</h3>
        <p>在桌面上显示应用图标</p>
      </div>
      <button
        class="toggle-switch"
        :class="{ 'is-on': desktopIconsSettings.showIcons }"
        @click="updateSetting('showIcons', !desktopIconsSettings.showIcons)"
      >
        <span class="toggle-knob"></span>
      </button>
    </div>

    <div class="setting-item">
      <div class="setting-info">
        <h3>自动排列图标</h3>
        <p>自动排列桌面图标</p>
      </div>
      <button
        class="toggle-switch"
        :class="{ 'is-on': desktopIconsSettings.autoArrange }"
        @click="updateSetting('autoArrange', !desktopIconsSettings.autoArrange)"
      >
        <span class="toggle-knob"></span>
      </button>
    </div>

    <div class="setting-item">
      <div class="setting-info">
        <h3>对齐到网格</h3>
        <p>将图标对齐到网格</p>
      </div>
      <button
        class="toggle-switch"
        :class="{ 'is-on': desktopIconsSettings.snapToGrid }"
        @click="updateSetting('snapToGrid', !desktopIconsSettings.snapToGrid)"
      >
        <span class="toggle-knob"></span>
      </button>
    </div>

    <div class="setting-item">
      <div class="setting-info">
        <h3>显示项目信息</h3>
        <p>在图标下方显示项目信息</p>
      </div>
      <button
        class="toggle-switch"
        :class="{ 'is-on': desktopIconsSettings.showItemInfo }"
        @click="updateSetting('showItemInfo', !desktopIconsSettings.showItemInfo)"
      >
        <span class="toggle-knob"></span>
      </button>
    </div>

    <div class="setting-item">
      <div class="setting-info">
        <h3>图标大小</h3>
        <p>{{ desktopIconsSettings.iconSize }} 像素</p>
      </div>
      <select
        class="setting-select"
        :value="desktopIconsSettings.iconSize"
        @change="updateSetting('iconSize', Number(($event.target as HTMLSelectElement).value))"
      >
        <option v-for="option in iconSizeOptions" :key="option.value" :value="option.value">
          {{ option.label }}
        </option>
      </select>
    </div>

    <div class="setting-item">
      <div class="setting-info">
        <h3>图标间距</h3>
        <p>{{ desktopIconsSettings.iconSpacing }} 像素</p>
      </div>
      <select
        class="setting-select"
        :value="desktopIconsSettings.iconSpacing"
        @change="updateSetting('iconSpacing', Number(($event.target as HTMLSelectElement).value))"
      >
        <option v-for="option in iconSpacingOptions" :key="option.value" :value="option.value">
          {{ option.label }}
        </option>
      </select>
    </div>

    <!-- 桌面图标管理 -->
    <div class="desktop-apps-section">
      <div class="setting-item" @click="toggleAppsList">
        <div class="setting-info">
          <h3>桌面图标</h3>
          <p>选择要在桌面上显示的应用（留空显示全部）</p>
        </div>
        <span class="collapse-icon" :class="{ collapsed: isAppsListCollapsed }">
          {{ isAppsListCollapsed ? '▼' : '▲' }}
        </span>
      </div>
      <div class="desktop-apps-grid" v-show="!isAppsListCollapsed">
        <div v-for="app in allApps" :key="app.id" class="desktop-app-item" @click.stop="toggleDesktopApp(app.id)">
          <input type="checkbox" :checked="isDesktopAppSelected(app.id)" style="display: none" />
          <span class="desktop-app-icon"><img :src="`/icons/${app.icon}.svg`" /></span>
          <span class="desktop-app-name">{{ app.name }}</span>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 桌面图标设置样式 */
.setting-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  margin-bottom: var(--os-space-md);
}

.setting-info h3 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin-bottom: 2px;
}

.setting-info p {
  font-size: 12px;
  color: var(--os-text-tertiary);
  margin: 0;
}

.toggle-switch {
  width: 44px;
  height: 24px;
  background: var(--os-glass-border);
  border: none;
  border-radius: 12px;
  cursor: pointer;
  position: relative;
  transition: background 0.2s;
}

.toggle-switch.is-on {
  background: var(--os-accent-green);
}

.toggle-knob {
  position: absolute;
  top: 2px;
  left: 2px;
  width: 20px;
  height: 20px;
  background: white;
  border-radius: 50%;
  transition: transform 0.2s;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.3);
}

.toggle-switch.is-on .toggle-knob {
  transform: translateX(20px);
}

.setting-select {
  padding: 6px 10px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-sm);
  color: var(--os-text-primary);
  font-size: 13px;
  min-width: 120px;
}

/* 桌面图标管理 */
.desktop-apps-section {
  margin-top: var(--os-space-lg);
  padding-top: var(--os-space-lg);
  border-top: 1px solid var(--os-glass-border-light);
}

.desktop-apps-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(100px, 1fr));
  gap: var(--os-space-md);
  margin-top: var(--os-space-md);
}

.desktop-app-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: var(--os-space-xs);
  padding: var(--os-space-sm);
  border-radius: var(--os-radius-md);
  cursor: pointer;
  transition: background var(--os-transition-fast);
}

.desktop-app-item:hover {
  background: var(--os-glass-bg-hover);
}

.desktop-app-item input[type='checkbox'] {
  display: none;
}

.desktop-app-item:has(input:checked) {
  background: rgba(10, 132, 255, 0.15);
}

.desktop-app-icon {
  width: 32px;
  height: 32px;
  display: flex;
  align-items: center;
  justify-content: center;
}

.desktop-app-icon img {
  width: 100%;
  height: 100%;
  object-fit: contain;
}

.desktop-app-name {
  font-size: 11px;
  color: var(--os-text-secondary);
  text-align: center;
  max-width: 60px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.desktop-app-item:has(input:checked) .desktop-app-name {
  color: var(--os-accent-blue);
}

/* 折叠图标样式 */
.collapse-icon {
  font-size: 12px;
  color: var(--os-text-secondary);
  cursor: pointer;
  transition: transform 0.2s ease;
  user-select: none;
}

.collapse-icon.collapsed {
  transform: rotate(180deg);
}

/* 可点击的设置项 */
.setting-item[class*='@click'] {
  cursor: pointer;
}

.setting-item[class*='@click']:hover {
  background: var(--os-glass-bg-hover);
}
</style>
