import { defineStore } from 'pinia';
import { ref, onMounted } from 'vue';
import type { OsApp, AppConfig } from '/@/types';
import { getAPI } from '/@/utils/axios-utils';
import { SysMenuApi } from '/@/api-services/_system/api';
import { useOsLogsStore } from './os.logs';
import { useOsSettingsStore } from './os.settings';

// 创建菜单 API 实例
const menuApi = getAPI(SysMenuApi);

// 日志辅助函数
function logMessage(category: string, action: string, details: string) {
  const logsStore = useOsLogsStore();
  logsStore.addLog(category as any, action, details);
}

export const useOsAppsStore = defineStore('os.apps', () => {
  // 获取设置 store
  const settingsStore = useOsSettingsStore();

  // 应用列表（包含系统应用和从 API 加载的应用）
  const apps = ref<OsApp[]>([
    {
      id: 'finder',
      name: 'Finder',
      appName: 'Finder',
      icon: 'finder',
      type: 'app',
      path: 'finder',
      component: 'FinderApp',
      description: '文件管理器',
      lazy: true,
      showOnDesktop: false,
      showOnDock: true,
    },
    {
      id: 'settings',
      name: '系统设置',
      appName: 'Settings',
      icon: 'settings',
      type: 'app',
      path: 'settings',
      component: 'SettingsApp',
      description: '系统偏好设置',
      lazy: true,
      showOnDesktop: false,
      showOnDock: true,
    },
    {
      id: 'workflow',
      name: '审批',
      appName: 'Workflow',
      icon: 'workflow',
      type: 'app',
      path: 'workflow',
      component: 'WorkflowApp',
      description: '工作流审批',
      lazy: true,
      showOnDesktop: true,
      showOnDock: true,
    },
    {
      id: 'terminal',
      name: '终端',
      appName: 'Terminal',
      icon: 'terminal',
      type: 'app',
      path: 'terminal',
      component: 'TerminalApp',
      description: '命令行终端',
      lazy: true,
      showOnDesktop: true,
      showOnDock: true,
    },
    // 工具应用
    {
      id: 'image-viewer',
      name: '图片查看器',
      appName: 'ImageViewer',
      icon: 'file-image',
      type: 'tools',
      component: 'ImageViewer',
      description: '查看和编辑图片',
      lazy: true,
      showOnDesktop: true,
      showOnDock: false,
    },
    {
      id: 'pdf-viewer',
      name: 'PDF 查看器',
      appName: 'PdfViewer',
      icon: 'file-pdf',
      type: 'tools',
      component: 'PdfViewer',
      description: '查看 PDF 文件',
      lazy: true,
      showOnDesktop: true,
      showOnDock: false,
    },
    {
      id: 'text-editor',
      name: '文本编辑器',
      appName: 'TextEditor',
      icon: 'file-text',
      type: 'tools',
      component: 'TextEditor',
      description: '编辑文本文件',
      lazy: true,
      showOnDesktop: true,
      showOnDock: false,
    },
    {
      id: 'markdown-editor',
      name: 'MD 编辑器',
      appName: 'MarkdownEditor',
      icon: 'file-text',
      type: 'tools',
      component: 'MarkdownEditor',
      description: '编辑 Markdown 文件',
      lazy: true,
      showOnDesktop: true,
      showOnDock: false,
    },
    {
      id: 'print-app',
      name: '打印管理',
      appName: 'PrintApp',
      icon: 'file-text',
      type: 'app',
      path: 'print',
      component: 'PrintApp',
      description: '打印管理',
      lazy: true,
      permission: 'sysPrint/page',
      showOnDesktop: true,
      showOnDock: false,
    },
    {
      id: 'chat-app',
      name: '消息',
      appName: 'ChatApp',
      icon: 'file-text',
      type: 'app',
      path: 'chat',
      component: 'ChatApp',
      description: '消息通知',
      lazy: true,
      showOnDesktop: true,
      showOnDock: true,
    },
    {
      id: 'widget-config',
      name: '挂件配置',
      appName: 'WidgetConfigDialog',
      icon: 'settings',
      type: 'custom',
      path: 'widgets',
      component: 'WidgetConfigDialog',
      description: '挂件配置对话框',
      lazy: true,
      showOnDesktop: false,
      showOnDock: false,
    },
  ]);

  // 动态App配置
  const appConfigs = ref<Map<string, AppConfig>>(new Map());

  // 加载App配置
  async function loadAppConfigs(configUrl?: string) {
    if (!configUrl) return;

    try {
      const response = await fetch(configUrl);
      const configs: AppConfig[] = await response.json();

      configs.forEach((config) => {
        if (config.enabled !== false) {
          appConfigs.value.set(config.id, config);
          // 添加到应用列表
          if (!apps.value.find((a) => a.id === config.id)) {
            apps.value.push({
              id: config.id,
              name: config.name,
              appName: config.appName || '',
              icon: config.icon,
              type: 'dynamic',
              path: config.path || '',
              component: 'DynamicApp',
              description: config.description,
            });
          }
        }
      });

      logMessage('system', 'LOAD_CONFIGS', `加载了 ${configs.length} 个App配置`);
    } catch (e) {
      console.error('Failed to load app configs:', e);
      logMessage('system', 'LOAD_CONFIGS_ERROR', '加载App配置失败');
    }
  }

  // 获取App配置
  function getAppConfig(appId: string): AppConfig | undefined {
    return appConfigs.value.get(appId);
  }

  // 添加自定义App配置
  function addAppConfig(config: AppConfig) {
    appConfigs.value.set(config.id, config);
    if (!apps.value.find((a) => a.id === config.id)) {
      apps.value.push({
        id: config.id,
        name: config.name,
        appName: config.appName || '',
        icon: config.icon,
        type: 'dynamic',
        path: config.path || '',
        component: 'DynamicApp',
        description: config.description,
      });
    }
    logMessage('system', 'ADD_CONFIG', `添加App配置: ${config.name}`);
  }

  // 移除App配置
  function removeAppConfig(appId: string) {
    appConfigs.value.delete(appId);
    const index = apps.value.findIndex((a) => a.id === appId);
    if (index > -1) {
      apps.value.splice(index, 1);
    }
    logMessage('system', 'REMOVE_CONFIG', `移除App配置: ${appId}`);
  }

  // 根据ID获取应用（包括文件夹内的应用，支持嵌套文件夹）
  function getAppById(id: string): OsApp | null {
    // 递归查找函数
    function findAppInFolder(folder: OsApp): OsApp | null {
      // 检查当前文件夹的子应用
      if (folder.type === 'folder' && folder.children) {
        for (const child of folder.children) {
          if (child.id === id) {
            return child;
          }
          // 如果子项也是文件夹，递归查找
          if (child.type === 'folder' && child.children) {
            const found = findAppInFolder(child);
            if (found) return found;
          }
        }
      }
      return null;
    }

    // 先在顶级应用中查找
    let app = apps.value.find((a) => a.id === id) as OsApp | null;

    // 如果没找到，在所有文件夹中递归查找
    if (!app) {
      for (const folder of apps.value) {
        app = findAppInFolder(folder);
        if (app) break;
      }
    }

    // console.log('获取应用:', id, app);
    return app;
  }

  // 获取启用的App列表（用于Dock栏显示）
  function getEnabledApps(): OsApp[] {
    return apps.value.filter((app) => {
      const config = appConfigs.value.get(app.id);
      return !config || config.enabled !== false;
    });
  }

  // 从后端菜单加载应用
  async function loadAppsFromMenu() {
    try {
      // 获取登录菜单树
      const response = await menuApi.apiSysMenuLoginMenuTreeGet();
      const menuData = response.data?.result;

      if (menuData && Array.isArray(menuData)) {
        // 转换菜单为应用
        const menuApps = convertMenuToApps(menuData);

        // 合并到现有应用列表
        menuApps.forEach((app) => {
          if (!apps.value.find((a) => a.id === app.id)) {
            apps.value.push(app);
          }
        });
        logMessage('system', 'LOAD_APPS_FROM_MENU', `从菜单加载了 ${menuApps.length} 个应用`);
      } else {
        logMessage('system', 'LOAD_APPS_FROM_MENU', '菜单数据为空或格式不正确');
      }
    } catch (error) {
      logMessage('system', 'LOAD_APPS_FROM_MENU_ERROR', '从菜单加载应用失败');
    }
  }

  // 将菜单转换为应用
  function convertMenuToApps(menuItems: any[]): OsApp[] {
    const result: OsApp[] = [];

    function processMenuItem(item: any): OsApp | null {
      // 处理子菜单
      const children: OsApp[] = [];
      if (item.children && Array.isArray(item.children)) {
        item.children.forEach((child: any) => {
          const processedChild = processMenuItem(child);
          if (processedChild) {
            children.push(processedChild);
          }
        });
      }

      // 处理菜单类型
      if (item.type === 1) {
        const folderId = item.name;
        const folder: OsApp = {
          id: folderId,
          name: item.i18nName || item.title || item.name || '未命名文件夹',
          appName: '',
          icon: item.icon || item.iconName || item.iconUrl || 'folder',
          path: 'folder',
          component: 'FolderApp',
          description: item.i18nName || item.title || item.name || '无描述',
          type: 'folder',
          children: children,
        };
        result.push(folder);
        return folder;
      } else if (item.type === 2 && item.component && item.component.split('/').length > 1) {
        const appId = item.name;
        const appName = appId.charAt(0).toUpperCase() + appId.slice(1);
        const app: OsApp = {
          id: appId,
          name: item.i18nName || item.title || item.name || '未命名应用',
          appName: appName,
          icon: item.icon || item.iconName || item.iconUrl || 'folder',
          path: 'dynamic',
          component: 'DynamicApp',
          description: item.i18nName || item.title || item.name || '无描述',
          type: 'dynamic',
        };
        // 构建基本的 API 配置
        const appConfig: AppConfig = {
          id: appId,
          name: app.name,
          appName: appName,
          icon: app.icon,
          description: app.description,
          enabled: true,
          path: 'dynamic',
          component: 'DynamicApp',
          api: {
            list: `api${appName}ListPost`,
            page: `api${appName}PagePost`,
            add: `api${appName}AddPost`,
            update: `api${appName}UpdatePost`,
            delete: `api${appName}DeletePost`,
          },
          // 从菜单项中读取 columns 配置，如果没有则使用默认配置
          columns: item.columns || [],
        };

        // 添加到应用配置
        appConfigs.value.set(appId, appConfig);
        // console.log('创建应用:', app);
        return app;
      } else {
        // 其他类型的菜单，打印信息
        // console.log('跳过菜单项（类型或组件不匹配）:', item.type, item.component, item);
        return null;
      }
    }

    menuItems.forEach(processMenuItem);
    // console.log('菜单转换结果:', result);
    return result;
  }

  // 添加应用
  function addApp(app: OsApp) {
    if (!apps.value.find((a) => a.id === app.id)) {
      apps.value.push(app);
      logMessage('system', 'ADD_APP', `添加应用: ${app.name}`);
    }
  }

  // 移除应用
  function removeApp(appId: string) {
    const index = apps.value.findIndex((a) => a.id === appId);
    if (index > -1) {
      apps.value.splice(index, 1);
      logMessage('system', 'REMOVE_APP', `移除应用: ${appId}`);
    }
  }

  // 切换应用启用/禁用状态
  function toggleApp(appId: string) {
    const app = apps.value.find((a) => a.id === appId);
    if (app) {
      app.disabled = !app.disabled;
      logMessage('system', 'TOGGLE_APP', `${app.disabled ? '禁用' : '启用'}应用: ${app.name}`);
    }
  }

  // 更新应用
  function updateApp(appId: string, updates: Partial<OsApp>) {
    const app = apps.value.find((a) => a.id === appId);
    if (app) {
      Object.assign(app, updates);
      logMessage('system', 'UPDATE_APP', `更新应用: ${app.name}`);
    }
  }

  // 生命周期
  onMounted(async () => {
    // 从后端菜单加载应用
    const appsSettings = settingsStore.systemSettings.apps || { loadAppsFromMenu: false };
    if (appsSettings.loadAppsFromMenu) {
      await loadAppsFromMenu();
    }
  });

  return {
    // Apps
    apps,
    appConfigs,
    loadAppConfigs,
    getAppConfig,
    addAppConfig,
    removeAppConfig,
    getAppById,
    getEnabledApps,
    loadAppsFromMenu,
    addApp,
    removeApp,
    toggleApp,
    updateApp,
  };
});
