// 事件相关类型定义

// 事件数据类型定义
export interface EventData {
  // UI 交互事件数据
  'ui.click': {
    target: string;
    x: number;
    y: number;
    button: number;
  };

  'ui.hover': {
    target: string;
    x: number;
    y: number;
  };

  'ui.focus': {
    target: string;
  };

  'ui.blur': {
    target: string;
  };

  'ui.resize': {
    width: number;
    height: number;
  };

  'ui.scroll': {
    x: number;
    y: number;
  };

  // 用户行为事件数据
  'user.login': {
    userId: string;
    username: string;
    timestamp: number;
  };

  'user.logout': {
    userId: string;
    timestamp: number;
  };

  'user.register': {
    userId: string;
    username: string;
    email: string;
    timestamp: number;
  };

  'user.profile.update': {
    userId: string;
    updates: Record<string, any>;
    timestamp: number;
  };

  'user.preference.change': {
    userId: string;
    preference: string;
    value: any;
    timestamp: number;
  };

  // 状态同步事件数据
  'state.app.update': {
    appId: string;
    changes: Record<string, any>;
  };

  'state.window.update': {
    windowId: string;
    changes: Record<string, any>;
  };

  'state.desktop.update': {
    changes: Record<string, any>;
  };

  'state.settings.update': {
    key: string;
    value: any;
  };

  // 路由页面事件数据
  'route.change': {
    from: string;
    to: string;
    params: Record<string, any>;
  };

  'route.beforeChange': {
    from: string;
    to: string;
    params: Record<string, any>;
    cancel: () => void;
  };

  'route.afterChange': {
    from: string;
    to: string;
    params: Record<string, any>;
  };

  'page.load': {
    page: string;
    params: Record<string, any>;
    timestamp: number;
  };

  'page.unload': {
    page: string;
    timestamp: number;
  };

  'page.error': {
    page: string;
    error: string;
    timestamp: number;
  };

  // 应用事件数据
  'app.open': {
    appId: string;
    windowId: string;
    timestamp: number;
  };

  'app.close': {
    appId: string;
    windowId: string;
    timestamp: number;
  };

  'app.minimize': {
    appId: string;
    windowId: string;
    timestamp: number;
  };

  'app.maximize': {
    appId: string;
    windowId: string;
    timestamp: number;
  };

  'app.focus': {
    appId: string;
    windowId: string;
    timestamp: number;
  };

  'app.blur': {
    appId: string;
    windowId: string;
    timestamp: number;
  };

  // 系统事件数据
  'system.boot': {
    timestamp: number;
    version: string;
  };

  'system.shutdown': {
    timestamp: number;
    reason: string;
  };

  'system.sleep': {
    timestamp: number;
  };

  'system.wake': {
    timestamp: number;
  };

  'system.error': {
    message: string;
    stack?: string;
    timestamp: number;
  };

  'system.warning': {
    message: string;
    timestamp: number;
  };

  'system.info': {
    message: string;
    timestamp: number;
  };

  // 自定义事件数据
  [key: string]: any;
}

// 事件处理函数类型
export type EventHandler<T extends keyof EventData> = (data: EventData[T]) => void;

// 事件类型
export type EventType = keyof EventData | string;
