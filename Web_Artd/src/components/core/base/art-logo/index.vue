<!-- 系统logo -->
<template>
  <div class="flex-cc">
    <img :style="logoStyle" :src="currentLogoUrl" @error="handleImageError" alt="logo" class="w-full h-full" />
  </div>
</template>

<script setup lang="ts">
  import logoImg from '@/assets/images/logo.png'
  defineOptions({ name: 'ArtLogo' })
  import { useSettingStore } from '@/store/modules/setting'
  import { computed, ref, watch } from 'vue'
  const settingStore = useSettingStore()
  const currentLogoUrl = ref(settingStore.logoUrl || logoImg)

  // 监听logoUrl变化
  watch(
    () => settingStore.logoUrl,
    (newVal) => {
      currentLogoUrl.value = newVal || logoImg
    }
  )

  // 处理图片加载失败
  const handleImageError = () => {
    currentLogoUrl.value = logoImg
  }
  interface Props {
    /** logo 大小 */
    size?: number | string
  }

  const props = withDefaults(defineProps<Props>(), {
    size: 36
  })
  const logoStyle = computed(() => ({ width: `${props.size}px` }))
</script>
