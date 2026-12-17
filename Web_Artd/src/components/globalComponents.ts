/**
 * 全局组件注册
 *
 * 统一管理需要全局注册的组件
 * 这些组件可以在任何Vue模板中直接使用，无需单独导入
 */

import { App } from 'vue'
import ArtSvgIcon from './core/base/art-svg-icon/index.vue'

/**
 * 注册全局组件
 * @param app Vue应用实例
 */
export function setupGlobComponents(app: App) {
  // 注册ArtSvgIcon组件
  app.component('ArtSvgIcon', ArtSvgIcon)
}
