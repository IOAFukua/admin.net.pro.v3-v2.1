/**
 * API 相关类型定义
 */

// API 响应基础结构
export interface ApiResponse<T = any> {
  code: number;
  message: string;
  data: T;
  success: boolean;
  timestamp: number;
}

// 分页请求参数
export interface PageParams {
  page: number;
  pageSize: number;
  [key: string]: any;
}

// 分页响应数据
export interface PageResult<T = any> {
  data: T[];
  total: number;
  page: number;
  pageSize: number;
  pages: number;
}

// API 实例类型
export interface ApiInstance {
  [key: string]: (params: any) => Promise<ApiResponse>;
}

// API 方法映射
export interface ApiMethodMap {
  list?: string;
  page?: string;
  add?: string;
  update?: string;
  delete?: string;
  detail?: string;
  export?: string;
  import?: string;
  [key: string]: string | undefined;
}

// API 服务配置
export interface ApiServiceConfig {
  baseURL?: string;
  timeout?: number;
  headers?: Record<string, string>;
  [key: string]: any;
}

// API 错误类型
export interface ApiError {
  code: number;
  message: string;
  details?: any;
}
