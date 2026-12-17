import { eventBus, type EventType, type EventHandler } from '/@/utils/eventBus';
import type { EventData } from '/@/types/event';
import { useOsLogsStore } from '/@/stores/os.logs';

// 事件管理器类
export class EventManager {
  private static instance: EventManager;
  private eventHandlers: Map<EventType, Set<EventHandler<any>>> = new Map();
  private isInitialized = false;

  private constructor() {}

  // 单例模式
  public static getInstance(): EventManager {
    if (!EventManager.instance) {
      EventManager.instance = new EventManager();
    }
    return EventManager.instance;
  }

  // 初始化事件管理器
  public initialize(): void {
    if (this.isInitialized) return;

    // 注册全局事件监听器
    this.registerGlobalListeners();

    // 记录系统启动事件
    this.emit('system.boot', {
      timestamp: Date.now(),
      version: '1.0.0',
    });

    this.isInitialized = true;
    // console.log('EventManager initialized');
  }

  // 注册全局事件监听器
  private registerGlobalListeners(): void {
    // 系统错误监听
    window.addEventListener('error', (event) => {
      this.emit('system.error', {
        message: event.message,
        stack: event.error?.stack,
        timestamp: Date.now(),
      });
    });

    // 未捕获的 Promise 拒绝监听
    window.addEventListener('unhandledrejection', (event) => {
      this.emit('system.error', {
        message: event.reason?.message || 'Unhandled Promise rejection',
        stack: event.reason?.stack,
        timestamp: Date.now(),
      });
    });

    // 窗口 resize 事件
    window.addEventListener('resize', () => {
      this.emit('ui.resize', {
        width: window.innerWidth,
        height: window.innerHeight,
      });
    });

    // 窗口 scroll 事件
    window.addEventListener('scroll', () => {
      this.emit('ui.scroll', {
        x: window.scrollX,
        y: window.scrollY,
      });
    });
  }

  // 注册事件监听器
  public on<T extends EventType>(event: T, handler: EventHandler<T>): () => void {
    if (!this.eventHandlers.has(event)) {
      this.eventHandlers.set(event, new Set());
    }

    this.eventHandlers.get(event)!.add(handler);

    // 使用事件总线注册监听器
    const unsubscribe = eventBus.on(event, handler);

    // 返回取消监听的函数
    return () => {
      this.off(event, handler);
      unsubscribe();
    };
  }

  // 注册只执行一次的事件监听器
  public once<T extends EventType>(event: T, handler: EventHandler<T>): () => void {
    return eventBus.once(event, handler);
  }

  // 移除事件监听器
  public off<T extends EventType>(event: T, handler: EventHandler<T>): void {
    if (this.eventHandlers.has(event)) {
      this.eventHandlers.get(event)!.delete(handler);
    }
    eventBus.off(event, handler);
  }

  // 触发事件
  public emit<T extends EventType>(event: T, data: T extends keyof EventData ? EventData[T] : any): void {
    // 记录事件日志
    this.logEvent(event, data);

    // 使用事件总线触发事件
    eventBus.emit(event, data);
  }

  // 记录事件日志
  private logEvent(event: EventType, data: any): void {
    const logsStore = useOsLogsStore();
    const eventCategory = event.split('.')[0] || 'unknown';

    logsStore.addLog(eventCategory as any, event.toUpperCase().replace(/\./g, '_'), JSON.stringify(data));
  }

  // 获取事件监听器数量
  public getListenerCount(event: EventType): number {
    return eventBus.listenerCount(event);
  }

  // 清除所有事件监听器
  public clearAllListeners(): void {
    this.eventHandlers.clear();
    eventBus.removeAllListeners();
  }

  // 获取事件历史
  public getEventHistory(event: EventType, limit: number = 10): any[] {
    return eventBus.getEventHistory(event, limit);
  }

  // 清除事件历史
  public clearEventHistory(event?: EventType): void {
    eventBus.clearEventHistory(event);
  }

  // 销毁事件管理器
  public destroy(): void {
    this.clearAllListeners();
    this.isInitialized = false;
    // console.log('EventManager destroyed');
  }
}

// 创建全局事件管理器实例
export const eventManager = EventManager.getInstance();

// 导出事件管理器的常用方法
export const on = eventManager.on.bind(eventManager);
export const once = eventManager.once.bind(eventManager);
export const off = eventManager.off.bind(eventManager);
export const emit = eventManager.emit.bind(eventManager);
export const getListenerCount = eventManager.getListenerCount.bind(eventManager);
export const clearAllListeners = eventManager.clearAllListeners.bind(eventManager);
export const getEventHistory = eventManager.getEventHistory.bind(eventManager);
export const clearEventHistory = eventManager.clearEventHistory.bind(eventManager);
export const initializeEventManager = eventManager.initialize.bind(eventManager);
export const destroyEventManager = eventManager.destroy.bind(eventManager);
