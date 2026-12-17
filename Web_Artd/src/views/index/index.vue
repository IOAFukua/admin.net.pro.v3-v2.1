<!-- 布局容器 -->
<template>
  <div class="app-layout">
    <aside id="app-sidebar">
      <ArtSidebarMenu />
    </aside>

    <main id="app-main">
      <div id="app-header" class="mb-[5px]">
        <ArtHeaderBar style="width: calc(100% - 10px); margin: auto" class="h-full flex flex-col" />
      </div>
      <div id="app-content">
        <ArtPageContent />
      </div>
      <div v-if="showFooterDescription" class="app-footer mb5">
        <div>{{ globalTitle }} {{ copyright }}</div>
      </div>
    </main>

    <div id="app-global">
      <ArtGlobalComponent />
    </div>
  </div>
</template>

<script setup lang="ts">
  import { storeToRefs } from 'pinia'
  import { useSettingStore } from '@/store/modules/setting'

  const settingStore = useSettingStore()
  const { showFooterDescription, globalTitle, copyright } = storeToRefs(settingStore)
  defineOptions({ name: 'AppLayout' })
</script>

<style lang="scss" scoped>
  @use './style';
  .app-footer {
    width: 100%;
    display: flex;
    justify-content: center;
    align-items: center;
    color: var(--el-text-color-secondary);
    font-size: 14px;
    line-height: 14px;
  }
</style>
