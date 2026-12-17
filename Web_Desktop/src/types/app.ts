/**
 * 动态App配置相关类型定义
 */

import type { ApiInstance } from './api';
import type { SearchFieldConfig, FormFieldConfig } from './form';
import type { TableColumnConfig, DetailTableConfig, OperationConfig, FilterConfig, ExportConfig } from './table';

export interface AppConfigApi {
  edit?: string;
  list?: string;
  page?: string;
  add?: string;
  update?: string;
  delete?: string;
  detail?: string;
  export?: string;
  import?: string;
  custom?: Record<string, string>;
}

export interface AppConfig {
  id: string;
  name: string;
  icon: string;
  description?: string;
  appName?: string;
  api: AppConfigApi;
  columns: import('./table').AppConfigColumn[];
  formFields?: import('./form').AppConfigFormField[];
  searchFields?: import('./form').AppConfigFormField[];
  windowConfig?: {
    width?: number;
    height?: number;
    minWidth?: number;
    minHeight?: number;
  };
  toolbar?: {
    add?: boolean;
    update?: boolean;
    delete?: boolean;
    export?: boolean;
    import?: boolean;
    refresh?: boolean;
    custom?: { name: string; label: string; icon?: string; action: string }[];
  };
  permissions?: {
    add?: string;
    update?: string;
    delete?: string;
    export?: string;
  };
  enabled?: boolean;
  path?: string;
  component?: string;
}

export interface DataModuleConfig {
  id: string;
  name: string;
  title: string;
  description: string;
  icon?: string;
  perm?: string;
  api: ApiInstance;
  searchFields: SearchFieldConfig[];
  tableColumns: TableColumnConfig[];
  formFields?: FormFieldConfig[];
  detailTables?: DetailTableConfig[];
  operations?: OperationConfig;
  extraLoaders?: (() => Promise<any>)[];
  filters?: FilterConfig[];
  exportConfig?: ExportConfig;
}

export interface MenuItem {
  id?: string;
  label?: string;
  shortcut?: string;
  type?: string;
  action?: string;
}

export interface MenuGroup {
  id: string;
  label: string;
  items: MenuItem[];
}
