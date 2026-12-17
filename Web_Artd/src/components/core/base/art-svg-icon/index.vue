<!-- 图标组件 -->
<template>
  <Icon v-if="icon && !isElementIcon && !isFontAwesomeIcon && !isIconfontIcon" :icon="icon" v-bind="bindAttrs" class="art-svg-icon inline" />
  <ElIcon v-else-if="icon && isElementIcon" v-bind="bindAttrs" class="art-svg-icon inline">
    <component :is="elementIconComponent" />
  </ElIcon>
  <i v-else-if="icon && isFontAwesomeIcon" v-bind="bindAttrs" :class="['art-svg-icon inline', ...icon.split(' ').filter(Boolean)]" aria-hidden="true" />
  <i v-else-if="icon && isIconfontIcon" v-bind="bindAttrs" :class="['art-svg-icon inline', ...icon.split(' ').filter(Boolean)]" aria-hidden="true" />
</template>

<script setup lang="ts">
  import { computed } from 'vue'
  import { Icon } from '@iconify/vue'
  import { ElIcon } from 'element-plus'
  import * as ElementPlusIconsVue from '@element-plus/icons-vue'

  defineOptions({ name: 'ArtSvgIcon', inheritAttrs: false })

  interface Props {
    /** Iconify icon name, Element Plus icon name (with ele- prefix), Font Awesome class names (e.g., 'fa fa-star' for Font Awesome 4.7.0), or iconfont class names (e.g., 'iconfont icon-font-size') */
    icon?: string
  }

  const props = defineProps<Props>()
  const attrs = useAttrs()

  // 判断是否为Element Plus图标（以ele-开头）
  const isElementIcon = computed(() => props.icon?.startsWith('ele-'))

  // 判断是否为Font Awesome图标（包含fa相关类名）
  const isFontAwesomeIcon = computed(() => {
    if (!props.icon) return false
    // 匹配Font Awesome类名格式，支持本地Font Awesome 4.7.0
    return props.icon.includes('fa')
  })

  // 判断是否为iconfont图标（包含iconfont相关类名）
  const isIconfontIcon = computed(() => {
    if (!props.icon) return false
    // 匹配iconfont类名格式，如iconfont、icon-等
    return props.icon.includes('iconfont') || props.icon.includes('icon-')
  })

  // 转换为Element Plus图标组件名（移除ele-前缀并首字母大写）
  const elementIconComponent = computed(() => {
    if (!props.icon || !isElementIcon.value) return null
    const iconName = props.icon.replace('ele-', '')
    // 首字母大写并转换为驼峰式
    const componentName = iconName.charAt(0).toUpperCase() + iconName.slice(1)
    return ElementPlusIconsVue[componentName as keyof typeof ElementPlusIconsVue]
  })

  const bindAttrs = computed<{ class: string; style: string }>(() => ({
    class: (attrs.class as string) || '',
    style: (attrs.style as string) || ''
  }))
</script>
