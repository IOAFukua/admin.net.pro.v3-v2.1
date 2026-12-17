import { defineStore } from 'pinia';
import { ref, computed, onMounted, onUnmounted } from 'vue';
import type { OsWindow, OsApp, DesktopIcon } from '/@/types';
import { Local } from '/@/utils/storage';
import { useOsLogsStore } from './os.logs';
import { emit } from '/@/utils/eventManager';
import { useOsAuthStore } from './os.auth';

// 日志辅助函数
function logMessage(category: string, action: string, details: string) {
  const logsStore = useOsLogsStore();
  logsStore.addLog(category as any, action, details);
}

// 存储键名
const STORAGE_KEY = 'window-state';
const ICONS_STORAGE_KEY = 'desktop-icons';

export const useOsWindowsStore = defineStore('os.windows', () => {
  // 窗口状态
  const windows = ref<OsWindow[]>([]);
  const activeWindowId = ref<string>('');
  const maxZIndex = ref(100);

  // 桌面图标，从应用列表动态生成
  const desktopIcons = ref<DesktopIcon[]>([]);

  // 计算属性
  const activeWindow = computed(() => windows.value.find((w) => w.id === activeWindowId.value));

  // 可见窗口
  const visibleWindows = computed(() => windows.value.filter((w) => !w.isMinimized));

  // 加载窗口状态
  function loadWindowState() {
    try {
      const savedState = Local.get(STORAGE_KEY);
      if (savedState) {
        const { windows: savedWindows, activeWindowId: savedActiveId, maxZIndex: savedMaxZIndex } = savedState;
        if (savedWindows) windows.value = savedWindows;
        if (savedActiveId) activeWindowId.value = savedActiveId;
        if (savedMaxZIndex) maxZIndex.value = savedMaxZIndex;
        logMessage('window', 'LOAD_STATE', '加载窗口状态成功');
      }
    } catch (error) {
      logMessage('window', 'LOAD_STATE_ERROR', '加载窗口状态失败');
    }
  }

  // 保存窗口状态
  function saveWindowState() {
    try {
      const state = {
        windows: windows.value,
        activeWindowId: activeWindowId.value,
        maxZIndex: maxZIndex.value,
      };
      Local.set(STORAGE_KEY, state);
      logMessage('window', 'SAVE_STATE', '保存窗口状态成功');
    } catch (error) {
      logMessage('window', 'SAVE_STATE_ERROR', '保存窗口状态失败');
    }
  }

  // 加载桌面图标位置
  function loadDesktopIcons() {
    try {
      const savedIcons = Local.get(ICONS_STORAGE_KEY);
      if (savedIcons) {
        desktopIcons.value = savedIcons;
        logMessage('window', 'LOAD_ICONS', '加载桌面图标位置成功');
      }
    } catch (error) {
      logMessage('window', 'LOAD_ICONS_ERROR', '加载桌面图标位置失败');
    }
  }

  // 保存桌面图标位置
  function saveDesktopIcons() {
    try {
      Local.set(ICONS_STORAGE_KEY, desktopIcons.value);
      logMessage('window', 'SAVE_ICONS', '保存桌面图标位置成功');
    } catch (error) {
      logMessage('window', 'SAVE_ICONS_ERROR', '保存桌面图标位置失败');
    }
  }

  // 打开窗口
  function openWindow(app: OsApp, options?: Partial<OsWindow> & { allowMultiple?: boolean }) {
    // 权限检查
    if (app.permission) {
      const authStore = useOsAuthStore();
      if (!authStore.hasPermission(app.permission)) {
        logMessage('window', 'PERMISSION_DENIED', `权限不足，无法打开应用: ${app.name}`);
        // 触发权限不足事件
        emit('app.permission-denied', {
          appId: app.id,
          permission: app.permission,
          timestamp: Date.now(),
        });
        return null;
      }
    }

    // 如果不允许多窗口，则检查并聚焦已存在的窗口
    if (!options?.allowMultiple) {
      const existing = focusExistingWindowByAppId(app.id, options?.allowMultiple);
      if (existing) {
        return existing;
      }
    }

    const newWindow: OsWindow = {
      id: `window-${Date.now()}`,
      appId: app.id,
      appName: app.appName,
      title: app.name,
      icon: app.icon,
      type: app.type,
      path: app.path,
      component: app.component,
      x: 100 + windows.value.length * 30,
      y: 60 + windows.value.length * 30,
      width: 900,
      height: 600,
      minWidth: 400,
      minHeight: 300,
      zIndex: ++maxZIndex.value,
      isMinimized: false,
      isMaximized: false,
      isFullscreen: false,
      ...options,
    };

    windows.value.push(newWindow);
    activeWindowId.value = newWindow.id;
    logMessage('window', 'OPEN', `打开窗口: ${app.name}`);
    saveWindowState();

    // 触发应用打开事件
    emit('app.open', {
      appId: app.id,
      windowId: newWindow.id,
      timestamp: Date.now(),
    });

    return newWindow;
  }

  // 关闭窗口
  function closeWindow(id: string) {
    const win = windows.value.find((w) => w.id === id);
    const index = windows.value.findIndex((w) => w.id === id);
    if (index > -1) {
      windows.value.splice(index, 1);
      if (activeWindowId.value === id) {
        const last = windows.value.slice(-1)[0];
        activeWindowId.value = last?.id || null;
      }
      logMessage('window', 'CLOSE', `关闭窗口: ${win?.title || id}`);
      saveWindowState();

      // 触发应用关闭事件
      if (win?.appId) {
        emit('app.close', {
          appId: win.appId,
          windowId: id,
          timestamp: Date.now(),
        });
      }
    }
  }

  // 最小化窗口
  function minimizeWindow(id: string) {
    const win = windows.value.find((w) => w.id === id);
    if (win) {
      win.isMinimized = true;
      if (activeWindowId.value === id) {
        const visible = windows.value.filter((w) => !w.isMinimized);
        activeWindowId.value = visible[visible.length - 1]?.id || null;
      }
      logMessage('window', 'MINIMIZE', `最小化窗口: ${win.title}`);
      saveWindowState();

      // 触发应用最小化事件
      if (win.appId) {
        emit('app.minimize', {
          appId: win.appId,
          windowId: id,
          timestamp: Date.now(),
        });
      }
    }
  }

  // 最大化窗口
  function maximizeWindow(id: string) {
    const win = windows.value.find((w) => w.id === id);
    if (win) {
      if (win.isMaximized) {
        if (win.prevBounds) {
          win.x = win.prevBounds.x;
          win.y = win.prevBounds.y;
          win.width = win.prevBounds.width;
          win.height = win.prevBounds.height;
          win.prevBounds = undefined;
        }
        win.isMaximized = false;
        logMessage('window', 'RESTORE_SIZE', `还原窗口大小: ${win.title}`);
      } else {
        win.prevBounds = {
          x: win.x,
          y: win.y,
          width: win.width,
          height: win.height,
        };
        win.isMaximized = true;
        logMessage('window', 'MAXIMIZE', `最大化窗口: ${win.title}`);
      }
      saveWindowState();

      // 触发应用最大化事件
      if (win.appId) {
        emit('app.maximize', {
          appId: win.appId,
          windowId: id,
          timestamp: Date.now(),
        });
      }
    }
  }

  // 聚焦窗口
  function focusWindow(id: string) {
    const win = windows.value.find((w) => w.id === id);
    if (win) {
      // 如果窗口被最小化，先恢复
      if (win.isMinimized) {
        win.isMinimized = false;
      }
      win.zIndex = ++maxZIndex.value;
      activeWindowId.value = id;
      logMessage('window', 'FOCUS', `聚焦窗口: ${win.title}`);
      saveWindowState();

      // 触发应用聚焦事件
      if (win.appId) {
        emit('app.focus', {
          appId: win.appId,
          windowId: id,
          timestamp: Date.now(),
        });
      }
    }
  }

  // 更新应用窗口大小
  function updateWindowForAppId(appId: string, width: number, height: number) {
    const win = getWindowForAppId(appId);
    if (win) {
      Object.assign(win, { width, height });
      logMessage('window', 'UPDATE', `更新窗口: ${win.title}`);
      saveWindowState();
    }
  }

  // 更新应用窗口大小
  function updateWindowForAppName(appName: string, width: number, height: number) {
    const win = getWindowForAppName(appName);
    if (win) {
      Object.assign(win, { width, height });
      logMessage('window', 'UPDATE', `更新窗口: ${win.title}`);
      saveWindowState();
    }
  }

  // 更新窗口
  function updateWindow(id: string, updates: Partial<OsWindow>) {
    const win = windows.value.find((w) => w.id === id);
    if (win) {
      Object.assign(win, updates);
      logMessage('window', 'UPDATE', `更新窗口: ${win.title}`);
      saveWindowState();
    }
  }

  // 恢复窗口
  function restoreWindow(id: string) {
    const win = windows.value.find((w) => w.id === id);
    if (win) {
      win.isMinimized = false;
      win.zIndex = ++maxZIndex.value;
      activeWindowId.value = id;
      logMessage('window', 'RESTORE', `恢复窗口: ${win.title}`);
      saveWindowState();
    }
  }

  // 聚焦现有窗口（通过窗口ID）
  function focusExistingWindow(windowId: string): boolean {
    const existingWin = getWindowForId(windowId);
    if (existingWin) {
      if (existingWin.isMinimized) {
        restoreWindow(existingWin.id);
      }
      focusWindow(existingWin.id);
      return true;
    }
    return false;
  }

  // 聚焦现有窗口（通过应用ID）
  function focusExistingWindowByAppId(appId: string, allowMultiple: boolean | undefined): OsWindow | null {
    const existing = getWindowForAppId(appId);
    if (existing && !allowMultiple) {
      if (existing.isMinimized) {
        existing.isMinimized = false;
      }
      focusWindow(existing.id);
      logMessage('window', 'FOCUS_EXISTING', `窗口已存在，切换到前台: ${existing.title}`);
      saveWindowState();
      return existing;
    }
    return null;
  }

  // 更新桌面图标位置
  function updateDesktopIcon(id: string, x: number, y: number) {
    const icon = desktopIcons.value.find((i) => i.id === id);
    if (icon) {
      icon.x = x;
      icon.y = y;
      saveDesktopIcons();
    }
  }

  // 批量添加桌面图标
  function addDesktopIcons(icons: DesktopIcon[]) {
    icons.forEach((icon) => {
      const existingIcon = desktopIcons.value.find((i) => i.id === icon.id);
      if (!existingIcon) {
        desktopIcons.value.push(icon);
      }
    });
    saveDesktopIcons();
  }

  // 移除桌面图标
  function removeDesktopIcon(id: string) {
    const index = desktopIcons.value.findIndex((icon) => icon.id === id);
    if (index > -1) {
      desktopIcons.value.splice(index, 1);
      saveDesktopIcons();
    }
  }

  // 关闭所有窗口
  function closeAllWindows() {
    windows.value = [];
    activeWindowId.value = null;
    saveWindowState();
  }

  // 根据 窗口ID 获取窗口
  function getWindowForId(id: string) {
    return windows.value.find((w) => w.id === id);
  }

  // 根据应用 ID 获取窗口
  function getWindowForAppId(appId: string) {
    return windows.value.find((w) => w.appId === appId);
  }

  // 根据应用名称 获取窗口
  function getWindowForAppName(appName: string) {
    return windows.value.find((w) => w.appName === appName);
  }

  // 生命周期
  onMounted(() => {
    loadWindowState();
    loadDesktopIcons();
  });

  // 定期保存状态
  const saveInterval = setInterval(saveWindowState, 5000);

  onUnmounted(() => {
    clearInterval(saveInterval);
    saveWindowState();
    saveDesktopIcons();
  });

  return {
    windows,
    activeWindowId,
    activeWindow,
    visibleWindows,
    desktopIcons,
    openWindow,
    closeWindow,
    minimizeWindow,
    maximizeWindow,
    focusWindow,
    updateWindow,
    updateWindowForAppId,
    updateWindowForAppName,
    restoreWindow,
    focusExistingWindow,
    focusExistingWindowByAppId,
    updateDesktopIcon,
    addDesktopIcons,
    removeDesktopIcon,
    closeAllWindows,
    getWindowForId,
    getWindowForAppId,
    getWindowForAppName,
  };
});
