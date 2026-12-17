import { ref, type Ref } from 'vue';
import type { EventType, EventHandler as TypedEventHandler, EventData } from '/@/types/event';

// 事件监听器接口
export interface EventListener<T = any> {
  handler: (data: T) => void;
  once: boolean;
  scope?: any;
}

// 扩展 EventHandler 类型
export type EventHandler<T extends EventType> = T extends keyof EventData ? TypedEventHandler<T> : (data: any) => void;

// 事件总线类
export class EventBus {
  private listeners: Map<EventType, EventListener[]> = new Map();
  private eventHistory: Map<EventType, any[]> = new Map();
  private maxHistorySize = 100;

  /**
   * 注册事件监听器
   * @param event 事件类型
   * @param handler 事件处理函数
   * @param once 是否只执行一次
   * @param scope 回调函数的作用域
   */
  on<T extends EventType>(event: T, handler: EventHandler<T>, once: boolean = false, scope?: any): () => void {
    if (!this.listeners.has(event)) {
      this.listeners.set(event, []);
    }

    const listener: EventListener<any> = {
      handler,
      once,
      scope,
    };

    this.listeners.get(event)!.push(listener);

    // 返回取消监听的函数
    return () => this.off(event, handler);
  }

  /**
   * 注册只执行一次的事件监听器
   * @param event 事件类型
   * @param handler 事件处理函数
   * @param scope 回调函数的作用域
   */
  once<T extends EventType>(event: T, handler: EventHandler<T>, scope?: any): () => void {
    return this.on(event, handler, true, scope);
  }

  /**
   * 移除事件监听器
   * @param event 事件类型
   * @param handler 事件处理函数
   */
  off<T extends EventType>(event: T, handler: EventHandler<T>): void {
    if (!this.listeners.has(event)) return;

    const listeners = this.listeners.get(event)!;
    const index = listeners.findIndex((listener) => listener.handler === handler);

    if (index > -1) {
      listeners.splice(index, 1);
    }
  }

  /**
   * 触发事件
   * @param event 事件类型
   * @param data 事件数据
   */
  emit<T extends EventType>(event: T, data: T extends keyof EventData ? EventData[T] : any): void {
    // 记录事件历史
    this.recordEvent(event, data);

    if (!this.listeners.has(event)) return;

    const listeners = this.listeners.get(event)!;
    const toRemove: number[] = [];

    for (let i = 0; i < listeners.length; i++) {
      const listener = listeners[i];
      try {
        if (listener.scope) {
          listener.handler.call(listener.scope, data);
        } else {
          listener.handler(data);
        }

        // 如果是一次性监听器，标记为移除
        if (listener.once) {
          toRemove.push(i);
        }
      } catch (error) {
        console.error(`Error handling event ${event}:`, error);
      }
    }

    // 移除一次性监听器
    for (let i = toRemove.length - 1; i >= 0; i--) {
      listeners.splice(toRemove[i], 1);
    }
  }

  /**
   * 移除指定事件的所有监听器
   * @param event 事件类型
   */
  removeAllListeners(event?: EventType): void {
    if (event) {
      this.listeners.delete(event);
    } else {
      this.listeners.clear();
    }
  }

  /**
   * 获取指定事件的监听器数量
   * @param event 事件类型
   */
  listenerCount(event: EventType): number {
    return this.listeners.get(event)?.length || 0;
  }

  /**
   * 记录事件历史
   * @param event 事件类型
   * @param data 事件数据
   */
  private recordEvent(event: EventType, data: any): void {
    if (!this.eventHistory.has(event)) {
      this.eventHistory.set(event, []);
    }

    const history = this.eventHistory.get(event)!;
    history.push({
      timestamp: Date.now(),
      data,
    });

    // 限制历史记录数量
    if (history.length > this.maxHistorySize) {
      history.shift();
    }
  }

  /**
   * 获取事件历史
   * @param event 事件类型
   * @param limit 限制数量
   */
  getEventHistory(event: EventType, limit: number = 10): any[] {
    const history = this.eventHistory.get(event) || [];
    return history.slice(-limit);
  }

  /**
   * 清除事件历史
   * @param event 事件类型
   */
  clearEventHistory(event?: EventType): void {
    if (event) {
      this.eventHistory.delete(event);
    } else {
      this.eventHistory.clear();
    }
  }
}

// 创建全局事件总线实例
export const eventBus = new EventBus();

// 导出事件总线的常用方法
export const on = eventBus.on.bind(eventBus);
export const once = eventBus.once.bind(eventBus);
export const off = eventBus.off.bind(eventBus);
export const emit = eventBus.emit.bind(eventBus);
export const removeAllListeners = eventBus.removeAllListeners.bind(eventBus);
export const listenerCount = eventBus.listenerCount.bind(eventBus);
export const getEventHistory = eventBus.getEventHistory.bind(eventBus);
export const clearEventHistory = eventBus.clearEventHistory.bind(eventBus);

// 事件总线插件
export function installEventBus(app: any) {
  app.config.globalProperties.$eventBus = eventBus;
  app.provide('eventBus', eventBus);
}
