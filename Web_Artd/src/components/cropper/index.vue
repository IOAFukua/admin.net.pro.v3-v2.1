<template>
  <div>
    <el-dialog v-model="state.isShowDialog" width="800px" :before-close="onCancel" draggable>
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle">
            <Edit />
          </el-icon>
          <span>{{ props.title }}</span>
        </div>
      </template>
      <div class="cropper-warp">
        <ArtCutterImg
          v-model:imgUrl="state.cropperImg"
          :boxWidth="600"
          :boxHeight="350"
          :cutWidth="100"
          :cutHeight="100"
          :quality="1"
          :tool="true"
          :watermarkText="'Admin.NET'"
          watermarkColor="#ff0000"
          :showPreview="true"
          :originalGraph="false"
          :previewTitle="'预览'"
          @cutComplete="handleCutComplete"
        />
      </div>
      <template #footer>
        <span class="dialog-footer">
          <el-button @click="onCancel"> <ArtSvgIcon icon="ele-CircleCloseFilled" />取 消</el-button>
          <el-button type="primary" @click="onSubmit"> <ArtSvgIcon icon="ele-CircleCheckFilled" />确 定</el-button>
        </span>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts" name="cropper">
  import { reactive, ref } from 'vue'
  import { genFileId } from 'element-plus'
  import type { UploadInstance, UploadProps, UploadRawFile } from 'element-plus'
  import { Edit } from '@element-plus/icons-vue'
  const props = defineProps({
    title: {
      type: String,
      default: () => ''
    }
  })

  const emits = defineEmits(['uploadCropperImg'])

  const state = reactive({
    isShowDialog: false,
    cropperImg: '',
    croppedBlob: null as Blob | null
  })

  const openDialog = (imgs: string) => {
    state.cropperImg = imgs
    state.isShowDialog = true
  }

  const closeDialog = () => {
    state.isShowDialog = false
  }

  const onCancel = () => {
    closeDialog()
  }

  const onSubmit = () => {
    emits('uploadCropperImg', { img: state.croppedBlob })
    closeDialog()
  }

  const handleCutComplete = (blob: Blob) => {
    state.croppedBlob = blob
  }

  defineExpose({
    openDialog
  })
</script>

<style scoped lang="scss">
  .cropper-warp {
    display: flex;
  }
</style>
