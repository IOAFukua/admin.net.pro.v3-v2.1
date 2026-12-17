/**
 * Composables 相关类型定义
 */

import type { DataModuleConfig } from './app';

export interface UseDataTableOptions {
  moduleConfig: DataModuleConfig;
  rowKey?: string;
}

export interface UseFormOptions {
  fields: import('./form').FormFieldConfig[];
  model?: Record<string, any>;
}

export interface DetailTableData {
  key: string;
  title: string;
  data: any[];
  columns: import('./table').TableColumnConfig[];
}
