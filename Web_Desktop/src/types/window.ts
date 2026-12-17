/**
 * 窗口相关类型定义
 */

export interface WindowOptions {
  width?: number;
  height?: number;
  x?: number | 'center';
  y?: number | 'center';
  minWidth?: number;
  minHeight?: number;
  title?: string;
  windowParams?: Record<string, any>;
  [key: string]: any;
}

export interface AppConfig extends Partial<OsApp> {
  id: string;
  name: string;
}

/**
 * 窗口类型接口
 */
export interface OsWindow {
  id: string;
  title: string;
  icon?: string;
  type?: 'app' | 'folder' | 'apps' | 'tools' | 'dynamic' | 'custom';
  path?: string;
  component?: string;
  appId: string;
  appName?: string;
  x: number;
  y: number;
  width: number;
  height: number;
  minWidth: number;
  minHeight: number;
  zIndex: number;
  isMinimized: boolean;
  isMaximized: boolean;
  isFullscreen: boolean;
  windowParams?: Record<string, any>;
  prevBounds?: {
    x: number;
    y: number;
    width: number;
    height: number;
  };
}

/**
 * 应用类型接口
 */
export interface OsApp {
  id: string;
  name: string;
  appName: string;
  icon: string;
  type?: 'app' | 'folder' | 'apps' | 'tools' | 'dynamic' | 'custom';
  component?: string;
  description?: string;
  children?: OsApp[];
  lazy?: boolean;
  disabled?: boolean;
  category?: string;
  path?: string;
  permission?: string;
  showOnDesktop?: boolean;
  showOnDock?: boolean;
}

/**
 * 桌面图标接口
 */
export interface DesktopIcon {
  id: string;
  name: string;
  icon: string;
  appId: string;
  x: number;
  y: number;
}

/**
 * 侧边栏导航项接口
 */
export interface SidebarItem {
  id: string;
  name: string;
  icon: string;
  path: string;
  children?: SidebarItem[];
}
