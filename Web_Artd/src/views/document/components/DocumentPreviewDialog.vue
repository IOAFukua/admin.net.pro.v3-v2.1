<template>
  <el-dialog v-model="visible" title="文档预览" width="90%" draggable fullscreen destroy-on-close @close="handleClose">
    <template #header>
      <div style="color: #fff">
        <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-View /> </el-icon>
        <span> 文档预览 </span>
      </div>
    </template>
    <OnlineFilePreview v-if="previewUrl || previewFile" :url="previewUrl" :file="previewFile" :loading="previewLoading" class="preview-body" />
  </el-dialog>
</template>

<script lang="ts" setup>
  import { ref } from 'vue'
  import { ElMessage } from 'element-plus'
  import OnlineFilePreview from '@/components/file/OnlineFilePreview.vue'
  import { resolveDocumentPreviewUrl, type DocumentPreviewInput } from '@/utils/documentPreview'

  const visible = ref(false)
  const previewLoading = ref(false)
  const previewUrl = ref('')
  const previewFile = ref<File | undefined>()

  const clearPreview = () => {
    previewUrl.value = ''
    previewFile.value = undefined
  }

  const open = async (doc: DocumentPreviewInput) => {
    visible.value = true
    previewLoading.value = true
    clearPreview()

    try {
      const result = await resolveDocumentPreviewUrl(doc)
      if (!result.url && !result.file) {
        ElMessage.warning('无法获取文档预览地址')
        visible.value = false
        return
      }
      previewUrl.value = result.url || ''
      previewFile.value = result.file
    } catch (error: any) {
      console.error('文档预览失败:', error)
      ElMessage.error(error?.response?.data?.message || error?.message || '加载文档预览失败')
      visible.value = false
    } finally {
      previewLoading.value = false
    }
  }

  const handleClose = () => {
    visible.value = false
    clearPreview()
    previewLoading.value = false
  }

  defineExpose({
    open
  })
</script>

<style lang="scss" scoped>
  .preview-body {
    width: 100%;
    height: 100vh;
  }
</style>
