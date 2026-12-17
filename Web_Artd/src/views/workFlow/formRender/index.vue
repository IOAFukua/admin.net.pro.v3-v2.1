<template>
  <div class="form-render-container" v-loading="state.loading" element-loading-text="加载中...">
    <div v-if="!state.loading && !isValidFormSchema" class="empty-wrapper">
      <el-empty description="该流程未绑定表单" />
    </div>
    <div v-else-if="!state.loading && isValidFormSchema" class="form-wrapper">
      <el-card shadow="hover" class="form-card">
        <template #header>
          <div class="form-header">
            <span class="form-title">{{ state.flowName || '填写表单' }}</span>
            <el-tag v-if="formMeta.version" type="info">表单版本：v{{ formMeta.version }}</el-tag>
          </div>
        </template>
        <v-form-render
          v-if="isValidFormSchema"
          :key="`form-${state.flowId}-${formMeta.version || '0'}`"
          ref="vFormRef"
          :form-json="formSchema"
          :form-data="state.formRenderData"
          :disabled="state.readonly"
          @form-change="handleFormChange"
        />
      </el-card>
      <div v-if="!state.readonly" class="form-actions">
        <el-button @click="handleCancel">取消</el-button>
        <el-button type="primary" :loading="state.submitting" @click="handleSubmit">提交</el-button>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts" name="WorkFlowFormRender">
  import { reactive, ref, onMounted, computed } from 'vue'
  import { useRoute, useRouter } from 'vue-router'
  import { ElMessage, ElMessageBox } from 'element-plus'
  import 'vform3-builds/dist/render.style.css'

  import { getFlowDetail, getWorkflowInstance, startWorkflowInstance } from '@/api/workflow'

  const route = useRoute()
  const router = useRouter()
  const vFormRef = ref()

  const state = reactive({
    loading: false,
    submitting: false,
    flowId: '',
    flowName: '',
    definitionId: '',
    workflowCode: '',
    formRenderData: {} as Record<string, any>,
    remark: '', // 备注字段
    readonly: false // 只读模式
  })

  const formSchema = ref<any>(null)
  const formMeta = ref<{ version?: number }>({})

  // 验证 formSchema 是否有效（必须有 formConfig 和 widgetList）
  const isValidFormSchema = computed(() => {
    if (!formSchema.value || typeof formSchema.value !== 'object') {
      return false
    }
    // 确保有 formConfig 属性
    if (!formSchema.value.formConfig || typeof formSchema.value.formConfig !== 'object') {
      return false
    }
    // 确保有 widgetList 属性（可以是空数组）
    if (!Array.isArray(formSchema.value.widgetList)) {
      return false
    }
    return true
  })

  // 检测是否在webview环境中
  const isInWebview = () => {
    try {
      // 检查是否有父窗口且不是自己（uni-app webview）
      if (window.parent !== window) {
        return true
      }
      // 检查是否有 uni-app 标识
      if ((window as any).uni || (window as any).plus) {
        return true
      }
      // 检查是否有 iOS/Android webview 标识
      if ((window as any).webkit?.messageHandlers || (window as any).Android) {
        return true
      }
      // 检查 userAgent 中是否包含 uni-app 标识
      const ua = navigator.userAgent || ''
      if (ua.includes('uni-app') || ua.includes('Html5Plus')) {
        return true
      }
      return false
    } catch (e) {
      // 跨域情况下会抛出异常，说明在iframe或webview中
      return true
    }
  }

  // 解析表单 JSON，确保格式符合 VForm3 渲染器要求
  const parseFormJson = (value?: string) => {
    if (!value || value.trim() === '') return null
    try {
      const parsed = JSON.parse(value)
      // VForm3 渲染器期望的格式是包含 widgetList 的对象
      if (parsed && typeof parsed === 'object') {
        // 优先使用顶层的 widgetList（如果存在且是数组）
        if (parsed.widgetList && Array.isArray(parsed.widgetList)) {
          return {
            widgetList: parsed.widgetList,
            formConfig: parsed.formConfig ||
              parsed.schema?.formConfig || {
                labelWidth: 80,
                labelPosition: 'left',
                size: 'default',
                modelName: 'formData',
                refName: 'vForm',
                rulesName: 'rules'
              },
            ...Object.keys(parsed)
              .filter((k) => k !== 'schema')
              .reduce((acc, k) => {
                if (k !== 'widgetList' && k !== 'formConfig') {
                  acc[k] = parsed[k]
                }
                return acc
              }, {} as any)
          }
        }
        // 如果顶层没有 widgetList，尝试从 schema 中提取
        if (parsed.schema && typeof parsed.schema === 'object') {
          if (parsed.schema.widgetList && Array.isArray(parsed.schema.widgetList)) {
            return {
              widgetList: parsed.schema.widgetList,
              formConfig: parsed.schema.formConfig ||
                parsed.formConfig || {
                  labelWidth: 80,
                  labelPosition: 'left',
                  size: 'default',
                  modelName: 'formData',
                  refName: 'vForm',
                  rulesName: 'rules'
                },
              ...Object.keys(parsed)
                .filter((k) => k !== 'schema')
                .reduce((acc, k) => {
                  if (k !== 'widgetList' && k !== 'formConfig') {
                    acc[k] = parsed[k]
                  }
                  return acc
                }, {} as any)
            }
          }
        }
        // 如果是数组，说明是旧格式的 widgetList，包装成标准格式
        if (Array.isArray(parsed)) {
          return {
            widgetList: parsed,
            formConfig: {
              labelWidth: 80,
              labelPosition: 'left',
              size: 'default',
              modelName: 'formData',
              refName: 'vForm',
              rulesName: 'rules'
            }
          }
        }
        // 如果都没有，返回空格式（至少保证格式正确）
        return {
          widgetList: [],
          formConfig: {
            labelWidth: 80,
            labelPosition: 'left',
            size: 'default',
            modelName: 'formData',
            refName: 'vForm',
            rulesName: 'rules'
          }
        }
      }
      // 如果 parsed 不是对象，或者解析失败，返回 null
      // 如果 parsed 是对象但没有 widgetList，确保有 formConfig
      if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) {
        return {
          ...parsed,
          widgetList: parsed.widgetList || [],
          formConfig: parsed.formConfig || {
            labelWidth: 80,
            labelPosition: 'left',
            size: 'default',
            modelName: 'formData',
            refName: 'vForm',
            rulesName: 'rules'
          }
        }
      }
      return null
    } catch (error) {
      console.error('[parseFormJson] 解析表单 JSON 失败:', error, value)
      return null
    }
  }

  // 将数组索引格式的表单数据转换为字段名格式
  const convertFormDataToFieldNames = (formData: any, formSchema: any): any => {
    if (!formData || typeof formData !== 'object') {
      return formData
    }

    // 检查是否是数组索引格式（键都是数字字符串）
    const keys = Object.keys(formData)
    const isIndexFormat = keys.length > 0 && keys.every((key) => /^\d+$/.test(key))

    if (!isIndexFormat) {
      // 已经是字段名格式，直接返回
      return formData
    }

    // 从 formSchema 中提取字段名映射
    const widgetList = formSchema?.widgetList || formSchema?.schema?.widgetList || []
    const fieldNameMap: { [key: number]: string } = {}

    // 递归提取所有字段的 name 和索引
    const extractFields = (widgets: any[], index: number = 0): number => {
      if (!widgets || !Array.isArray(widgets)) {
        return index
      }

      for (const widget of widgets) {
        if (!widget || typeof widget !== 'object') {
          continue
        }

        // 处理容器组件的子组件
        if (widget.type === 'grid' && widget.cols && Array.isArray(widget.cols)) {
          index = extractFields(widget.cols, index)
        } else if (widget.type === 'table' && widget.columns && Array.isArray(widget.columns)) {
          for (const column of widget.columns) {
            if (column.widgetList && Array.isArray(column.widgetList)) {
              index = extractFields(column.widgetList, index)
            }
          }
        } else if (widget.type === 'tabs' && widget.tabs && Array.isArray(widget.tabs)) {
          for (const tab of widget.tabs) {
            if (tab.widgetList && Array.isArray(tab.widgetList)) {
              index = extractFields(tab.widgetList, index)
            }
          }
        } else if (widget.type === 'sub-form' && widget.widgetList && Array.isArray(widget.widgetList)) {
          index = extractFields(widget.widgetList, index)
        } else if (widget.widgetList && Array.isArray(widget.widgetList) && widget.widgetList.length > 0) {
          index = extractFields(widget.widgetList, index)
        }

        // 处理表单字段
        if (widget.formItemFlag === true) {
          const fieldName = widget.name || widget.fieldName || widget.options?.name || widget.options?.fieldName
          if (fieldName) {
            fieldNameMap[index] = fieldName
            index++
          }
        }
      }
      return index
    }

    extractFields(widgetList)

    // 转换数据格式
    const convertedData: any = {}
    keys.forEach((key) => {
      const keyIndex = parseInt(key)
      const fieldName = fieldNameMap[keyIndex]
      if (fieldName) {
        convertedData[fieldName] = formData[key]
      } else {
        convertedData[key] = formData[key]
      }
    })

    return convertedData
  }

  // 加载流程表单
  const fetchFlowForm = async (flowId?: number | null) => {
    formSchema.value = null
    formMeta.value = {}
    if (!flowId) {
      console.warn('[fetchFlowForm] flowId 为空，无法获取表单')
      return
    }
    try {
      const res = await getFlowDetail({ id: flowId })
      const detail = res.data?.result ?? res.data?.data ?? res.data
      const formJson = detail?.formJson || detail?.FormJson

      if (formJson) {
        try {
          const parsedFormJson = parseFormJson(formJson)
          if (parsedFormJson) {
            formSchema.value = parsedFormJson
            formMeta.value = { version: detail.formVersion || detail.FormVersion }
          } else {
            formSchema.value = null
            console.warn('[fetchFlowForm] 解析后的表单 Schema 为空')
          }
        } catch (error) {
          console.error('[fetchFlowForm] 解析表单 Schema 失败', error)
          formSchema.value = null
        }
      } else {
        formSchema.value = null
        console.warn('[fetchFlowForm] 流程详情中未找到 formJson 字段', detail)
      }

      // 保存流程信息
      if (detail) {
        state.flowName = detail.name || detail.flowName || ''
        // 确保 definitionId 是字符串或数字类型（优先使用 latestDefinitionId）
        const defId = detail.latestDefinitionId || detail.id
        state.definitionId = defId ? String(defId) : ''
        state.workflowCode = detail.workflowCode || detail.code || ''
      }
    } catch (error: any) {
      console.error('[fetchFlowForm] 获取流程表单信息失败', error)
      ElMessage.error(error?.message || '获取流程表单信息失败')
      formSchema.value = null
    }
  }

  // 表单数据变化事件处理
  const handleFormChange = (formData: any) => {
    if (formData) {
      if (Array.isArray(formData)) {
        // 如果是数组格式，尝试从渲染器获取实际数据
        if (vFormRef.value && typeof vFormRef.value.getFormData === 'function') {
          const result = vFormRef.value.getFormData()
          if (result && typeof result.then === 'function') {
            result
              .then((data: any) => {
                if (data && typeof data === 'object' && !Array.isArray(data)) {
                  state.formRenderData = { ...data }
                }
              })
              .catch((err: any) => {
                console.error('[表单变化] 获取数据失败:', err)
              })
          } else if (result && typeof result === 'object' && !Array.isArray(result)) {
            state.formRenderData = { ...result }
          }
        }
      } else if (typeof formData === 'object' && !Array.isArray(formData)) {
        state.formRenderData = { ...formData }
      }
    }
  }

  // 提交表单
  const handleSubmit = async () => {
    // 确保 definitionId 存在且有效
    if (!state.definitionId) {
      ElMessage.error('流程定义ID不存在，无法提交')
      return
    }

    if (!vFormRef.value) {
      ElMessage.warning('表单未初始化')
      return
    }

    state.submitting = true
    try {
      // 构建提交参数
      const payload: any = {
        definitionId: Number(state.definitionId), // 确保是数字类型
        remark: state.remark || undefined
      }

      // 添加workflowCode（如果存在）
      if (state.workflowCode) {
        payload.workflowCode = state.workflowCode
      }

      // 如果有表单，获取表单数据
      if (formSchema.value && vFormRef.value) {
        try {
          // VForm3 渲染器获取表单数据
          // 优先尝试从渲染器获取最新数据
          let formDataObj: any = {}

          // 方法1：尝试 getFormData() 方法（VForm3 推荐方法，可能是异步）
          if (typeof vFormRef.value.getFormData === 'function') {
            const result = vFormRef.value.getFormData()
            // 如果是 Promise，需要等待
            if (result && typeof result.then === 'function') {
              formDataObj = await result
            } else {
              formDataObj = result || {}
            }
          }
          // 方法2：尝试 getFormJson() 方法（返回 { formData, widgetList, ... }）
          else if (typeof vFormRef.value.getFormJson === 'function') {
            const result = vFormRef.value.getFormJson()
            // 如果是 Promise，需要等待
            if (result && typeof result.then === 'function') {
              const resolved = await result
              formDataObj = resolved?.formData || resolved || {}
            } else {
              formDataObj = result?.formData || result || {}
            }
          }
          // 方法3：直接访问 formData 属性
          else if (vFormRef.value.formData) {
            formDataObj = vFormRef.value.formData
          }
          // 方法4：使用 state.formRenderData（如果事件监听成功）
          else if (state.formRenderData && Object.keys(state.formRenderData).length > 0) {
            formDataObj = state.formRenderData
          }

          // 确保 formDataObj 是对象而不是 Promise
          if (formDataObj && typeof formDataObj.then === 'function') {
            formDataObj = await formDataObj
          }

          // 如果是数组，转换为对象格式
          if (Array.isArray(formDataObj)) {
            // 数组格式可能是 VForm3 的内部格式，需要特殊处理
            // 先尝试从 state.formRenderData 获取
            if (state.formRenderData && typeof state.formRenderData === 'object' && !Array.isArray(state.formRenderData)) {
              formDataObj = state.formRenderData
            } else {
              // 如果 state.formRenderData 也是数组，尝试构建对象
              formDataObj = {}
            }
          }

          // 确保是对象
          if (!formDataObj || typeof formDataObj !== 'object' || Array.isArray(formDataObj)) {
            formDataObj = {}
          }

          // 检查是否是数组索引格式
          const keys = Object.keys(formDataObj)
          const isIndexFormat = keys.length > 0 && keys.every((key) => /^\d+$/.test(key))

          // 如果是数组索引格式，转换为字段名格式
          if (isIndexFormat) {
            formDataObj = convertFormDataToFieldNames(formDataObj, formSchema.value)
          }

          payload.formData = JSON.stringify(formDataObj)
        } catch (error) {
          console.error('[提交表单] 获取表单数据失败:', error)
          // 如果获取失败，传递空对象
          payload.formData = '{}'
        }
      } else if (formSchema.value) {
        // 有表单但没有数据，传递空对象
        payload.formData = '{}'
      }

      // 调用API提交表单
      const res = await startWorkflowInstance(payload)
      const instanceCode = res.data?.result?.instanceCode || res.data?.data?.instanceCode

      // 提交成功后，清空表单并显示提示
      if (vFormRef.value && typeof vFormRef.value.resetForm === 'function') {
        vFormRef.value.resetForm()
      }
      state.formRenderData = {}

      // 显示成功提示
      if (instanceCode) {
        ElMessageBox.alert(
          `<div style="text-align: left; line-height: 1.8;">
					<p style="margin: 0 0 12px 0; font-size: 14px; color: #303133;"><strong>流程已成功发起！</strong></p>
					<p style="margin: 0; font-size: 13px; color: #606266;">流程实例编码：<span style="color: #409eff; font-weight: 600;">${instanceCode}</span></p>
				</div>`,
          '发起成功',
          {
            type: 'success',
            showClose: false,
            dangerouslyUseHTMLString: true,
            confirmButtonText: '确定'
          }
        )
      } else {
        ElMessage.success('流程已发起')
      }
    } catch (error: any) {
      if (error !== 'cancel') {
        const errorMessage = error?.response?.data?.message || error?.data?.message || error?.message || '提交失败'
        ElMessage.error(errorMessage)
      }
    } finally {
      state.submitting = false
    }
  }

  // 取消
  const handleCancel = () => {
    window.history.back()
  }

  // 初始化
  onMounted(async () => {
    // 从URL参数获取流程ID
    const flowId = route.query.flowId as string
    const definitionId = route.query.definitionId as string
    const workflowCode = route.query.workflowCode as string
    const formDataStr = route.query.formData as string
    const readonly = route.query.readonly as string

    // 从URL参数获取token（移动端webview传递）
    const token = route.query._token as string
    const refreshToken = route.query._refreshToken as string

    // 如果URL中有token，存储到LocalStorage（用于webview环境）
    if (token && isInWebview()) {
      try {
        // 使用Local存储token（与Web端的token存储方式一致）
        const { Local } = await import('@/utils/storage')
        Local.set('access-token', token)
        if (refreshToken) {
          Local.set('x-access-token', refreshToken)
        }
      } catch (error) {
        console.error('[onMounted] 存储Token失败:', error)
      }
    }

    // 设置只读模式
    state.readonly = readonly === 'true' || readonly === '1'

    if (flowId) {
      state.flowId = flowId
      state.loading = true
      await fetchFlowForm(Number(flowId))
      state.loading = false
    }

    if (definitionId) {
      // 确保 definitionId 是字符串类型
      state.definitionId = String(definitionId)
    }
    if (workflowCode) {
      state.workflowCode = decodeURIComponent(workflowCode)
    }

    // 如果有预填充的表单数据，解析并填充
    if (formDataStr) {
      try {
        const parsedFormData = JSON.parse(decodeURIComponent(formDataStr))
        state.formRenderData = parsedFormData
      } catch (error) {
        console.error('解析预填充表单数据失败:', error)
      }
    }

    // 通知APP端页面已准备好（可选，App端已不再处理ready消息）
  })
</script>

<style scoped>
  .form-render-container {
    min-height: 100vh;

    background: #f5f7fa;
  }

  .loading-wrapper,
  .empty-wrapper {
    display: flex;
    align-items: center;
    justify-content: center;
    min-height: 400px;
  }

  .form-wrapper {
    max-width: 1200px;
    margin: 0 auto;
  }

  .form-card {
    margin-bottom: 20px;
  }

  .form-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
  }

  .form-title {
    font-size: 16px;
    font-weight: 600;
    color: #303133;
  }

  .form-actions {
    display: flex;
    justify-content: flex-end;
    gap: 12px;
    padding: 20px;
    background: #fff;
    border-radius: 4px;
    box-shadow: 0 2px 12px rgba(0, 0, 0, 0.1);
  }

  :deep(.v-form-container) {
    padding: 0;
  }
</style>
