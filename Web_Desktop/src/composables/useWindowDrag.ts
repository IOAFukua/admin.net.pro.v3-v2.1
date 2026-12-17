import { ref, computed } from 'vue';
import type { OsWindow } from '/@/types';
import { useOsWindowsStore } from '/@/stores/os.windows';

/**
 * 窗口拖拽功能的组合式函数
 *
 * 提供窗口拖拽、样式计算等功能，支持窗口的拖动、最大化、全屏等状态
 *
 * @param {OsWindow} window 窗口对象
 * @returns {Object} 拖拽相关的状态和方法
 * @returns {Ref<boolean>} returns.isDragging 是否正在拖拽
 * @returns {Function} returns.startDrag 开始拖拽的方法
 * @returns {Function} returns.stopDrag 停止拖拽的方法
 * @returns {ComputedRef<Object>} returns.windowStyle 窗口样式计算结果
 */
export function useWindowDrag(window: OsWindow) {
  const windowsStore = useOsWindowsStore();
  const isDragging = ref(false);
  const dragOffset = ref({ x: 0, y: 0 });
  const localPosition = ref({ x: window.x, y: window.y });

  /**
   * 开始拖拽
   *
   * @param {MouseEvent} e 鼠标事件
   * @returns {void}
   */
  function startDrag(e: MouseEvent): void {
    if (window.isMaximized) return;

    isDragging.value = true;
    dragOffset.value = {
      x: e.clientX - window.x,
      y: e.clientY - window.y,
    };

    document.addEventListener('mousemove', onDrag);
    document.addEventListener('mouseup', stopDrag);
  }

  /**
   * 拖拽中
   *
   * @param {MouseEvent} e 鼠标事件
   * @returns {void}
   */
  function onDrag(e: MouseEvent): void {
    if (!isDragging.value) return;

    const newX = e.clientX - dragOffset.value.x;
    const newY = e.clientY - dragOffset.value.y;

    localPosition.value = { x: newX, y: newY };
  }

  /**
   * 停止拖拽
   *
   * @returns {void}
   */
  function stopDrag(): void {
    if (isDragging.value) {
      windowsStore.updateWindow(window.id, {
        x: localPosition.value.x,
        y: localPosition.value.y,
      });
    }
    isDragging.value = false;
    document.removeEventListener('mousemove', onDrag);
    document.removeEventListener('mouseup', stopDrag);
  }

  /**
   * 窗口样式计算
   *
   * 根据窗口状态（最大化、全屏、拖拽中）计算窗口的样式
   *
   * @returns {Object} 窗口样式对象
   */
  const windowStyle = computed(() => {
    if (window.isMaximized) {
      return {
        left: '0px',
        top: '0px',
        width: '100%',
        height: '100%',
        zIndex: window.zIndex,
        transform: 'none',
        transition: 'none',
        borderRadius: '0',
      };
    }

    if (window.isFullscreen) {
      return {
        left: '0px',
        top: '0px',
        width: '100vw',
        height: '100vh',
        zIndex: window.zIndex,
        transform: 'none',
        transition: 'none',
        borderRadius: '0',
      };
    }

    // Use local position during drag
    const pos = isDragging.value ? localPosition.value : { x: window.x, y: window.y };

    return {
      left: `${pos.x}px`,
      top: `${pos.y}px`,
      width: `${window.width}px`,
      height: `${window.height}px`,
      zIndex: window.zIndex,
      transform: isDragging.value ? 'scale(1.02)' : 'scale(1)',
      transition: isDragging.value ? 'none' : 'transform 0.15s ease, left 0.15s ease, top 0.15s ease',
    };
  });

  return {
    isDragging,
    startDrag,
    stopDrag,
    windowStyle,
  };
}
