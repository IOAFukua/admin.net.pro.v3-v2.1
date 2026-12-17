import { computed, defineAsyncComponent } from 'vue';
import type { OsWindow } from '/@/types';

/**
 * 窗口组件加载功能的组合式函数
 * @param window 窗口对象
 * @returns 当前组件
 */
export function useWindowComponent(window: OsWindow) {
  /**
   * 动态组件加载函数
   * @param window 窗口对象
   * @returns 组件
   */
  function loadComponent(window: OsWindow) {
    switch (window.appName) {
      case 'print-edit':
        return defineAsyncComponent(() => import(`./../views/apps/print/component/editPrint.vue`));
      case 'print-preview':
        return defineAsyncComponent(() => import(`./../views/apps/print/component/hiprint/preview.vue`));
    }

    // 处理 widget 配置
    if (window.appId === 'widget-config') {
      return defineAsyncComponent(() => import(`./../components/widgets/${window.component}.vue`));
    }

    // 对于简单文件名，根据类型构建路径
    switch (window.type) {
      case 'app':
        return defineAsyncComponent(() => import(`./../views/apps/${window.path}/${window.component}.vue`));
      case 'tools':
        return defineAsyncComponent(() => import(`./../views/tools/${window.component}.vue`));
      case 'dynamic':
        return defineAsyncComponent(() => import(`./../views/apps/dynamic/DynamicApp.vue`));
      case 'custom':
        return defineAsyncComponent(() => import(`./../views/${window.path}/${window.component}.vue`));
    }

    return defineAsyncComponent(() => import(`./../views/apps/dynamic/DynamicApp.vue`));
  }

  /**
   * 当前组件
   */
  const currentComponent = computed(() => {
    return loadComponent(window);
  });

  return {
    currentComponent,
  };
}
