/**
 * 表单相关类型定义
 */

export interface SelectOption {
  label: string;
  value: any;
}

export interface SearchFieldConfig {
  key: string;
  label: string;
  type?: 'input' | 'select';
  options?: SelectOption[];
  optionsLoader?: () => SelectOption[] | Promise<SelectOption[]>;
}

export interface FormFieldConfig {
  key: string;
  label: string;
  type: 'input' | 'textarea' | 'select' | 'number' | 'date' | 'daterange' | 'switch';
  required?: boolean;
  options?: SelectOption[];
  optionsLoader?: () => SelectOption[] | Promise<SelectOption[]>;
  placeholder?: string;
  disabled?: boolean;
  render?: (value: any) => string;
  span?: number;
}

export interface FormItem {
  prop: string;
  label: string;
  type: 'input' | 'number' | 'select' | 'date' | 'daterange' | 'switch' | 'textarea';
  options?: SelectOption[];
  rules?: any[];
  placeholder?: string;
  disabled?: boolean;
}

export interface AppConfigFormField {
  prop: string;
  label: string;
  type: 'input' | 'number' | 'select' | 'date' | 'daterange' | 'switch' | 'textarea' | 'radio' | 'checkbox';
  placeholder?: string;
  defaultValue?: any;
  required?: boolean;
  options?: SelectOption[];
  rules?: { required?: boolean; message?: string; pattern?: string }[];
  span?: number;
}
