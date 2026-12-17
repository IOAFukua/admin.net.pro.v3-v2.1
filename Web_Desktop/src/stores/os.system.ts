import { defineStore } from 'pinia';
import { ref, onMounted, onUnmounted } from 'vue';
import type { AppConfig, OsApp } from '/@/types';
import { useOsAppsStore } from './os.apps';
import { useOsWindowsStore } from './os.windows';
import { useOsLogsStore } from './os.logs';
import { useOsAuthStore } from './os.auth';

// 日志辅助函数
function logMessage(category: string, action: string, details: string) {
  const logsStore = useOsLogsStore();
  logsStore.addLog(category as any, action, details);
}

export const useOsSystemStore = defineStore('os.system', () => {
  // 窗口管理器状态
  const isWindowManagerVisible = ref(false);

  // 关于窗口状态
  const isAboutWindowVisible = ref(false);

  // 显示窗口管理器
  function showWindowManager() {
    isWindowManagerVisible.value = true;
    logMessage('system', 'WINDOW_MANAGER_SHOW', '显示窗口管理器');
  }

  // 隐藏窗口管理器
  function hideWindowManager() {
    isWindowManagerVisible.value = false;
    logMessage('system', 'WINDOW_MANAGER_HIDE', '隐藏窗口管理器');
  }

  // 显示关于窗口
  function showAboutWindow() {
    isAboutWindowVisible.value = true;
    logMessage('system', 'ABOUT_WINDOW_SHOW', '显示关于窗口');
  }

  // 隐藏关于窗口
  function hideAboutWindow() {
    isAboutWindowVisible.value = false;
    logMessage('system', 'ABOUT_WINDOW_HIDE', '隐藏关于窗口');
  }

  // 打开应用
  function openApp(appId: string, isFolder = false) {
    const appsStore = useOsAppsStore();
    const windowsStore = useOsWindowsStore();

    let app = appsStore.getAppById(appId);
    // 如果找不到应用，创建一个默认的应用配置
    if (!app) {
      // 提取应用类型，用于映射到对应的 API
      let appType = appId;
      const appName = appId.charAt(0).toUpperCase() + appId.slice(1);

      // 处理 system- 前缀，转换为 sys-
      if (appType.startsWith('system-')) {
        appType = appType.replace(/^system-/, 'sys-');
      }

      // 创建默认应用
      app = {
        id: appId,
        name: appId.replace(/-/g, ' '),
        appName: appName,
        icon: 'folder',
        path: 'dynamic',
        component: 'DynamicApp',
        description: '默认应用',
        type: 'app',
      };

      const appConfig: AppConfig = {
        id: appId,
        name: app.name,
        appName: app.appName,
        icon: app.icon,
        description: app.description,
        enabled: true,
        path: 'dynamic',
        component: 'DynamicApp',
        api: {
          page: `api${appName}PagePost`,
          list: `api${appName}ListPost`,
          add: `api${appName}AddPost`,
          update: `api${appName}UpdatePost`,
          delete: `api${appName}DeletePost`,
        },
        columns: [],
        permissions: {
          add: `${appType}:add`,
          update: `${appType}:update`,
          delete: `${appType}:delete`,
          export: `${appType}:export`,
        },
      };

      // 添加到应用配置
      appsStore.addAppConfig(appConfig);
    }

    if (app) {
      if (app.type === 'folder' && !isFolder) {
        // 切换文件夹展开/折叠状态
        toggleFolder(appId);
      } else {
        // 准备窗口选项
        const windowOptions = {
          x: 100,
          y: 100,
          width: 800,
          height: 600,
          minWidth: 600,
          minHeight: 400,
        };

        // 如果是文件夹，根据子应用数量调整窗口大小
        if (app.type === 'folder') {
          const childCount = app.children?.length || 0;
          const appsPerRow = 4;
          const rows = Math.ceil(childCount / appsPerRow);
          windowOptions.width = Math.min(Math.max(appsPerRow * 120 + 40, 600), 1000);
          windowOptions.height = Math.min(Math.max(rows * 140 + 100, 400), 800);
        }

        windowsStore.openWindow(app, windowOptions);
      }
    }
  }

  // 启动应用
  function launchApp(app: OsApp) {
    const windowsStore = useOsWindowsStore();
    windowsStore.openWindow(app);
    logMessage('system', 'APP_LAUNCH', `启动应用: ${app.name}`);
  }

  // 检查应用是否运行
  function isAppRunning(appId: string) {
    const windowsStore = useOsWindowsStore();
    return windowsStore.windows.some((w) => w.appId === appId);
  }

  // 检查应用是否激活
  function isAppActive(appId: string) {
    const windowsStore = useOsWindowsStore();
    return windowsStore.activeWindow?.appId === appId && windowsStore.activeWindow?.isMinimized === false;
  }

  // 最小化应用
  function minimizeApp(appId: string) {
    const windowsStore = useOsWindowsStore();

    const win = windowsStore.windows.find((w) => w.appId === appId && !w.isMinimized);
    if (win) {
      windowsStore.minimizeWindow(win.id);
    } else {
      const minimizedWin = windowsStore.windows.find((w) => w.appId === appId && w.isMinimized);
      if (minimizedWin) {
        windowsStore.restoreWindow(minimizedWin.id);
      }
    }
  }

  // 文件夹展开状态
  const expandedFolders = ref<Set<string>>(new Set());

  // 切换文件夹展开/折叠状态
  function toggleFolder(appId: string) {
    if (expandedFolders.value.has(appId)) {
      expandedFolders.value.delete(appId);
    } else {
      expandedFolders.value.add(appId);
    }
  }

  // 关闭所有展开的文件夹
  function closeAllFolders() {
    expandedFolders.value.clear();
  }

  // 检查点击是否在文件夹或其子元素上
  function isClickOnFolder(event: MouseEvent, folderId: string) {
    const target = event.target as HTMLElement;
    return target.closest(`[data-folder-id="${folderId}"]`) !== null;
  }

  // 获取文件夹内的应用数量
  function getFolderAppCount(folderId: string) {
    const appsStore = useOsAppsStore();
    const app = appsStore.getAppById(folderId);
    return app?.children?.length || 0;
  }

  // 处理菜单点击事件
  function handleMenuItemClick(event: CustomEvent) {
    const { item } = event.detail;
    const authStore = useOsAuthStore();
    const appsStore = useOsAppsStore();
    const windowsStore = useOsWindowsStore();
    const logsStore = useOsLogsStore();

    // 处理特定菜单项
    switch (item.id ?? item.action) {
      case 'logout':
        authStore.logout();
        break;
      case 'system-settings':
        const app = appsStore.apps.find((a) => a.id === 'settings');
        if (app) windowsStore.openWindow(app);
        break;
      case 'window-manager':
        showWindowManager();
        break;
      case 'about-webos':
        showAboutWindow();
        break;
      case 'sleep':
        // 模拟睡眠功能
        logsStore.addLog('system', 'SLEEP', '系统进入睡眠模式');
        alert('系统进入睡眠模式');
        break;
      case 'restart':
        // 模拟重新启动功能
        if (confirm('确定要重新启动系统吗？')) {
          logsStore.addLog('system', 'RESTART', '系统正在重新启动');
          alert('系统正在重新启动...');
        }
        break;
      case 'shutdown':
        // 模拟关机功能
        if (confirm('确定要关闭系统吗？')) {
          logsStore.addLog('system', 'SHUTDOWN', '系统正在关闭');
          alert('系统正在关闭...');
        }
        break;
      case 'lock-screen':
        // 模拟锁定屏幕功能
        logsStore.addLog('system', 'LOCK_SCREEN', '屏幕已锁定');
        alert('屏幕已锁定');
        break;
      case 'about-finder':
        // 显示关于 Finder 对话框
        logsStore.addLog('system', 'ABOUT_FINDER', '显示关于 Finder 对话框');
        alert('Finder v1.0.0\n\n文件管理器\n\n© 2026 WebOS Team');
        break;
      case 'exit-finder':
        // 退出 Finder
        logsStore.addLog('system', 'EXIT_FINDER', '退出 Finder');
        alert('Finder 已退出');
        break;
      case 'new':
        // 新建文件或文件夹
        logsStore.addLog('system', 'NEW_FILE', '新建文件');
        alert('新建文件');
        break;
      case 'open':
        // 打开文件或文件夹
        logsStore.addLog('system', 'OPEN_FILE', '打开文件');
        alert('打开文件');
        break;
      case 'close-window':
        // 关闭当前窗口
        if (windowsStore.activeWindow) {
          logsStore.addLog('window', 'CLOSE', `关闭窗口: ${windowsStore.activeWindow.title}`);
          windowsStore.closeWindow(windowsStore.activeWindow.id);
        }
        break;
      case 'undo':
        // 撤销操作
        logsStore.addLog('system', 'UNDO', '撤销操作');
        alert('撤销操作');
        break;
      case 'redo':
        // 重做操作
        logsStore.addLog('system', 'REDO', '重做操作');
        alert('重做操作');
        break;
      case 'cut':
        // 剪切操作
        logsStore.addLog('system', 'CUT', '剪切操作');
        alert('剪切操作');
        break;
      case 'copy':
        // 拷贝操作
        logsStore.addLog('system', 'COPY', '拷贝操作');
        alert('拷贝操作');
        break;
      case 'paste':
        // 粘贴操作
        logsStore.addLog('system', 'PASTE', '粘贴操作');
        alert('粘贴操作');
        break;
      case 'view-icons':
        // 切换到图标视图
        logsStore.addLog('system', 'VIEW_ICONS', '切换到图标视图');
        alert('切换到图标视图');
        break;
      case 'view-list':
        // 切换到列表视图
        logsStore.addLog('system', 'VIEW_LIST', '切换到列表视图');
        alert('切换到列表视图');
        break;
      case 'fullscreen':
        // 进入全屏幕模式
        logsStore.addLog('system', 'FULLSCREEN', '进入全屏幕模式');
        alert('进入全屏幕模式');
        break;
      case 'minimize':
        // 最小化当前窗口
        if (windowsStore.activeWindow) {
          logsStore.addLog('window', 'MINIMIZE', `最小化窗口: ${windowsStore.activeWindow.title}`);
          windowsStore.minimizeWindow(windowsStore.activeWindow.id);
        }
        break;
      case 'zoom':
        // 缩放当前窗口
        if (windowsStore.activeWindow) {
          logsStore.addLog('window', 'MAXIMIZE', `缩放窗口: ${windowsStore.activeWindow.title}`);
          windowsStore.maximizeWindow(windowsStore.activeWindow.id);
        }
        break;
      case 'help':
        // 显示帮助
        logsStore.addLog('system', 'HELP', '显示帮助');
        alert('帮助内容');
        break;
      default:
        if (item.action) {
          // 处理带 action 的菜单项
          const activeWindow = windowsStore.windows.find((w) => w.id === windowsStore.activeWindowId);
          if (activeWindow) {
            logsStore.addLog('app', 'ACTION', `执行应用操作: ${item.action} 窗口: ${activeWindow.title}`);
            // 触发窗口的自定义事件
            const event = new CustomEvent(`app-action-${activeWindow.id}`, {
              detail: { action: item.action, windowId: activeWindow.id, appId: activeWindow.appId },
            });
            window.dispatchEvent(event);
          }
        }
        break;
    }
  }

  // 监听菜单点击事件
  onMounted(() => {
    window.addEventListener('menu-item-click', handleMenuItemClick as any);
  });

  // 移除菜单点击事件监听器
  onUnmounted(() => {
    window.removeEventListener('menu-item-click', handleMenuItemClick as any);
  });

  return {
    // 窗口管理器状态
    isWindowManagerVisible,
    isAboutWindowVisible,

    // 窗口管理器方法
    showWindowManager,
    hideWindowManager,

    // 关于窗口方法
    showAboutWindow,
    hideAboutWindow,

    // 应用管理方法
    openApp,
    launchApp,
    isAppRunning,
    isAppActive,
    minimizeApp,

    // 文件夹管理方法
    expandedFolders,
    toggleFolder,
    closeAllFolders,
    isClickOnFolder,
    getFolderAppCount,
  };
});
