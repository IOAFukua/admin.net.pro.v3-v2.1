<template>
  <div class="workFlow-initiate-container">
    <el-card shadow="hover" :body-style="{ paddingBottom: '0' }" class="search-card">
      <el-form :model="state.queryParams" ref="queryForm">
        <el-row :gutter="10">
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="关键字">
              <el-input v-model="state.queryParams.keyword" placeholder="流程名称 / 编码" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="分类">
              <el-input v-model="state.queryParams.category" placeholder="请输入分类" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="流程类型">
              <el-radio-group v-model="state.flowFilterType">
                <el-radio-button label="custom" value="custom">自定义表单</el-radio-button>
                <el-radio-button label="business" value="business">业务表单</el-radio-button>
                <el-radio-button label="all" value="all">全部</el-radio-button>
              </el-radio-group>
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="24" :md="24" :lg="6" class="mb10">
            <el-form-item>
              <el-button-group>
                <el-button type="primary" icon="ele-Search" @click="handleQuery">查询</el-button>
                <el-button icon="ele-Refresh" @click="resetQuery">重置</el-button>
              </el-button-group>
            </el-form-item>
          </el-col>
        </el-row>
      </el-form>
    </el-card>

    <el-card shadow="hover" class="flow-list-card" style="margin-top: 5px">
      <div class="flow-list-body" v-loading="state.loading">
        <el-row :gutter="20">
          <el-col v-for="item in filteredFlows" :key="item.id" :xs="24" :sm="12" :md="8" :lg="6">
            <div class="flow-card" :class="{ active: state.selection && state.selection.id === item.id }" @click="handleFlowCardClick(item)">
              <!-- 装饰性渐变条 -->
              <div class="card-accent" :class="getFlowTypeAccentClass(item)"></div>

              <div class="card-content">
                <div class="card-header">
                  <div class="header-left">
                    <div class="icon-wrapper" :class="getFlowTypeIconClass(item)">
                      <SvgIcon :name="getFlowCardIcon(item)" :size="22" />
                    </div>
                    <div class="flow-info">
                      <h3 class="flow-name">{{ item.name }}</h3>
                      <span class="flow-code">{{ item.code || '未设置编码' }}</span>
                    </div>
                  </div>
                  <el-tag :type="getFlowTypeTagType(item)" effect="light" size="small" round>
                    {{ getFlowTypeText(item) }}
                  </el-tag>
                </div>

                <div class="card-stats">
                  <div class="stat-item">
                    <div class="stat-label">最新版本</div>
                    <div class="stat-value">
                      <span v-if="item.latestVersion" class="version-badge" :class="getFlowTypeIconClass(item)">v{{ item.latestVersion }}</span>
                      <span v-else class="version-badge unpublished">未发布</span>
                    </div>
                  </div>
                  <div class="stat-divider"></div>
                  <div class="stat-item">
                    <div class="stat-label">所属模块</div>
                    <div class="stat-value">{{ item.businessModule || '通用流程' }}</div>
                  </div>
                  <div class="stat-divider"></div>
                  <div class="stat-item">
                    <div class="stat-label">绑定表单</div>
                    <div class="stat-value">{{ item.formName || '未绑定' }}</div>
                  </div>
                </div>

                <div class="card-meta">
                  <div class="meta-item" v-if="item.category">
                    <el-icon><ele-Folder /></el-icon>
                    <span>{{ item.category }}</span>
                  </div>
                  <div class="meta-item">
                    <el-icon><ele-Timer /></el-icon>
                    <span style="margin-right: 20px">{{ item.createTime || '创建时间未知' }}</span>

                    <el-icon><ele-Timer /></el-icon>
                    <span>{{ item.latestPublishedTime || '发布时间未知' }}</span>
                  </div>
                </div>

                <div class="card-footer">
                  <el-button type="primary" :class="getFlowTypeButtonClass(item)" :disabled="!canStartFlow(item)" @click.stop="handleFlowPrimaryAction(item)">
                    <el-icon><ele-Promotion /></el-icon>
                    <span>{{ getFlowPrimaryActionText(item) }}</span>
                  </el-button>
                </div>
              </div>
            </div>
          </el-col>
        </el-row>
        <el-empty v-if="!state.loading && filteredFlows.length === 0" description="暂无流程" />
      </div>
      <el-pagination
        v-model:page-size="state.tableParams.pageSize"
        v-model:currentPage="state.tableParams.page"
        :page-sizes="[10, 20, 50]"
        :total="state.tableParams.total"
        @current-change="handleCurrentChange"
        @size-change="handleSizeChange"
        layout="total, sizes, prev, pager, next, jumper"
        background
        class="mt10"
      />
    </el-card>

    <el-dialog v-model="state.startDialogVisible" width="900px" draggable destroy-on-close :close-on-click-modal="false" @closed="resetFormDataOnly">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Promotion /> </el-icon>
          <span> {{ state.selection && (state.selection.name || state.selection.flowName) ? `发起流程 - ${state.selection.name || state.selection.flowName}` : '发起流程（自定义表单）' }} </span>
        </div>
      </template>

      <el-descriptions v-if="state.selection" :column="2" border class="mb10">
        <el-descriptions-item label="流程名称">{{ state.selection.name }}</el-descriptions-item>
        <el-descriptions-item label="流程编码">{{ state.selection.code || '-' }}</el-descriptions-item>
        <el-descriptions-item label="分类">{{ state.selection.category || '-' }}</el-descriptions-item>
        <el-descriptions-item label="版本">
          <span v-if="state.selection.latestVersion">v{{ state.selection.latestVersion }}</span>
          <span v-else>未发布</span>
        </el-descriptions-item>
      </el-descriptions>

      <el-divider border-style="dashed">表单信息</el-divider>

      <el-form ref="startFormRef" :model="state.startForm" :rules="startRules" label-width="auto" label-position="top">
        <el-form-item label="" prop="formData">
          <template v-if="formSchema && formSchema.widgetList">
            <v-form-render
              :key="`form-${state.startForm.definitionId}-${formMeta.version || '0'}`"
              ref="formRenderRef"
              :form-json="formSchema"
              :form-data="state.formRenderData"
              :disabled="false"
              @form-change="handleFormChange"
              style="margin: 10px 20px 20px 0"
            />
            <div class="form-meta" v-if="formMeta.version">
              <el-tag type="info">表单版本：v{{ formMeta.version }}</el-tag>
            </div>
          </template>
          <template v-else>
            <el-alert type="info" :closable="false" show-icon title="当前流程未绑定表单，仍可手动填写 JSON 数据" style="margin-bottom: 8px" />
            <el-input v-model="state.startForm.formData" type="textarea" :autosize="{ minRows: 6, maxRows: 10 }" placeholder='{"reason":"请假","days":3}' />
          </template>
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="state.startForm.remark" type="textarea" :autosize="{ minRows: 2, maxRows: 4 }" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button icon="ele-RefreshLeft" @click="resetStartForm">重置</el-button>
        <el-button type="primary" icon="ele-Promotion" :loading="state.submitLoading" @click="submitStart" :disabled="!state.startForm.definitionId"> 发起流程 </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts" name="WorkFlowInitiateProcess">
  import { reactive, ref, onMounted, computed } from 'vue'
  import { ElMessage, ElMessageBox } from 'element-plus'
  import { useRouter, useRoute } from 'vue-router'
  import { getFlowPage, startWorkflowInstance, getFlowDetail } from '@/api/workflow'
  import SvgIcon from '@/components/svgIcon/index.vue'
  import 'vform3-builds/dist/render.style.css'

  const router = useRouter()
  const route = useRoute()

  // 兼容旧业务模块逻辑的占位实现
  function getBusinessModuleOptions() {
    return []
  }

  async function loadBusinessData(_businessModule: string, _businessId: string) {
    // 自定义表单发起页面已不再直接加载业务数据
  }

  const businessModuleOptions = getBusinessModuleOptions()

  const isFromBusinessPage = computed(() => {
    return !!(route.query.businessModule && route.query.businessId)
  })

  interface WorkflowDefinitionItem {
    id: number
    flowId?: number
    flowCode?: string
    workflowCode?: string
    name?: string
    flowName?: string
    category?: string
    version?: number
    latestVersion?: number
    latestDefinitionId?: number
    isActive?: boolean
    isLatest?: boolean
    publishedTime?: string
    flowJson?: string
    businessModule?: string
    formName?: string
    createTime?: string
    [key: string]: any
  }

  const queryForm = ref()
  const startFormRef = ref()
  const formRenderRef = ref()

  const state = reactive({
    loading: false,
    submitLoading: false,
    tableData: [] as WorkflowDefinitionItem[],
    formRenderData: {} as Record<string, any>,
    selection: {} as WorkflowDefinitionItem,
    startDialogVisible: false,
    queryParams: {
      keyword: '',
      category: '',
      isActive: true
    },
    flowFilterType: 'all' as 'custom' | 'business' | 'all',
    tableParams: {
      page: 1,
      pageSize: 10,
      total: 0
    },
    startForm: {
      definitionId: null as number | null,
      workflowCode: '',
      flowName: '',
      formData: '',
      remark: '',
      businessModule: '' as string | undefined,
      businessId: '' as string | undefined
    }
  })

  const startRules = {
    formData: [
      {
        validator: (_: any, value: string, callback: any) => {
          if (formSchema.value) {
            callback()
            return
          }
          if (!value) {
            callback()
            return
          }
          try {
            JSON.parse(value)
            callback()
          } catch (error) {
            callback(new Error('请填写合法的 JSON 格式'))
          }
        },
        trigger: 'blur'
      }
    ]
  }

  onMounted(async () => {
    if (route.query.businessModule) {
      state.startForm.businessModule = route.query.businessModule as string
    }
    if (route.query.businessId) {
      state.startForm.businessId = route.query.businessId as string
      if (route.query.businessModule && route.query.businessId) {
        await loadBusinessData(route.query.businessModule as string, route.query.businessId as string)
      }
    }
    if (route.query.workflowCode) {
      // 自动选择流程逻辑
    }
    handleQuery()
  })

  const handleBusinessModuleChange = () => {
    state.startForm.businessId = ''
    state.formRenderData = {}
    if (isFromBusinessPage.value) {
      state.tableParams.page = 1
      handleQuery()
    }
  }

  const handleQuery = async () => {
    state.loading = true
    try {
      const params: any = {
        keyword: state.queryParams.keyword || undefined,
        category: state.queryParams.category || undefined,
        status: 1,
        page: state.tableParams.page,
        pageSize: state.tableParams.pageSize
      }

      const res = await getFlowPage(params)
      const items = res.data.result?.items ?? res.data?.data?.items ?? res.data?.items ?? []
      const total = res.data.result?.total ?? res.data?.data?.total ?? res.data?.total ?? 0

      state.tableData = items.filter((x: any) => x.latestDefinitionId)
      state.tableParams.total = total
    } finally {
      state.loading = false
    }
  }

  const resetQuery = () => {
    state.queryParams.keyword = ''
    state.queryParams.category = ''
    state.tableParams.page = 1
    handleQuery()
  }

  const handleSizeChange = (val: number) => {
    state.tableParams.pageSize = val
    handleQuery()
  }

  const handleCurrentChange = (val: number) => {
    state.tableParams.page = val
    handleQuery()
  }

  const formSchema = ref<any>(null)
  const formMeta = ref<{ version?: number }>({})

  const isBusinessFormFlow = (item: WorkflowDefinitionItem) => {
    return !!item.businessModule
  }

  const isCustomFormFlow = (item: WorkflowDefinitionItem) => {
    return !isBusinessFormFlow(item)
  }

  const filteredFlows = computed<WorkflowDefinitionItem[]>(() => {
    let list = state.tableData || []

    if (state.flowFilterType === 'custom') {
      list = list.filter((x) => isCustomFormFlow(x))
    } else if (state.flowFilterType === 'business') {
      list = list.filter((x) => isBusinessFormFlow(x))
    }

    return list
  })

  const getFlowTypeText = (item: WorkflowDefinitionItem) => {
    return isBusinessFormFlow(item) ? '业务表单' : '自定义表单'
  }

  const getFlowTypeTagType = (item: WorkflowDefinitionItem) => {
    return isBusinessFormFlow(item) ? 'warning' : 'primary'
  }

  const getFlowPrimaryActionText = (item: WorkflowDefinitionItem) => {
    return isBusinessFormFlow(item) ? '在业务页面发起' : '发起流程'
  }

  const canStartFlow = (item: WorkflowDefinitionItem) => {
    if (isBusinessFormFlow(item)) return false
    return !!(item.latestVersion || item.version || item.latestDefinitionId)
  }

  // 新增辅助方法
  const getFlowTypeIcon = (item: WorkflowDefinitionItem) => {
    return isBusinessFormFlow(item) ? 'ele-DataAnalysis' : 'ele-Cherry'
  }

  const getFlowCardIcon = (item: WorkflowDefinitionItem) => {
    return item.icon || getFlowTypeIcon(item)
  }

  const getFlowTypeAccentClass = (item: WorkflowDefinitionItem) => {
    return isBusinessFormFlow(item) ? 'accent-business' : 'accent-custom'
  }

  const getFlowTypeIconClass = (item: WorkflowDefinitionItem) => {
    return isBusinessFormFlow(item) ? 'icon-business' : 'icon-custom'
  }

  const getFlowTypeButtonClass = (item: WorkflowDefinitionItem) => {
    return isBusinessFormFlow(item) ? 'btn-business' : 'btn-custom'
  }

  const handleFlowCardClick = (item: WorkflowDefinitionItem) => {
    openStartDialogForFlow(item)
  }

  const handleFlowPrimaryAction = (item: WorkflowDefinitionItem) => {
    openStartDialogForFlow(item)
  }

  const openStartDialogForFlow = async (item: WorkflowDefinitionItem) => {
    if (isBusinessFormFlow(item)) {
      ElMessage.info('业务表单流程请在对应业务页面中发起，本页面仅支持自定义表单流程。')
      return
    }
    await selectDefinition(item)
    if (state.selection && state.selection.id === item.id) {
      state.startDialogVisible = true
    }
  }

  const convertFormDataToFieldNames = (formData: any, formSchema: any): any => {
    if (!formData || typeof formData !== 'object') {
      return formData
    }

    const keys = Object.keys(formData)
    const isIndexFormat = keys.length > 0 && keys.every((key) => /^\d+$/.test(key))

    if (!isIndexFormat) {
      return formData
    }

    const widgetList = formSchema?.widgetList || formSchema?.schema?.widgetList || []
    const fieldNameMap: { [key: number]: string } = {}

    const extractFields = (widgets: any[], index: number = 0): number => {
      if (!widgets || !Array.isArray(widgets)) {
        return index
      }

      for (const widget of widgets) {
        if (!widget || typeof widget !== 'object') {
          continue
        }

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

  const parseFormJson = (value?: string) => {
    if (!value || value.trim() === '') return null
    try {
      const parsed = JSON.parse(value)
      if (parsed && typeof parsed === 'object') {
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
      return parsed
    } catch (error) {
      console.error('[parseFormJson] 解析表单 JSON 失败:', error, value)
      return null
    }
  }

  const fetchFlowForm = async (flowId?: number | null) => {
    formSchema.value = null
    formMeta.value = {}
    if (!flowId) {
      console.warn('[fetchFlowForm] flowId 为空')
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
          }
        } catch (error) {
          console.error('[fetchFlowForm] 解析表单 Schema 失败', error)
          formSchema.value = null
        }
      } else {
        formSchema.value = null
      }
    } catch (error: any) {
      console.error('[fetchFlowForm] 获取流程表单信息失败', error)
      ElMessage.error(error?.message || '获取流程表单信息失败')
      formSchema.value = null
    }
  }

  const selectDefinition = async (row: WorkflowDefinitionItem) => {
    const isPublished = !!(row.version || row.latestVersion || row.latestDefinitionId)
    if (!isPublished) {
      ElMessage.warning('该流程尚未发布，无法发起')
      return
    }
    if (isBusinessFormFlow(row)) {
      ElMessage.info('业务表单流程请在对应业务页面中发起，本页面仅支持自定义表单流程。')
      return
    }
    state.selection = row
    const definitionId = (row as any).latestDefinitionId ?? row.id
    state.startForm.definitionId = definitionId
    state.startForm.workflowCode = row.workflowCode ?? row.flowCode ?? ''
    state.startForm.flowName = row.name || row.flowName || ''
    state.startForm.formData = ''
    await fetchFlowForm(row.id)

    if (state.startForm.businessModule && state.startForm.businessId) {
      await loadBusinessData(state.startForm.businessModule, state.startForm.businessId)
    }
  }

  const handleFormChange = (formData: any) => {
    if (formData) {
      if (Array.isArray(formData)) {
        if (formRenderRef.value && typeof formRenderRef.value.getFormData === 'function') {
          const result = formRenderRef.value.getFormData()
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

  const resetStartForm = () => {
    resetFormDataOnly()
  }

  const submitStart = async () => {
    if (!state.startForm.definitionId) {
      ElMessage.warning('请先选择流程')
      return
    }
    await startFormRef.value?.validate()
    state.submitLoading = true
    try {
      const payload: any = {
        definitionId: state.startForm.definitionId,
        remark: state.startForm.remark || undefined
      }
      if (state.startForm.workflowCode) payload.workflowCode = state.startForm.workflowCode

      if (formSchema.value && formRenderRef.value) {
        try {
          let formDataObj: any = {}

          if (typeof formRenderRef.value.getFormData === 'function') {
            const result = formRenderRef.value.getFormData()
            if (result && typeof result.then === 'function') {
              formDataObj = await result
            } else {
              formDataObj = result || {}
            }
          } else if (typeof formRenderRef.value.getFormJson === 'function') {
            const result = formRenderRef.value.getFormJson()
            if (result && typeof result.then === 'function') {
              const resolved = await result
              formDataObj = resolved?.formData || resolved || {}
            } else {
              formDataObj = result?.formData || result || {}
            }
          } else if (formRenderRef.value.formData) {
            formDataObj = formRenderRef.value.formData
          } else if (state.formRenderData && Object.keys(state.formRenderData).length > 0) {
            formDataObj = state.formRenderData
          }

          if (formDataObj && typeof formDataObj.then === 'function') {
            formDataObj = await formDataObj
          }

          if (Array.isArray(formDataObj)) {
            if (state.formRenderData && typeof state.formRenderData === 'object' && !Array.isArray(state.formRenderData)) {
              formDataObj = state.formRenderData
            } else {
              formDataObj = {}
            }
          }

          if (!formDataObj || typeof formDataObj !== 'object' || Array.isArray(formDataObj)) {
            formDataObj = {}
          }

          const keys = Object.keys(formDataObj)
          const isIndexFormat = keys.length > 0 && keys.every((key) => /^\d+$/.test(key))

          if (isIndexFormat) {
            formDataObj = convertFormDataToFieldNames(formDataObj, formSchema.value)
          }

          payload.formData = JSON.stringify(formDataObj)
        } catch (error) {
          console.error('[发起流程] 获取表单数据失败:', error)
          payload.formData = '{}'
        }
      } else if (state.startForm.formData) {
        payload.formData = state.startForm.formData
      } else if (formSchema.value) {
        payload.formData = '{}'
      }

      const res = await startWorkflowInstance(payload)
      const instanceCode = res.data?.result?.instanceCode || res.data?.data?.instanceCode

      if (instanceCode) {
        state.startDialogVisible = false
        ElMessageBox.confirm(
          `<div style="text-align: left; line-height: 1.8;">
					<p style="margin: 0 0 12px 0; font-size: 14px; color: #303133;"><strong>流程已成功发起！</strong></p>
					<p style="margin: 0 0 8px 0; font-size: 13px; color: #606266;">流程实例编码：<span style="color: #409eff; font-weight: 600;">${instanceCode}</span></p>
					<p style="margin: 8px 0 0 0; font-size: 12px; color: #909399;">请选择下一步操作：</p>
				</div>`,
          '发起成功',
          {
            confirmButtonText: '查看我发起的流程',
            cancelButtonText: '继续发起',
            distinguishCancelAndClose: true,
            type: 'success',
            showClose: false,
            dangerouslyUseHTMLString: true
          }
        )
          .then(() => {
            router.push('/workFlow/myInitiatedTasks')
          })
          .catch((action) => {
            if (action === 'cancel') {
              resetFormDataOnly()
              ElMessage.info('表单已清空，您可以继续填写信息发起新流程')
            }
          })
      } else {
        state.startDialogVisible = false
        ElMessage.success('流程已发起')
        resetFormDataOnly()
      }
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error(error?.message || '发起流程失败')
      }
    } finally {
      state.submitLoading = false
    }
  }

  const resetFormDataOnly = () => {
    state.startForm.formData = ''
    state.startForm.remark = ''
    state.formRenderData = {}
    startFormRef.value?.clearValidate()
  }
</script>

<style scoped>
  /* .workFlow-initiate-container .search-card {
	border-radius: 16px;
	background: rgba(255, 255, 255, 0.96);
} */

  .flow-list-card {
    border-radius: 16px;
    overflow: hidden;
    padding: 8px;
    /* background: #f8fafc; */
  }

  .flow-list-body {
    padding: 20px 16px 8px;
  }

  /* 现代化卡片设计 */
  .flow-card {
    position: relative;
    border-radius: 15px;
    margin-bottom: 24px;
    background: #ffffff;
    cursor: pointer;
    transition: all 0.35s cubic-bezier(0.2, 0.9, 0.4, 1.1);
    box-shadow:
      0 2px 8px rgba(0, 0, 0, 0.04),
      0 1px 2px rgba(0, 0, 0, 0.02);
    overflow: hidden;
  }

  .flow-card:hover {
    transform: translateY(-6px);
  }

  /* 自定义表单卡片 - primary 主题色阴影 */
  .flow-card:has(.accent-custom):hover {
    box-shadow: 0 20px 35px -12px var(--el-color-primary-light-3);
  }

  /* 业务表单卡片 - warning 主题色阴影 */
  .flow-card:has(.accent-business):hover {
    box-shadow: 0 20px 35px -12px var(--el-color-warning-light-3);
  }

  .flow-card.active {
    border: 1px dashed var(--el-color-primary-light-5);
    /* box-shadow: 0 4px 12px rgba(0, 0, 0, 0.05);
	background: linear-gradient(135deg, #ffffff 0%, #f8faff 100%); */
  }

  /* 装饰性渐变条 - 默认显示 */
  .card-accent {
    position: absolute;
    top: 0;
    left: 0;
    right: 0;
    height: 8px;
  }

  .card-accent.accent-custom {
    background: linear-gradient(90deg, var(--el-color-primary) 0%, var(--el-color-primary-light-5) 100%);
  }

  .card-accent.accent-business {
    background: linear-gradient(90deg, var(--el-color-warning) 0%, var(--el-color-warning-light-5) 100%);
  }

  /* 悬停时播放从左到右的动画 */
  .flow-card:hover .card-accent {
    animation: slideIn 0.6s ease;
  }

  @keyframes slideIn {
    0% {
      transform: translateX(-100%);
      opacity: 0;
    }
    100% {
      transform: translateX(0);
      opacity: 1;
    }
  }

  .card-content {
    padding: 20px;
  }

  .card-header {
    display: flex;
    align-items: flex-start;
    justify-content: space-between;
    margin-bottom: 20px;
  }

  .header-left {
    display: flex;
    align-items: center;
    gap: 14px;
    flex: 1;
    min-width: 0;
  }

  .icon-wrapper {
    width: 48px;
    height: 48px;
    border-radius: 18px;
    display: flex;
    align-items: center;
    justify-content: center;
    background: linear-gradient(135deg, rgba(64, 158, 255, 0.12) 0%, rgba(64, 158, 255, 0.05) 100%);
    color: var(--el-color-primary);
    transition: all 0.3s ease;
    flex-shrink: 0;
  }

  .icon-wrapper.icon-custom {
    background: linear-gradient(135deg, var(--el-color-primary-light-9) 0%, var(--el-color-primary-light-9) 100%);
    color: var(--el-color-primary);
  }

  .icon-wrapper.icon-business {
    background: linear-gradient(135deg, rgba(230, 162, 60, 0.12) 0%, rgba(230, 162, 60, 0.05) 100%);
    color: #e6a23c;
  }

  .flow-info {
    flex: 1;
    min-width: 0;
  }

  .flow-name {
    margin: 0 0 6px 0;
    font-size: 16px;
    font-weight: 600;
    color: #1e293b;
    letter-spacing: -0.2px;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .flow-code {
    font-size: 12px;
    color: #94a3b8;
    font-family: 'Monaco', 'Menlo', monospace;
  }

  /* 统计数据区域 */
  .card-stats {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 12px 0;
    margin-bottom: 16px;
    border-top: 1px solid #f1f5f9;
    border-bottom: 1px solid #f1f5f9;
    background: #fafcff;
  }

  .stat-item {
    flex: 1;
    text-align: center;
  }

  .stat-label {
    font-size: 11px;
    font-weight: 500;
    color: #94a3b8;
    text-transform: uppercase;
    letter-spacing: 0.5px;
    margin-bottom: 6px;
  }

  .stat-value {
    font-size: 13px;
    font-weight: 600;
    color: #334155;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .version-badge {
    display: inline-block;
    padding: 2px 8px;
    /* background: var(--el-color-primary-light-9); */
    /* color: var(--el-color-primary); */
    border-radius: 20px;
    font-size: 12px;
    font-weight: 600;
    font-family: monospace;
  }

  .version-badge.icon-custom {
    background: var(--el-color-primary-light-7);
    color: var(--el-color-primary);
  }

  .version-badge.icon-business {
    background: var(--el-color-warning-light-7);
    color: var(--el-color-warning);
  }

  .version-badge.unpublished {
    background: #f5f5f5;
    color: #999;
  }

  .stat-divider {
    width: 1px;
    height: 24px;
    background: #e2e8f0;
  }

  /* 元数据区域 */
  .card-meta {
    display: flex;
    gap: 20px;
    margin-bottom: 20px;
    padding: 0 4px;
  }

  .meta-item {
    display: flex;
    align-items: center;
    gap: 6px;
    font-size: 12px;
    color: #64748b;
  }

  .meta-item .el-icon {
    font-size: 14px;
  }

  /* 卡片底部按钮区域 */
  .card-footer {
    display: flex;
    justify-content: flex-end;
    padding-top: 10px;
    margin-bottom: -10px;
    border-top: 1px solid #f0f2f5;
  }

  .card-footer .el-button {
    border-radius: 40px;
    padding: 8px 20px;
    font-weight: 500;
    transition: all 0.2s ease;
    display: inline-flex;
    align-items: center;
    gap: 6px;
  }

  .card-footer .el-button:hover {
    transform: translateY(-1px);
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.1);
  }

  .card-footer .el-button.btn-custom {
    background: linear-gradient(135deg, var(--el-color-primary) 0%, var(--el-color-primary-light-3) 100%);
    border: none;
  }

  .card-footer .el-button.btn-custom:hover {
    background: linear-gradient(135deg, var(--el-color-primary) 0%, var(--el-color-primary) 100%);
  }

  .card-footer .el-button.btn-business {
    background: linear-gradient(135deg, var(--el-color-warning) 0%, var(--el-color-warning-light-3) 100%);
    border: none;
  }

  .card-footer .el-button.btn-business:hover {
    background: linear-gradient(135deg, var(--el-color-warning) 0%, var(--el-color-warning) 100%);
  }

  /* 响应式调整 */
  @media (max-width: 768px) {
    .flow-card {
      margin-bottom: 16px;
    }

    .card-content {
      padding: 16px;
    }

    .icon-wrapper {
      width: 40px;
      height: 40px;
      border-radius: 14px;
    }

    .flow-name {
      font-size: 14px;
    }

    .stat-value {
      font-size: 12px;
    }
  }

  .mb10 {
    margin-bottom: 10px;
  }

  .mt10 {
    margin-top: 10px;
  }

  :deep(.el-input),
  :deep(.el-select) {
    width: 100%;
  }

  .form-meta {
    margin-left: 20px;
  }
</style>
