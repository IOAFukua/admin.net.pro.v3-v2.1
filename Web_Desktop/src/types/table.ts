/**
 * 表格相关类型定义
 */

export interface TableColumnConfig {
  key: string;
  label: string;
  isDate?: boolean;
  isTag?: boolean;
  isArray?: boolean;
  width?: number;
  render?: (value: any, row: any) => string;
}

export interface CrudColumn<T = any> {
  prop: string;
  label: string;
  width?: number;
  minWidth?: number;
  sortable?: boolean;
  fixed?: boolean;
  formatter?: (row: T, column: any, cellValue: any) => string;
}

export interface AppConfigColumn {
  prop: string;
  label: string;
  width?: number;
  minWidth?: number;
  sortable?: boolean;
  fixed?: 'left' | 'right' | boolean;
  align?: 'left' | 'center' | 'right';
  formatter?: string;
  slots?: { name: string; template?: string };
}

export interface DetailTableConfig {
  key: string;
  title: string;
  tableColumns: TableColumnConfig[];
  formFields: import('./form').FormFieldConfig[];
}

export interface FilterConfig {
  key: string;
  label: string;
  type: 'button-group' | 'select';
  options?: { label: string; value: any }[];
  optionsLoader?: () => { label: string; value: any }[] | Promise<{ label: string; value: any }[]>;
  defaultValue?: any;
}

export interface ExportConfig {
  enabled?: boolean;
  fileName?: string;
  exportFields?: { key: string; label: string; render?: (value: any, row: any) => any }[];
}

export interface OperationConfig {
  add?: boolean;
  edit?: boolean;
  delete?: boolean;
  approve?: boolean;
  view?: boolean;
  print?: boolean;
  custom?: CustomOperationConfig[];
}

export interface CustomOperationConfig {
  key: string;
  label: string;
  icon?: string;
  action: (item: any) => Promise<void>;
}

export interface CrudOption {
  title: string;
  api?: {
    list: string;
    add: string;
    edit: string;
    delete: string;
    detail?: string;
  };
  columns: CrudColumn[];
  searchForm?: import('./form').FormItem[];
  formFields?: import('./form').FormItem[];
}
