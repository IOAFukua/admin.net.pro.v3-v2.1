import { type Ref } from 'vue';
import { useOsWindowsStore } from '/@/stores/os.windows';
import type { OsWindow } from '/@/types';

/**
 * 窗口操作功能的组合式函数
 * @param window 窗口对象
 * @param windowRef 窗口DOM引用
 * @returns 窗口操作相关的方法
 */
export function useWindowOperations(window: OsWindow, windowRef: Ref<HTMLElement | null>) {
  const windowsStore = useOsWindowsStore();

  /**
   * 关闭窗口
   */
  function closeWindow() {
    // 添加关闭动画
    if (windowRef.value) {
      windowRef.value.style.transition = 'all 0.3s ease-out';
      windowRef.value.style.opacity = '0';
      windowRef.value.style.transform = 'scale(0.95) translateY(20px)';

      setTimeout(() => {
        windowsStore.closeWindow(window.id);
      }, 300);
    } else {
      windowsStore.closeWindow(window.id);
    }
  }

  /**
   * 最小化窗口
   */
  function minimizeWindow() {
    // 添加最小化动画
    if (windowRef.value) {
      windowRef.value.style.transition = 'all 0.2s ease-out';
      windowRef.value.style.opacity = '0';
      windowRef.value.style.transform = 'scale(0.8) translateY(100px)';

      setTimeout(() => {
        windowsStore.minimizeWindow(window.id);
      }, 200);
    } else {
      windowsStore.minimizeWindow(window.id);
    }
  }

  /**
   * 最大化/还原窗口
   */
  function maximizeWindow() {
    // 添加最大化/还原动画
    if (windowRef.value) {
      windowRef.value.style.transition = 'all 0.2s ease-out';

      setTimeout(() => {
        windowsStore.maximizeWindow(window.id);
      }, 50);
    } else {
      windowsStore.maximizeWindow(window.id);
    }
  }

  /**
   * 聚焦窗口
   */
  function handleFocus() {
    windowsStore.focusWindow(window.id);
  }

  return {
    closeWindow,
    minimizeWindow,
    maximizeWindow,
    handleFocus,
  };
}
