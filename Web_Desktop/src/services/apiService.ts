/**
 * API 服务管理类
 * 用于统一管理和获取 API 实例，处理 API 调用和响应
 */
import { getAPI } from '/@/utils/axios-utils';
import * as SystemApi from '/@/api-services/_system/api';
import type { ApiInstance, ApiResponse, PageResult } from '/@/types/api';

/**
 * API 服务管理类
 * 用于统一管理和获取 API 实例
 */
export class ApiService {
  /**
   * 根据应用 ID 和名称获取 API 实例
   * @param {string} appId 应用 ID
   * @param {string} appName 应用名称
   * @returns {ApiInstance | null} API 实例或 null
   */
  static getApiInstance(appId: string, appName: string): ApiInstance | null {
    // 首先尝试使用appName获取API实例
    if (appName) {
      // 尝试从LabApi中获取
      // 处理appName，转换为正确的API类名格式
      const labApiKey = `${appName}Api`;
      let appInterface = LabApi[labApiKey as keyof typeof LabApi];
      if (appInterface) {
        return getAPI(appInterface) as unknown as ApiInstance;
      }

      // 尝试从SystemApi中获取
      const systemApiKey = `${appName}Api`;
      appInterface = SystemApi[systemApiKey as keyof typeof SystemApi];
      if (appInterface) {
        return getAPI(appInterface) as unknown as ApiInstance;
      }
    }

    // 如果appName不存在，根据appId来确定API
    if (appId) {
      // 处理system-前缀，转换为sys-
      if (appId.startsWith('system-')) {
        appId = appId.replace(/^system-/, 'sys-');
      }

      // 尝试从应用 ID 中提取类型并动态映射 API
      const appType = appId.replace(/^sys-/, '').replace(/^lab-/, '');
      const camelCaseType = appType.replace(/-([a-z])/g, (_, letter) => letter.toUpperCase());

      // 尝试系统 API
      if (appId.startsWith('sys-')) {
        // 特殊映射
        const specialSystemMappings: Record<string, any> = {
          'sys-position': SystemApi.SysPosApi,
          'sys-pos': SystemApi.SysPosApi,
        };

        if (specialSystemMappings[appId]) {
          return getAPI(specialSystemMappings[appId]) as ApiInstance;
        }

        const systemApiKey = `Sys${camelCaseType.charAt(0).toUpperCase() + camelCaseType.slice(1)}Api`;
        if (SystemApi[systemApiKey as keyof typeof SystemApi]) {
          return getAPI(SystemApi[systemApiKey as keyof typeof SystemApi]) as unknown as ApiInstance;
        }
      }

      // 尝试实验室 API
      if (appId.startsWith('lab-')) {
        // 特殊映射
        const specialLabMappings: Record<string, any> = {
        };

        if (specialLabMappings[appId]) {
          return getAPI(specialLabMappings[appId]) as ApiInstance;
        }
      }
    }
    return null;
  }

  /**
   * 调用 API 方法
   * @param {ApiInstance} apiInstance API 实例
   * @param {string} method 方法名
   * @param {any} params 参数
   * @returns {Promise<ApiResponse>} 响应数据
   */
  static async callApi(apiInstance: ApiInstance, method: string, params: any): Promise<ApiResponse> {
    if (!apiInstance || !apiInstance[method]) {
      throw new Error(`API 方法不存在: ${method}`);
    }

    return await apiInstance[method](params);
  }

  /**
   * 处理 API 响应
   * @template T - 响应数据类型
   * @param {ApiResponse} response API 响应
   * @returns {PageResult<T>} 处理后的数据
   */
  static processResponse<T = any>(response: ApiResponse): PageResult<T> {
    const result = response.data?.result || response.data;
    return {
      data: result.data || result.list || result.items || [],
      total: result.total || result.count || 0,
      page: result.page || 1,
      pageSize: result.pageSize || 20,
      pages: result.pages || 0,
    };
  }
}
