import { defineStore } from 'pinia';
import { ref, computed, watch } from 'vue';
import { useOsAppsStore } from './os.apps';

// 系统设置接口
export interface SystemSettings {
  apps: {
    loadAppsFromMenu: boolean; // 是否从后端菜单加载应用
    showDynamicAppsOnDesktop: boolean; // 是否在桌面显示动态应用
  };
  appearance: {
    theme: 'light' | 'dark' | 'auto';
    accentColor: string;
    transparency: boolean;
    reduceMotion: boolean;
  };
  dock: {
    autoHide: boolean;
    magnify: boolean;
    position: 'bottom' | 'left' | 'right';
    iconSize: number;
    showRecent: boolean;
    apps: string[]; // Dock中显示的应用ID列表
  };
  desktop: {
    showIcons: boolean;
    iconSize: number;
    iconSpacing: number;
    autoArrange: boolean;
    snapToGrid: boolean;
    showItemInfo: boolean;
    apps: string[]; // 桌面显示的应用ID列表
  };
}

// 日志辅助函数
function logMessage(category: string, action: string, details: string) {
  console.log(`[WebOS ${category.toUpperCase()}] ${action}: ${details}`);
}

// 从 localStorage 加载设置
function loadSettings(): SystemSettings {
  try {
    const savedSettings = localStorage.getItem('webos:system-settings');
    if (savedSettings) {
      return JSON.parse(savedSettings);
    }
  } catch (error) {
    console.error('Failed to load settings from localStorage:', error);
  }
  // 默认设置
  return {
    apps: {
      loadAppsFromMenu: false, // 默认从后端菜单加载应用
      showDynamicAppsOnDesktop: false, // 默认在桌面显示动态应用
    },
    appearance: {
      theme: 'auto',
      accentColor: '#0A84FF',
      transparency: true,
      reduceMotion: false,
    },
    dock: {
      autoHide: false,
      magnify: true,
      position: 'bottom',
      iconSize: 48,
      showRecent: true,
      apps: ['finder', 'settings', 'workflow', 'terminal'], // 默认只显示常用应用
    },
    desktop: {
      showIcons: true,
      iconSize: 48,
      iconSpacing: 20,
      autoArrange: true,
      snapToGrid: true,
      showItemInfo: false,
      apps: ['finder', 'settings', 'workflow', 'terminal'], // 默认桌面图标
    },
  };
}

// 保存设置到 localStorage
function saveSettings(settings: SystemSettings) {
  try {
    localStorage.setItem('webos:system-settings', JSON.stringify(settings));
  } catch (error) {
    console.error('Failed to save settings to localStorage:', error);
  }
}

export const useOsSettingsStore = defineStore('os.settings', () => {
  // 获取应用 store
  const osAppsStore = useOsAppsStore();

  // 系统设置，从 localStorage 加载
  const systemSettings = ref<SystemSettings>(loadSettings());

  // 监听设置变化，自动保存到 localStorage
  watch(
    systemSettings,
    (newSettings) => {
      saveSettings(newSettings);
      logMessage('system', 'SETTINGS_SAVED', '设置已保存到本地存储');
    },
    { deep: true }
  );

  // 更新设置
  function updateSettings<K extends keyof SystemSettings>(category: K, updates: Partial<SystemSettings[K]>) {
    Object.assign(systemSettings.value[category], updates);
    logMessage('system', 'SETTINGS_UPDATE', `更新${category}设置`);
  }

  // 重置设置
  function resetSettings() {
    systemSettings.value = {
      apps: {
        loadAppsFromMenu: false, // 默认从后端菜单加载应用
        showDynamicAppsOnDesktop: false, // 默认在桌面显示动态应用
      },
      appearance: {
        theme: 'auto',
        accentColor: '#0A84FF',
        transparency: true,
        reduceMotion: false,
      },
      dock: {
        autoHide: false,
        magnify: true,
        position: 'bottom',
        iconSize: 48,
        showRecent: true,
        apps: ['finder', 'settings', 'files', 'workflow', 'terminal'], // 默认只显示常用应用
      },
      desktop: {
        showIcons: true,
        iconSize: 48,
        iconSpacing: 20,
        autoArrange: true,
        snapToGrid: true,
        showItemInfo: false,
        apps: ['finder', 'settings', 'workflow', 'terminal'], // 默认桌面图标
      },
    };
    logMessage('system', 'SETTINGS_RESET', '重置系统设置');
  }

  // 更新桌面图标设置
  function updateDesktopIconsSettings(updates: Partial<SystemSettings['desktop']>) {
    updateSettings('desktop', updates);
    logMessage('system', 'SETTINGS_UPDATE', '更新桌面图标设置');
  }

  function updateAppsSettings(updates: Partial<SystemSettings['apps']>) {
    updateSettings('apps', updates);
    logMessage('system', 'SETTINGS_UPDATE', '更新应用设置');
  }

  function updateDockSettings(updates: Partial<SystemSettings['dock']>) {
    updateSettings('dock', updates);
    logMessage('system', 'SETTINGS_UPDATE', '更新Dock设置');
  }

  function updateAppearanceSettings(updates: Partial<SystemSettings['appearance']>) {
    updateSettings('appearance', updates);
    logMessage('system', 'SETTINGS_UPDATE', '更新外观设置');
  }

  // 可用应用列表（从 os.apps.ts 获取）
  const availableApps = computed(() => {
    return osAppsStore.apps;
  });

  return {
    systemSettings,
    updateSettings,
    resetSettings,
    updateDesktopIconsSettings,
    updateAppsSettings,
    updateDockSettings,
    updateAppearanceSettings,
    availableApps,
  };
});
