/**
 * 页面加载状态管理模块
 *
 * 提供页面加载状态的管理和控制
 *
 * @module utils/loading
 */

import { ref, computed } from 'vue'

// 页面加载状态
const loadingState = ref<{
  [key: string]: boolean
}>({})

// 全局加载状态
const globalLoading = ref(false)

/**
 * 设置页面加载状态
 * @param path 页面路径
 * @param isLoading 是否加载中
 */
export const setPageLoading = (path: string, isLoading: boolean) => {
  loadingState.value[path] = isLoading
}

/**
 * 获取页面加载状态
 * @param path 页面路径
 * @returns 是否加载中
 */
export const getPageLoading = (path: string) => {
  return loadingState.value[path] || false
}

/**
 * 设置全局加载状态
 * @param isLoading 是否加载中
 */
export const setGlobalLoading = (isLoading: boolean) => {
  globalLoading.value = isLoading
}

/**
 * 获取全局加载状态
 * @returns 是否加载中
 */
export const getGlobalLoading = () => {
  return globalLoading.value
}

/**
 * 清除页面加载状态
 * @param path 页面路径
 */
export const clearPageLoading = (path: string) => {
  delete loadingState.value[path]
}

/**
 * 清除所有页面加载状态
 */
export const clearAllPageLoading = () => {
  loadingState.value = {}
}
