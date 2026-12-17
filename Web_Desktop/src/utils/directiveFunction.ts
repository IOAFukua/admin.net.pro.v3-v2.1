import { resolveDirective, VNode, withDirectives } from 'vue';

/**
 * 短时间内禁止重复点击，返回VNode
 * @param VNode 元素
 * @param value 时间值
 * @returns VNode
 */
export function hReclick<T extends VNode>(el: T, value: number): T {
  return withDirectives(el, [[resolveDirective('reclick'), value]]);
}
