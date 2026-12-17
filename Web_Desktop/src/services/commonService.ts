/**
 * 通用服务工具
 * 提供一些通用的服务功能，如错误处理、消息提示等
 */

/**
 * 错误处理服务
 */
export class ErrorService {
  /**
   * 处理 API 错误
   * @param error 错误对象
   * @returns 错误消息
   */
  static handleApiError(error: any): string {
    if (error.response) {
      const status = error.response.status;
      const data = error.response.data;

      if (data?.message) {
        return data.message;
      }

      switch (status) {
        case 400:
          return '请求参数错误';
        case 401:
          return '未授权，请重新登录';
        case 403:
          return '拒绝访问';
        case 404:
          return '请求资源不存在';
        case 500:
          return '服务器内部错误';
        default:
          return `请求失败 (${status})`;
      }
    } else if (error.request) {
      return '网络错误，服务器无响应';
    } else {
      return error.message || '请求失败';
    }
  }

  /**
   * 显示错误消息
   * @param error 错误对象或错误消息
   */
  static showError(error: any): void {
    const errorMessage = typeof error === 'string' ? error : this.handleApiError(error);
    console.error('Error:', errorMessage);
    alert(errorMessage);
  }
}

/**
 * 消息提示服务
 */
export class MessageService {
  /**
   * 显示成功消息
   * @param message 消息内容
   */
  static success(message: string): void {
    console.log('Success:', message);
    alert(message);
  }

  /**
   * 显示警告消息
   * @param message 消息内容
   */
  static warning(message: string): void {
    console.warn('Warning:', message);
    alert(message);
  }

  /**
   * 显示错误消息
   * @param message 消息内容
   */
  static error(message: string): void {
    console.error('Error:', message);
    alert(message);
  }

  /**
   * 显示信息消息
   * @param message 消息内容
   */
  static info(message: string): void {
    console.info('Info:', message);
    alert(message);
  }
}

/**
 * 验证服务
 */
export class ValidationService {
  /**
   * 验证必填字段
   * @param value 值
   * @param fieldName 字段名称
   * @returns 验证结果
   */
  static required(value: any, fieldName: string): { valid: boolean; message?: string } {
    if (!value || (typeof value === 'string' && value.trim() === '')) {
      return { valid: false, message: `请填写${fieldName}` };
    }
    return { valid: true };
  }

  /**
   * 验证最小长度
   * @param value 值
   * @param min 最小长度
   * @param fieldName 字段名称
   * @returns 验证结果
   */
  static minLength(value: string, min: number, fieldName: string): { valid: boolean; message?: string } {
    if (value.length < min) {
      return { valid: false, message: `${fieldName}长度不能小于${min}个字符` };
    }
    return { valid: true };
  }

  /**
   * 验证最大长度
   * @param value 值
   * @param max 最大长度
   * @param fieldName 字段名称
   * @returns 验证结果
   */
  static maxLength(value: string, max: number, fieldName: string): { valid: boolean; message?: string } {
    if (value.length > max) {
      return { valid: false, message: `${fieldName}长度不能超过${max}个字符` };
    }
    return { valid: true };
  }

  /**
   * 验证数字范围
   * @param value 值
   * @param min 最小值
   * @param max 最大值
   * @param fieldName 字段名称
   * @returns 验证结果
   */
  static range(value: number, min: number, max: number, fieldName: string): { valid: boolean; message?: string } {
    if (value < min || value > max) {
      return { valid: false, message: `${fieldName}必须在${min}到${max}之间` };
    }
    return { valid: true };
  }
}

/**
 * 本地存储服务
 */
export class StorageService {
  /**
   * 存储数据
   * @param key 键
   * @param value 值
   */
  static set(key: string, value: any): void {
    try {
      localStorage.setItem(key, JSON.stringify(value));
    } catch (error) {
      console.error('Error storing data:', error);
    }
  }

  /**
   * 获取数据
   * @param key 键
   * @returns 值
   */
  static get(key: string): any {
    try {
      const value = localStorage.getItem(key);
      return value ? JSON.parse(value) : null;
    } catch (error) {
      console.error('Error getting data:', error);
      return null;
    }
  }

  /**
   * 删除数据
   * @param key 键
   */
  static remove(key: string): void {
    try {
      localStorage.removeItem(key);
    } catch (error) {
      console.error('Error removing data:', error);
    }
  }

  /**
   * 清空所有数据
   */
  static clear(): void {
    try {
      localStorage.clear();
    } catch (error) {
      console.error('Error clearing data:', error);
    }
  }
}
