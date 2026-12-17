// 工具函数统一入口

// 日期时间格式化
import { formatDate } from './formatTime';

// 通用函数
import {
  percentFormat,
  dateFormatYMD,
  dateFormatYMDHMS,
  dateFormatHMS,
  scaleFormat,
  scale2Format,
  groupSeparator,
  copyText,
  removeHtmlSub,
  removeHtml,
  getEnumDesc,
  convertStringToArray,
  appendQueryParams,
  getNameAbbr,
  handleConditionalClear,
  getTimeRangePickerShortcuts,
} from './commonFunction';

// 存储相关
import { setStorage, getStorage, removeStorage, clearStorage } from './storage';

// 下载相关
import { downloadByData, downloadByUrl } from './download';

// Base64 转换
import { base64Encode, base64Decode } from './base64Conver';

// 事件管理器
import { initializeEventManager, destroyEventManager, on, off, emit } from './eventManager';

// 请求相关
import { request } from './request';

// 系统信息
import { getSysInfo } from './sysInfo';

// 导出所有工具函数
export {
  // 日期时间格式化
  formatDate,

  // 通用函数
  percentFormat,
  dateFormatYMD,
  dateFormatYMDHMS,
  dateFormatHMS,
  scaleFormat,
  scale2Format,
  groupSeparator,
  copyText,
  removeHtmlSub,
  removeHtml,
  getEnumDesc,
  convertStringToArray,
  appendQueryParams,
  getNameAbbr,
  handleConditionalClear,
  getTimeRangePickerShortcuts,

  // 存储相关
  setStorage,
  getStorage,
  removeStorage,
  clearStorage,

  // 下载相关
  downloadByData,
  downloadByUrl,

  // Base64 转换
  base64Encode,
  base64Decode,

  // 事件管理器
  initializeEventManager,
  destroyEventManager,
  on,
  off,
  emit,

  // 请求相关
  request,

  // 系统信息
  getSysInfo,
};
