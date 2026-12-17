import { ref, watch, computed, onMounted, onUnmounted } from 'vue';
import type { MenuGroup } from '/@/types';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { on, off } from '/@/utils/eventManager';

// 全局菜单注册表 - 按 appId 存储菜单
const appMenuRegistry = new Map<string, MenuGroup[]>();

// 当前菜单状态
const currentAppMenus = ref<MenuGroup[]>([]);
const currentAppId = ref<string>('');

// 注册菜单（App 组件挂载时调用）
export function useAppMenu(menus: MenuGroup[]) {
  const windowsStore = useOsWindowsStore();

  // 获取当前活动窗口
  const currentWindow = computed(() => {
    return windowsStore.windows.find((w) => w.id === windowsStore.activeWindowId);
  });

  // 注册菜单
  function registerMenu() {
    const appId = currentWindow.value?.appId;
    if (appId) {
      appMenuRegistry.set(appId, menus);
    }
  }

  // 加载菜单
  function loadMenu() {
    const appId = currentWindow.value?.appId;
    if (appId) {
      const appMenus = appMenuRegistry.get(appId);
      if (appMenus) {
        currentAppMenus.value = appMenus;
        currentAppId.value = appId;
      } else {
        currentAppMenus.value = [];
        currentAppId.value = '';
      }
    } else {
      currentAppMenus.value = [];
      currentAppId.value = '';
    }
  }

  // 更新菜单
  function updateMenu() {
    loadMenu();
  }

  // 卸载菜单
  function unregisterMenu() {
    const appId = currentWindow.value?.appId;
    if (appId) {
      appMenuRegistry.delete(appId);
    }
  }

  // 初始注册和加载
  registerMenu();
  loadMenu();

  // 监听菜单变化（使用 getter 函数）
  const unwatchMenus = watch(
    () => menus,
    (newMenus) => {
      const appId = currentWindow.value?.appId;
      if (appId) {
        appMenuRegistry.set(appId, newMenus);
        updateMenu();
      }
    },
    { deep: true }
  );

  // 监听活动窗口变化
  const unwatchWindow = watch(
    () => windowsStore.activeWindowId,
    () => {
      // 当活动窗口变化时，先确保当前应用的菜单已注册
      registerMenu();
      updateMenu();
    },
    { immediate: true }
  );

  // 监听窗口列表变化，确保新打开的窗口菜单能被正确注册
  const unwatchWindows = watch(
    () => windowsStore.windows,
    () => {
      registerMenu();
    },
    { deep: true }
  );

  // 监听应用关闭事件
  const handleAppClose = (data: { appId: string; windowId: string }) => {
    // 从注册表中移除该应用的菜单
    appMenuRegistry.delete(data.appId);
    // 如果关闭的是当前活动的应用，重置菜单
    if (currentAppId.value === data.appId) {
      currentAppMenus.value = [];
      currentAppId.value = '';
    }
  };

  onMounted(() => {
    on('app.close', handleAppClose);
  });

  // 清理函数
  onUnmounted(() => {
    unregisterMenu();
    unwatchMenus();
    unwatchWindow();
    unwatchWindows();
    off('app.close', handleAppClose);
  });

  return currentAppMenus;
}

// 获取当前应用菜单
export function useCurrentAppMenus() {
  return currentAppMenus;
}

// 获取应用菜单注册表（仅用于调试）
export function getAppMenuRegistry() {
  return appMenuRegistry;
}
