<!-- 布局内容（外壳对齐 art-design-pro：RouterView v-if、out-in、自动高度；保留 metaKeepAlive + 按标签刷新） -->
<template>
  <div class="layout-content" :class="{ 'overflow-auto': isFullPage }" :style="containerStyle">
    <div id="app-content-header">
      <!-- 节日滚动 -->
      <ArtFestivalTextScroll v-if="!isFullPage" />

      <!-- 路由信息调试 -->
      <div v-if="isOpenRouteInfo === 'true'" class="px-2 py-1.5 mb-3 text-sm text-g-500 bg-g-200 border-full-d rounded-md"> router meta：{{ route.meta }} </div>
    </div>

    <RouterView v-if="isRefresh" v-slot="{ Component, route }" :style="contentStyle">
      <!-- 缓存路由动画 -->
      <Transition :name="showTransitionMask ? '' : actualTransition" mode="out-in" appear>
        <KeepAlive :max="10" :exclude="keepAliveExclude">
          <component v-if="metaKeepAlive(route.meta)" class="art-page-view" :is="Component" :key="keepAliveViewKey(route)" />
        </KeepAlive>
      </Transition>

      <!-- 非缓存路由动画 -->
      <Transition :name="showTransitionMask ? '' : actualTransition" mode="out-in" appear>
        <component v-if="!metaKeepAlive(route.meta)" class="art-page-view" :is="Component" :key="route.path" />
      </Transition>
    </RouterView>

    <!-- 全屏页面切换过渡遮罩（用于提升页面切换视觉体验） -->
    <Teleport to="body">
      <div v-show="showTransitionMask" class="fixed top-0 left-0 z-[2000] w-screen h-screen pointer-events-none bg-box" />
    </Teleport>
  </div>
</template>
<script setup lang="ts">
  import type { CSSProperties } from 'vue'
  import type { RouteLocationNormalizedLoaded } from 'vue-router'
  import { useRoute } from 'vue-router'
  import { useAutoLayoutHeight } from '@/hooks/core/useLayoutHeight'
  import { useSettingStore } from '@/store/modules/setting'
  import { useWorktabStore } from '@/store/modules/worktab'
  import { watch, nextTick, onMounted, onUnmounted, shallowRef, ref, computed } from 'vue'
  import { mittBus } from '@/utils/sys'

  defineOptions({ name: 'ArtPageContent' })

  /** 同时兼容 art-design-pro 的 keepAlive 与 Admin.NET 的 isKeepAlive */
  const metaKeepAlive = (meta: unknown) => {
    if (!meta || typeof meta !== 'object') return false
    const m = meta as { isKeepAlive?: unknown; keepAlive?: unknown }
    if (typeof m.isKeepAlive === 'boolean') return m.isKeepAlive
    if (typeof m.keepAlive === 'boolean') return m.keepAlive
    return false
  }

  const route = useRoute()
  const { containerMinHeight } = useAutoLayoutHeight()
  const { pageTransition, containerWidth, refresh } = storeToRefs(useSettingStore())
  const { keepAliveExclude } = storeToRefs(useWorktabStore())

  const tabRefreshKeys = ref<Record<string, number>>({})

  const keepAliveViewKey = (r: RouteLocationNormalizedLoaded) => {
    if (!metaKeepAlive(r.meta)) return r.path
    return `${r.path}:${tabRefreshKeys.value[r.path] ?? 0}`
  }

  const refreshCurrentTab = (path: string) => {
    if (tabRefreshKeys.value[path] === undefined) {
      tabRefreshKeys.value[path] = 0
    }
    tabRefreshKeys.value[path]++
  }

  mittBus.on('refreshCurrentTab', refreshCurrentTab)

  const isRefresh = shallowRef(true)
  const isOpenRouteInfo = import.meta.env.VITE_OPEN_ROUTE_INFO
  const showTransitionMask = ref(false)

  const isFirstLoad = ref(true)

  const isFullPage = computed(() => route.matched.some((r) => r.meta?.isFullPage))
  const prevIsFullPage = ref(isFullPage.value)

  const actualTransition = computed(() => {
    if (isFirstLoad.value) return ''
    if (prevIsFullPage.value && !isFullPage.value) return ''
    return pageTransition.value
  })

  watch(isFullPage, (val, oldVal) => {
    if (val !== oldVal) {
      showTransitionMask.value = true
      setTimeout(() => {
        showTransitionMask.value = false
      }, 50)
    }

    nextTick(() => {
      prevIsFullPage.value = val
    })
  })

  const containerStyle = computed(
    (): CSSProperties =>
      isFullPage.value
        ? {
            position: 'fixed',
            top: 0,
            left: 0,
            width: '100%',
            height: '100vh',
            zIndex: 2500,
            background: 'var(--default-bg-color)'
          }
        : {
            maxWidth: containerWidth.value
          }
  )

  const contentStyle = computed(
    (): CSSProperties => ({
      minHeight: containerMinHeight.value
    })
  )

  const reload = () => {
    isRefresh.value = false
    nextTick(() => {
      isRefresh.value = true
    })
  }

  watch(refresh, reload, { flush: 'post' })

  onMounted(() => {
    nextTick(() => {
      isFirstLoad.value = false
    })
  })

  onUnmounted(() => {
    mittBus.off('refreshCurrentTab', refreshCurrentTab)
  })
</script>
<style scoped lang="scss">
  .art-page-view {
    width: 100%;
    height: 100%;
    overflow: auto;
  }
</style>
