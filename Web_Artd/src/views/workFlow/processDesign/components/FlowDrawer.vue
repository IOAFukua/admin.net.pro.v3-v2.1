<template>
  <el-drawer v-model="drawerVisible" :title="drawerTitle" size="40%">
    <template #header>
      <div style="color: #fff">
        <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Edit /> </el-icon>
        <span> {{ drawerTitle }} </span>
      </div>
    </template>
    <el-form ref="formRef" :model="form" :rules="rules" label-position="top" class="drawer-form">
      <el-row :gutter="20">
        <el-col :span="12">
          <el-form-item label="流程名称" prop="name">
            <el-input v-model="form.name" placeholder="请输入流程名称" clearable maxlength="64" show-word-limit />
          </el-form-item>
        </el-col>
        <el-col :span="12">
          <el-form-item label="流程编码" prop="code">
            <el-input v-model="form.code" placeholder="可留空自动生成" clearable maxlength="32" show-word-limit />
          </el-form-item>
        </el-col>
        <el-col :span="12">
          <el-form-item label="分类">
            <el-input v-model="form.category" placeholder="请输入分类" clearable maxlength="32" show-word-limit />
          </el-form-item>
        </el-col>
        <el-col :span="12">
          <el-form-item label="图标">
            <IconSelector v-model="form.icon" :size="getGlobalComponentSize" placeholder="图标" type="all" />
          </el-form-item>
        </el-col>
        <el-col :span="24">
          <el-form-item label="表单类型">
            <el-select v-model="form.formType" placeholder="请选择表单类型" @change="handleFormTypeChange">
              <el-option label="自定义表单" :value="0" />
              <el-option label="业务模块表单" :value="1" />
            </el-select>
          </el-form-item>
        </el-col>
        <!-- 自定义表单选择 -->
        <el-col :span="24" v-if="form.formType === 0">
          <el-form-item label="绑定表单">
            <el-select
              v-model="form.formId"
              placeholder="请选择已发布表单"
              clearable
              filterable
              :loading="formSelectLoading"
              @visible-change="(visible: boolean) => visible && loadFormOptions()"
              @change="handleFormChange"
            >
              <el-option v-for="item in formOptions" :key="item.id" :label="`${item.name}${item.code ? ` (${item.code})` : ''}`" :value="item.id">
                <div class="form-option">
                  <span>{{ item.name }}</span>
                  <el-tag type="success" v-if="item.isPublished">已发布</el-tag>
                  <el-tag type="info" v-else>未发布</el-tag>
                  <span class="form-option-code">{{ item.code }}</span>
                </div>
              </el-option>
            </el-select>
            <el-button v-if="form.formId" text type="danger" style="margin-left: 8px" @click="clearFormSelection">解绑</el-button>
          </el-form-item>
        </el-col>
        <!-- 业务模块选择 -->
        <el-col :span="24" v-if="form.formType === 1">
          <el-form-item label="业务模块">
            <el-select v-model="form.businessModule" placeholder="请选择业务模块" clearable filterable>
              <el-option v-for="item in businessModuleOptions" :key="item.value" :label="item.label" :value="item.value" />
            </el-select>
          </el-form-item>
        </el-col>
        <el-col :span="24" v-if="selectedFormInfo && form.formType === 0">
          <el-alert type="info" :closable="false">
            <template #title> 表单：{{ selectedFormInfo?.name || selectedFormInfo?.code || '未命名表单' }} </template>
            <div class="form-preview-meta">
              <span>版本：{{ selectedFormInfo?.version ? `v${selectedFormInfo?.version}` : '-' }}</span>
              <span class="divider">|</span>
              <span>
                状态：
                <el-tag :type="selectedFormInfo?.isPublished ? 'success' : 'info'">
                  {{ selectedFormInfo?.isPublished ? '已发布' : '未发布' }}
                </el-tag>
              </span>
            </div>
          </el-alert>
        </el-col>
        <el-col :span="24">
          <el-form-item label="备注">
            <el-input v-model="form.remark" type="textarea" :rows="3" maxlength="256" show-word-limit placeholder="请输入备注" />
          </el-form-item>
        </el-col>
        <el-col :span="24">
          <el-form-item label="流程 JSON">
            <el-input v-model="form.flowJson" type="textarea" :autosize="{ minRows: 4, maxRows: 8 }" readonly placeholder="设计器保存后会在此展示 flowJson" />
          </el-form-item>
        </el-col>
        <el-col :span="24">
          <el-form-item label="表单 JSON">
            <el-input v-model="form.formJson" type="textarea" :autosize="{ minRows: 4, maxRows: 8 }" readonly placeholder="如已绑定表单，这里会展示 formJson" />
          </el-form-item>
        </el-col>
      </el-row>
    </el-form>
    <template #footer>
      <el-button icon="ele-CircleCloseFilled" @click="drawerVisible = false">取消</el-button>
      <el-button type="primary" icon="ele-CircleCheckFilled" :loading="submitLoading" @click="handleSubmit">保存</el-button>
    </template>
  </el-drawer>
</template>

<script setup lang="ts" name="WorkFlowFlowDrawer">
  import { ref, reactive, computed } from 'vue'
  import type { FormInstance, FormRules } from 'element-plus'
  import { ElMessage } from 'element-plus'
  import { createFlow, updateFlow } from '@/api/workflow'
  import { listWorkflowForms, getWorkflowFormDetail } from '@/api/workflow'
  import { getBusinessModuleOptions } from '../../utils/businessModuleConfig'
  import IconSelector from '@/components/iconSelector/index.vue'
  import other from '@/utils/other'

  interface WorkflowFlowForm {
    id?: number
    name: string
    code?: string
    category?: string
    icon?: string
    remark?: string
    flowJson?: string
    formJson?: string
    formId?: number
    formCode?: string
    formName?: string
    formVersion?: number
    isFormPublished?: boolean
    formType?: number
    businessModule?: string
  }

  const emit = defineEmits(['success'])

  const drawerVisible = ref(false)
  const drawerTitle = ref('新建流程')
  const submitLoading = ref(false)
  const formRef = ref<FormInstance>()
  const form = reactive<WorkflowFlowForm>({
    name: '',
    code: '',
    category: '',
    icon: '',
    remark: '',
    flowJson: '',
    formJson: '',
    formId: undefined,
    formCode: '',
    formName: '',
    formVersion: undefined,
    isFormPublished: undefined,
    formType: 0, // 0-自定义表单, 1-业务模块表单
    businessModule: undefined
  })

  // 业务模块选项列表
  const businessModuleOptions = getBusinessModuleOptions()
  const getGlobalComponentSize = computed(() => {
    return other.globalComponentSize()
  })

  const rules = reactive<FormRules<WorkflowFlowForm>>({
    name: [{ required: true, message: '请输入流程名称', trigger: 'blur' }]
  })

  interface FormOption {
    id: number
    name: string
    code?: string
    isPublished?: boolean
    version?: number
  }

  interface SelectedFormInfo {
    name?: string
    code?: string
    version?: number
    isPublished?: boolean
  }

  const formOptions = ref<FormOption[]>([])
  const formSelectLoading = ref(false)
  const selectedFormInfo = ref<SelectedFormInfo | null>(null)

  const parseListResult = (res: any) => res?.data?.result ?? res?.data?.data ?? res?.data ?? []

  const loadFormOptions = async () => {
    if (formOptions.value.length) return
    formSelectLoading.value = true
    try {
      const res = await listWorkflowForms({ isPublished: true })
      formOptions.value = parseListResult(res) ?? []
    } finally {
      formSelectLoading.value = false
    }
  }

  const setSelectedFormInfo = (info?: SelectedFormInfo | null) => {
    selectedFormInfo.value = info ?? null
  }

  const handleFormChange = async (formId?: number) => {
    if (!formId) {
      form.formId = undefined
      form.formCode = ''
      form.formName = ''
      form.formVersion = undefined
      form.isFormPublished = undefined
      form.formJson = ''
      setSelectedFormInfo(null)
      return
    }

    try {
      const res = await getWorkflowFormDetail({ id: formId })
      const detail = res?.data?.result ?? res?.data?.data ?? res?.data
      form.formId = detail.id
      form.formCode = detail.code
      form.formName = detail.name
      form.formVersion = detail.version
      form.isFormPublished = detail.isPublished
      form.formJson = formatJson(detail.schemaJson)
      setSelectedFormInfo({
        name: detail.name,
        code: detail.code,
        version: detail.version,
        isPublished: detail.isPublished
      })
    } catch (error: any) {
      ElMessage.error(error?.message || '获取表单信息失败')
    }
  }

  const clearFormSelection = () => {
    handleFormChange(undefined)
  }

  // 表单类型变更处理
  const handleFormTypeChange = (formType: number) => {
    if (formType === 0) {
      // 切换到自定义表单，清空业务模块
      form.businessModule = undefined
    } else {
      // 切换到业务模块，清空表单相关信息
      form.formId = undefined
      form.formCode = ''
      form.formName = ''
      form.formVersion = undefined
      form.isFormPublished = undefined
      form.formJson = ''
      setSelectedFormInfo(null)
    }
  }

  const resetForm = () => {
    form.id = undefined
    form.name = ''
    form.code = ''
    form.category = ''
    form.icon = 'ele-Menu'
    form.remark = ''
    form.flowJson = ''
    form.formJson = ''
    form.formId = undefined
    form.formCode = ''
    form.formName = ''
    form.formVersion = undefined
    form.isFormPublished = undefined
    form.formType = 0
    form.businessModule = undefined
    setSelectedFormInfo(null)
  }

  const formatJson = (value?: string) => {
    if (!value) return ''
    try {
      return JSON.stringify(JSON.parse(value), null, 2)
    } catch {
      return value
    }
  }

  const openDrawer = (row?: WorkflowFlowForm) => {
    resetForm()
    loadFormOptions().catch(() => undefined)
    if (row) {
      Object.assign(form, row)
      form.flowJson = formatJson(row.flowJson)
      form.formJson = formatJson(row.formJson)
      setSelectedFormInfo(
        row.formId
          ? {
              name: row.formName || row.formCode,
              code: row.formCode,
              version: row.formVersion,
              isPublished: row.isFormPublished
            }
          : null
      )
      drawerTitle.value = '编辑流程'
    } else {
      drawerTitle.value = '新建流程'
    }
    drawerVisible.value = true
  }

  const handleSubmit = async () => {
    await formRef.value?.validate()
    submitLoading.value = true
    try {
      if (form.id) {
        await updateFlow(form)
        ElMessage.success('流程更新成功')
      } else {
        await createFlow(form)
        ElMessage.success('流程创建成功')
      }
      drawerVisible.value = false
      emit('success')
    } finally {
      submitLoading.value = false
    }
  }

  defineExpose({
    openDrawer
  })
</script>

<style scoped>
  .drawer-form {
    padding: 10px;
  }

  .drawer-form :deep(.el-col) {
    margin-bottom: 16px;
  }

  .drawer-form :deep(.el-form-item) {
    width: 100%;
  }

  :deep(.el-input),
  :deep(.el-select) {
    width: 100%;
  }
  .form-option {
    display: flex;
    align-items: center;
    gap: 6px;
  }

  .form-option-code {
    font-size: 12px;
    color: #909399;
  }

  .form-preview-meta {
    display: flex;
    align-items: center;
    gap: 6px;
    font-size: 13px;
    color: #606266;
    margin-top: 4px;
  }

  .divider {
    color: #c0c4cc;
  }
</style>
