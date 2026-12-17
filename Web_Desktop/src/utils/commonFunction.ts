// 通用函数
import { ElMessage } from 'element-plus';
import useClipboard from 'vue-clipboard3';
import { useI18n } from 'vue-i18n';
import { useThemeConfig } from '/@/stores/themeConfig';
import { formatDate } from '/@/utils/formatTime';

import { SysCommonApi } from '/@/api-services/_system/api';
import { getAPI } from '/@/utils/axios-utils';

/**
 * 百分比格式化
 * @param row 行数据
 * @param column 列索引
 * @param cellValue 单元格值
 * @returns 格式化后的百分比字符串
 */
export function percentFormat(row: any, column: number, cellValue: string): string {
  return cellValue ? `${cellValue}%` : '-';
}

/**
 * 列表日期时间格式化 (YYYY-mm-dd)
 * @param row 行数据
 * @param column 列索引
 * @param cellValue 单元格值
 * @returns 格式化后的日期字符串
 */
export function dateFormatYMD(row: any, column: number, cellValue: string): string {
  if (!cellValue) return '-';
  return formatDate(new Date(cellValue), 'YYYY-mm-dd');
}

/**
 * 列表日期时间格式化 (YYYY-mm-dd HH:MM:SS)
 * @param row 行数据
 * @param column 列索引
 * @param cellValue 单元格值
 * @returns 格式化后的日期时间字符串
 */
export function dateFormatYMDHMS(row: any, column: number, cellValue: string): string {
  if (!cellValue) return '-';
  return formatDate(new Date(cellValue), 'YYYY-mm-dd HH:MM:SS');
}

/**
 * 列表日期时间格式化 (HH:MM:SS)
 * @param row 行数据
 * @param column 列索引
 * @param cellValue 单元格值
 * @returns 格式化后的时间字符串
 */
export function dateFormatHMS(row: any, column: number, cellValue: string): string {
  if (!cellValue) return '-';
  let time = 0;
  if (typeof row === 'number') time = row;
  if (typeof cellValue === 'number') time = cellValue;
  return formatDate(new Date(time * 1000), 'HH:MM:SS');
}

/**
 * 小数格式化
 * @param value 数值字符串
 * @param scale 小数位数
 * @returns 格式化后的小数字符串
 */
export function scaleFormat(value: string = '0', scale: number = 4): string {
  return Number.parseFloat(value).toFixed(scale);
}

/**
 * 小数格式化（保留两位小数）
 * @param value 数值字符串
 * @returns 格式化后的小数字符串
 */
export function scale2Format(value: string = '0'): string {
  return Number.parseFloat(value).toFixed(2);
}

/**
 * 千分符格式化，默认保留两位小数
 * @param value 数值
 * @param minimumFractionDigits 最小小数位数
 * @returns 格式化后的字符串
 */
export function groupSeparator(value: number, minimumFractionDigits: number = 2): string {
  return value.toLocaleString('en-US', {
    minimumFractionDigits: minimumFractionDigits,
    maximumFractionDigits: 2,
  });
}

/**
 * 点击复制文本
 * @param text 要复制的文本
 * @returns Promise<string>
 */
export async function copyText(text: string): Promise<string> {
  const { t } = useI18n();
  const { toClipboard } = useClipboard();

  try {
    //复制
    await toClipboard(text);
    //下面可以设置复制成功的提示框等操作
    ElMessage.success(t('message.layout.copyTextSuccess'));
    return text;
  } catch (e) {
    //复制失败
    ElMessage.error(t('message.layout.copyTextError'));
    throw e;
  }
}

/**
 * 去掉Html标签(取前面50个字符)
 * @param value 包含HTML标签的字符串
 * @returns 处理后的字符串
 */
export function removeHtmlSub(value: string): string {
  var str = value.replace(/<[^>]+>/g, '');
  if (str.length > 50) return str.substring(0, 50) + '......';
  else return str;
}

/**
 * 去掉Html标签
 * @param value 包含HTML标签的字符串
 * @returns 处理后的字符串
 */
export function removeHtml(value: string): string {
  return value.replace(/<[^>]+>/g, '');
}

/**
 * 获取枚举描述
 * @param key 枚举值
 * @param lstEnum 枚举列表
 * @returns 枚举描述
 */
export function getEnumDesc(key: any, lstEnum: any): string | undefined {
  return lstEnum.find((x: any) => x.value == key)?.describe;
}

/**
 * 转换字符串为数组
 * @param value 字符串
 * @returns 数组或null
 */
export function convertStringToArray(value: string): any[] | null {
  if (value) {
    return value.startsWith('[') ? JSON.parse(value) : value.split(',');
  }
  return null;
}

/**
 * 追加query参数到url
 * @param url URL
 * @param params 查询参数
 * @returns 追加参数后的URL
 */
export function appendQueryParams(url: string, params: { [key: string]: any }): string {
  if (!params || Object.keys(params).length == 0) return url;
  const queryString = Object.keys(params)
    .map((key) => `${encodeURIComponent(key)}=${encodeURIComponent(params[key])}`)
    .join('&');
  return `${url}${url.includes('?') ? '&' : '?'}${queryString}`;
}

/**
 * 获取简称
 * @param text 文本
 * @param callback 回调函数
 * @returns Promise<any>
 */
export async function getNameAbbr(text: string, callback?: (abbr: any) => void): Promise<any> {
  if (!text) {
    ElMessage.error('获取简称文本不能为空');
    return;
  }

  try {
    const result = await getAPI(SysCommonApi).apiSysCommonNameAbbrPost({ text: text });
    if (callback) callback(result.data.result);
    return result.data.result;
  } catch (e) {
    ElMessage.error('获取失败');
    throw e;
  }
}

/**
 * 处理条件字段清空
 * @param condition 条件
 * @param fieldValue 字段值
 * @param clearValue 清空值
 * @returns 处理后的值
 */
export function handleConditionalClear(condition: boolean, fieldValue: any, clearValue: any = undefined): any {
  if (condition) {
    return clearValue;
  }
  return fieldValue;
}

/**
 * 获取时间范围选择器快捷选项配置
 * @returns 快捷选项数组
 */
export function getTimeRangePickerShortcuts(): Array<{ text: string; value: () => [Date, Date] }> {
  const themeStore = useThemeConfig();

  return [
    {
      text: '近一周',
      value: () => {
        const now = new Date(themeStore.themeConfig.serverTime as any);
        const end = new Date(now.getFullYear(), now.getMonth(), now.getDate());
        const start = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 7);
        return [start, end];
      },
    },
    {
      text: '近一月',
      value: () => {
        const now = new Date(themeStore.themeConfig.serverTime as any);
        const end = new Date(now.getFullYear(), now.getMonth(), now.getDate());
        const start = new Date(now.getFullYear(), now.getMonth() - 1, now.getDate());
        return [start, end];
      },
    },
    {
      text: '近三月',
      value: () => {
        const now = new Date(themeStore.themeConfig.serverTime as any);
        const end = new Date(now.getFullYear(), now.getMonth(), now.getDate());
        const start = new Date(now.getFullYear(), now.getMonth() - 3, now.getDate());
        return [start, end];
      },
    },
    {
      text: '近半年',
      value: () => {
        const now = new Date(themeStore.themeConfig.serverTime as any);
        const end = new Date(now.getFullYear(), now.getMonth(), now.getDate());
        const start = new Date(now.getFullYear(), now.getMonth() - 6, now.getDate());
        return [start, end];
      },
    },
    {
      text: '本年',
      value: () => {
        const now = new Date(themeStore.themeConfig.serverTime as any);
        const end = new Date(now.getFullYear(), 11, 31);
        const start = new Date(now.getFullYear(), 0, 1);
        return [start, end];
      },
    },
    {
      text: '近两年',
      value: () => {
        const now = new Date(themeStore.themeConfig.serverTime as any);
        const end = new Date(now.getFullYear(), 11, 31);
        const start = new Date(now.getFullYear() - 1, 0, 1);
        return [start, end];
      },
    },
    {
      text: '近三年',
      value: () => {
        const now = new Date(themeStore.themeConfig.serverTime as any);
        const end = new Date(now.getFullYear(), 11, 31);
        const start = new Date(now.getFullYear() - 2, 0, 1);
        return [start, end];
      },
    },
  ];
}
