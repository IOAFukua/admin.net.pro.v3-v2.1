<template>
  <ElConfigProvider :size="getGlobalComponentSize" :locale="getGlobalI18n" :z-index="3000">
    <RouterView></RouterView>
    <ArtFireworksEffect />
  </ElConfigProvider>
</template>

<script setup lang="ts">
  import { computed, onBeforeMount, onMounted } from 'vue'
  import { storeToRefs } from 'pinia'
  import zh from 'element-plus/es/locale/lang/zh-cn'
  import en from 'element-plus/es/locale/lang/en'
  import { systemUpgrade } from './utils/sys'
  import { toggleTransition } from './utils/ui/animation'
  import { checkStorageCompatibility } from './utils/storages'
  import { initializeTheme } from './hooks/core/useTheme'
  import { useUserStore } from '@/store/modules/user'
  import { useSettingStore } from '@/store/modules/setting'
  import { LanguageEnum } from '@/enums/appEnum'
  import { getAPI } from '@/utils/axios-utils'
  import { SysCommonApi } from '@/api-services/system/api'
  import { useCommon } from '@/hooks/core/useCommon'
  import ArtFireworksEffect from '@/components/core/layouts/art-fireworks-effect/index.vue'
  const { refresh } = useCommon()
  const userStore = useUserStore()
  const { language } = storeToRefs(userStore)
  const settingStore = useSettingStore()
  const { globalComponentSize } = storeToRefs(settingStore)

  const getGlobalI18n = computed(() => {
    const currentLocale = language.value
    const localeValue = currentLocale === LanguageEnum.ZH ? zh : en
    return localeValue
  })

  // 初始化设置页面语言
  const changeLanguage = async () => {
    let tmpLang = language.value == 'zh' ? 'zhcn' : 'en'
    window.$changeLang(tmpLang)
    await getAPI(SysCommonApi).apiSysCommonSetCulturePost(tmpLang)
    //  基础切换
    // window.localStorage.setItem('lang', tmpLang)
    // window.location.reload()
    refresh()
  }
  // 获取全局组件大小
  const getGlobalComponentSize = computed(() => {
    return globalComponentSize.value
  })
  onBeforeMount(() => {
    toggleTransition(true)
    initializeTheme()
  })

  onMounted(() => {
    checkStorageCompatibility()
    toggleTransition(false)
    systemUpgrade()
    changeLanguage()
  })
</script>
