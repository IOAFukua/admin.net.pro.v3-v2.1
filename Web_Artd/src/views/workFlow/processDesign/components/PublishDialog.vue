<template>
  <el-dialog v-model="dialogVisible" :title="dialogTitle" width="500px" draggable :close-on-click-modal="false" @closed="resetForm">
    <template #header>
      <div style="color: #fff">
        <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Edit /> </el-icon>
        <span> {{ dialogTitle }} </span>
      </div>
    </template>

    <el-form ref="formRef" :model="form" :rules="rules" label-width="100px" label-position="top">
      <el-form-item label="流程名称">
        <el-input v-model="form.flowName" readonly />
      </el-form-item>
      <el-form-item label="工作流编码" prop="workflowCode">
        <el-input v-model="form.workflowCode" placeholder="留空自动生成" clearable maxlength="64" show-word-limit />
      </el-form-item>
      <el-form-item label="是否立即启用" prop="isActive">
        <el-switch v-model="form.isActive" active-text="启用" inactive-text="停用" />
      </el-form-item>
      <el-form-item label="备注">
        <el-input v-model="form.remark" type="textarea" :rows="3" maxlength="256" show-word-limit placeholder="请输入发布备注" />
      </el-form-item>
    </el-form>
    <template #footer>
      <el-button icon="ele-CircleCloseFilled" @click="dialogVisible = false">取消</el-button>
      <el-button type="primary" icon="ele-CircleCheckFilled" :loading="submitLoading" @click="handleSubmit">发布</el-button>
    </template>
  </el-dialog>
</template>

<script setup lang="ts" name="WorkFlowPublishDialog">
  import { ref, reactive } from 'vue'
  import type { FormInstance, FormRules } from 'element-plus'
  import { ElMessage } from 'element-plus'
  import { registerWorkflow } from '@/api/workflow'

  interface PublishForm {
    flowId: number
    flowName: string
    workflowCode?: string
    isActive: boolean
    remark?: string
  }

  const emit = defineEmits(['success'])

  const dialogVisible = ref(false)
  const dialogTitle = ref('发布工作流')
  const submitLoading = ref(false)
  const formRef = ref<FormInstance>()
  const form = reactive<PublishForm>({
    flowId: 0,
    flowName: '',
    workflowCode: '',
    isActive: true,
    remark: ''
  })

  const rules = reactive<FormRules<PublishForm>>({})

  const resetForm = () => {
    form.flowId = 0
    form.flowName = ''
    form.workflowCode = ''
    form.isActive = true
    form.remark = ''
  }

  const openDialog = (flow: { id: number; name: string; flowJson?: string }) => {
    if (!flow.flowJson || flow.flowJson.trim() === '' || flow.flowJson === '{}') {
      ElMessage.warning('请先在设计器中保存流程设计')
      return
    }
    resetForm()
    form.flowId = flow.id
    form.flowName = flow.name
    dialogVisible.value = true
  }

  const handleSubmit = async () => {
    await formRef.value?.validate()
    submitLoading.value = true
    try {
      const res = await registerWorkflow({
        flowId: form.flowId,
        workflowCode: form.workflowCode || undefined,
        isActive: form.isActive,
        remark: form.remark || undefined
      })
      const workflowCode = res.data?.result || res.data?.data || '未知'
      ElMessage.success(`发布成功，工作流编码：${workflowCode}`)
      dialogVisible.value = false
      emit('success')
    } catch (error: any) {
      // 错误已在拦截器中处理
    } finally {
      submitLoading.value = false
    }
  }

  defineExpose({
    openDialog
  })
</script>

<style scoped>
  :deep(.el-input),
  :deep(.el-select) {
    width: 100%;
  }
</style>
