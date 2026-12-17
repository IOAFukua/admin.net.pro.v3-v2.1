import type { App } from 'vue'
import { authDirective } from '@/directives/authDirective'
import { wavesDirective, dragDirective, reclickDirective } from '@/directives/customDirective'
import { setupHighlightDirective } from './business/highlight'
import { setupRippleDirective } from './business/ripple'

/**
 * 导出指令方法：v-xxx
 * @methods authDirective 用户权限指令，用法：v-auth
 * @methods wavesDirective 按钮波浪指令，用法：v-waves
 * @methods dragDirective 自定义拖动指令，用法：v-drag
 * @methods reclickDirective 重复按钮提交指令，用法：v-reclick
 */
export function directive(app: App) {
  // 用户权限指令
  authDirective(app)
  // 按钮波浪指令
  wavesDirective(app)
  // // 自定义拖动指令
  // dragDirective(app);
  // 重复按钮提交指令
  reclickDirective(app)

  setupHighlightDirective(app) // 高亮指令
  setupRippleDirective(app) // 水波纹指令
}
