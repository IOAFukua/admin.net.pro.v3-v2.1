import { ref } from 'vue';
import { emit } from '../utils/eventManager';

export function useOsToast() {
  // 触发全局事件，由专门的 toast 组件监听并显示
  function toast(message: string, type: 'success' | 'error' | 'info' | 'warning' = 'info', duration: number = 3000) {
    // emit('toast.show', {
    //   message,
    //   type,
    //   duration,
    // });

    // 同时在通知栏中显示
    if ((window as any).addNotification) {
      let title = '';
      switch (type) {
        case 'success':
          title = '成功';
          break;
        case 'error':
          title = '错误';
          break;
        case 'warning':
          title = '警告';
          break;
        default:
          title = '信息';
      }
      (window as any).addNotification(title, message, type);
    }
  }

  function success(message: string, duration?: number) {
    toast(message, 'success', duration);
  }

  function error(message: string, duration?: number) {
    toast(message, 'error', duration);
  }

  function info(message: string, duration?: number) {
    toast(message, 'info', duration);
  }

  function warning(message: string, duration?: number) {
    toast(message, 'warning', duration);
  }

  return {
    toast,
    success,
    error,
    info,
    warning,
  };
}
