import { useOsWindowsStore } from '/@/stores/os.windows';
import type { OsApp } from '/@/types';

const windowsStore = useOsWindowsStore();

const DEFAULT_WIDTH = 900;
const DEFAULT_HEIGHT = 600;
const MIN_WIDTH = 400;
const MIN_HEIGHT = 300;

export interface WindowOpenOptions {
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

export function openWindow(app: OsApp, options?: WindowOpenOptions) {
  const currentWindows = windowsStore.windows.length;

  let x = options?.x ?? 100 + currentWindows * 30;
  let y = options?.y ?? 60 + currentWindows * 30;

  if (x === 'center') {
    x = Math.round((window.innerWidth - (options?.width ?? DEFAULT_WIDTH)) / 2);
  }
  if (y === 'center') {
    y = Math.round((window.innerHeight - (options?.height ?? DEFAULT_HEIGHT)) / 2);
  }

  const windowOptions = {
    x: x as number,
    y: y as number,
    width: options?.width ?? DEFAULT_WIDTH,
    height: options?.height ?? DEFAULT_HEIGHT,
    minWidth: options?.minWidth ?? MIN_WIDTH,
    minHeight: options?.minHeight ?? MIN_HEIGHT,
    windowParams: options?.windowParams,
  };

  return windowsStore.openWindow(app, windowOptions);
}

export function openModalWindow(app: OsApp, options?: WindowOpenOptions) {
  const mergedOptions: WindowOpenOptions = {
    width: 500,
    height: 400,
    x: 'center',
    y: 'center',
    ...options,
  };

  return openWindow(app, mergedOptions);
}

export function openLargeWindow(app: OsApp, options?: WindowOpenOptions) {
  const mergedOptions: WindowOpenOptions = {
    width: 1200,
    height: 800,
    ...options,
  };

  return openWindow(app, mergedOptions);
}

export function openEditorWindow(app: OsApp, options?: WindowOpenOptions) {
  const mergedOptions: WindowOpenOptions = {
    width: 1000,
    height: 700,
    ...options,
  };

  return openWindow(app, mergedOptions);
}

export function openPrintPreviewWindow(templateId: string | number, options?: WindowOpenOptions) {
  const app: OsApp = {
    id: `print-preview-${templateId}`,
    name: '打印模板预览',
    appName: 'print-preview',
    icon: 'print',
    component: 'preview',
    type: 'app',
  };

  const mergedOptions: WindowOpenOptions = {
    width: 880,
    height: 700,
    ...options,
  };

  return openWindow(app, mergedOptions);
}

export function openPrintEditWindow(templateId?: string | number, options?: WindowOpenOptions) {
  const app: OsApp = {
    id: templateId ? `print-edit-${templateId}` : 'print-edit',
    name: '打印模板编辑',
    appName: 'print-edit',
    icon: 'print',
    component: 'editPrint',
    type: 'apps',
  };

  const mergedOptions: WindowOpenOptions = {
    width: 1345,
    height: 750,
    ...options,
  };

  return openWindow(app, mergedOptions);
}

export function openWorkflowApproveWindow(instanceId?: string, taskId?: string, options?: WindowOpenOptions) {
  const id = instanceId ? `workflow-approve-${instanceId}` : taskId ? `workflow-approve-${taskId}` : 'workflow-approve';

  const app: OsApp = {
    id,
    name: '工作流审批',
    appName: 'workflow-approve',
    icon: 'check-circle',
    path: 'workflow',
    component: 'WorkflowApproveApp',
    type: 'apps',
  };

  const mergedOptions: WindowOpenOptions = {
    width: 700,
    height: 600,
    ...options,
  };

  return openWindow(app, mergedOptions);
}
