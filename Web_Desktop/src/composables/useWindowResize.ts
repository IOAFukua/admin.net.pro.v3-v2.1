import { ref } from 'vue';
import type { OsWindow } from '/@/types';
import { useOsWindowsStore } from '/@/stores/os.windows';

/**
 * 窗口调整大小功能的组合式函数
 * @param window 窗口对象
 * @returns 调整大小相关的状态和方法
 */
export function useWindowResize(window: OsWindow) {
  const windowsStore = useOsWindowsStore();
  const isResizing = ref(false);
  const resizeDirection = ref('');
  const startPos = ref({ x: 0, y: 0, w: 0, h: 0 });

  /**
   * 开始调整大小
   * @param e 鼠标事件
   * @param direction 调整方向
   */
  function startResize(e: MouseEvent, direction: string) {
    e.preventDefault();
    isResizing.value = true;
    resizeDirection.value = direction;
    startPos.value = {
      x: e.clientX,
      y: e.clientY,
      w: window.width,
      h: window.height,
    };
    document.addEventListener('mousemove', onResize);
    document.addEventListener('mouseup', stopResize);
  }

  /**
   * 调整大小中
   * @param e 鼠标事件
   */
  function onResize(e: MouseEvent) {
    if (!isResizing.value) return;

    const dx = e.clientX - startPos.value.x;
    const dy = e.clientY - startPos.value.y;
    const dir = resizeDirection.value;

    let newWidth = startPos.value.w;
    let newHeight = startPos.value.h;
    let newX = window.x;
    let newY = window.y;

    if (dir.includes('e')) newWidth = Math.max(window.minWidth, startPos.value.w + dx);
    if (dir.includes('w')) {
      newWidth = Math.max(window.minWidth, startPos.value.w - dx);
      if (newWidth > window.minWidth) newX = startPos.value.x + dx;
    }
    if (dir.includes('s')) newHeight = Math.max(window.minHeight, startPos.value.h + dy);
    if (dir.includes('n')) {
      newHeight = Math.max(window.minHeight, startPos.value.h - dy);
      if (newHeight > window.minHeight) newY = startPos.value.y + dy;
    }

    windowsStore.updateWindow(window.id, {
      width: newWidth,
      height: newHeight,
      x: newX,
      y: newY,
    });
  }

  /**
   * 停止调整大小
   */
  function stopResize() {
    isResizing.value = false;
    document.removeEventListener('mousemove', onResize);
    document.removeEventListener('mouseup', stopResize);
  }

  return {
    isResizing,
    startResize,
    stopResize,
  };
}
