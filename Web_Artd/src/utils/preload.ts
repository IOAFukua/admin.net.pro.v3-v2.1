/**
 * 预加载服务模块
 *
 * 提供组件和资源的预加载功能
 *
 * @module utils/preload
 */

import { ComponentLoader } from '@/router/core/ComponentLoader'

// 组件加载器实例
const componentLoader = new ComponentLoader()

/**
 * 预加载组件
 * @param componentPaths 组件路径数组
 */
export const preloadComponents = (componentPaths: string[]): void => {
  if (componentPaths && componentPaths.length > 0) {
    componentLoader.preloadComponents(componentPaths)
  }
}

/**
 * 预加载菜单相关的组件
 * @param menuItems 菜单项数组
 */
export const preloadMenuComponents = (menuItems: any[]): void => {
  const componentPaths: string[] = []

  // 递归遍历菜单项，提取组件路径
  const extractComponentPaths = (items: any[]): void => {
    items.forEach((item) => {
      if (item.component) {
        componentPaths.push(item.component)
      }
      if (item.children && item.children.length > 0) {
        extractComponentPaths(item.children)
      }
    })
  }

  extractComponentPaths(menuItems)
  preloadComponents(componentPaths)
}

/**
 * 预加载常用组件
 */
export const preloadCommonComponents = (): void => {
  const commonComponents = ['/system/menu', '/system/user', '/system/role']
  preloadComponents(commonComponents)
}
