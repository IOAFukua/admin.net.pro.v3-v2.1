<template>
  <div class="workFlow-formDesign-container">
    <el-card shadow="hover" :body-style="{ paddingBottom: '0' }">
      <el-form :model="state.queryParams" ref="queryForm">
        <el-row :gutter="10">
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="关键字">
              <el-input v-model="state.queryParams.keyword" placeholder="表单名称 / 编码" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10" v-if="showAdvanceQueryUI">
            <el-form-item label="分类">
              <el-input v-model="state.queryParams.category" placeholder="请输入分类" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10" v-if="showAdvanceQueryUI">
            <el-form-item label="发布状态">
              <el-select v-model="state.queryParams.isPublished" placeholder="全部状态" clearable>
                <el-option label="已发布" :value="true" />
                <el-option label="未发布" :value="false" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10" v-if="showAdvanceQueryUI">
            <el-form-item label="状态">
              <el-select v-model="state.queryParams.status" placeholder="全部状态" clearable>
                <el-option label="启用" :value="1" />
                <el-option label="停用" :value="0" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="24" :md="24" :lg="12" class="mb10">
            <el-form-item>
              <el-button-group>
                <el-button type="primary" icon="ele-Search" @click="handleQuery">查询</el-button>
                <el-button icon="ele-Refresh" @click="resetQuery">重置</el-button>
              </el-button-group>
              <el-button type="primary" icon="ele-Plus" style="margin-left: 20px" @click="openCreate">新建表单</el-button>
              <el-button icon="ele-ArrowDown" text style="margin-left: 5px" v-if="!showAdvanceQueryUI" @click="changeAdvanceQueryUI" />
              <el-button icon="ele-ArrowUp" text style="margin-left: 5px" v-else @click="changeAdvanceQueryUI" />
            </el-form-item>
          </el-col>
        </el-row>
      </el-form>
    </el-card>

    <el-card class="full-table" shadow="hover" style="margin-top: 5px">
      <el-table :data="state.tableData" v-loading="state.loading" border row-key="id">
        <el-table-column type="index" label="序号" width="60" align="center" />
        <el-table-column prop="name" label="表单名称" min-width="120" show-overflow-tooltip />
        <el-table-column prop="code" label="表单编码" min-width="120" show-overflow-tooltip />
        <el-table-column prop="category" label="分类" align="center">
          <template #default="{ row }">
            {{ row.category || '-' }}
          </template>
        </el-table-column>
        <el-table-column prop="description" label="描述" show-overflow-tooltip />
        <el-table-column prop="icon" label="图标" align="center">
          <template #default="{ row }">
            <span v-if="row.icon" class="icon-cell">
              <SvgIcon :name="row.icon" :size="18" />
            </span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column prop="version" label="版本号" width="100" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.isPublished" type="success">v{{ row.version }}</el-tag>
            <span v-else>v{{ row.version }}</span>
          </template>
        </el-table-column>
        <el-table-column prop="isPublished" label="发布状态" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.isPublished" type="success">已发布</el-tag>
            <el-tag v-else type="info">未发布</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="status" label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-switch v-model="row.status" :active-value="1" :inactive-value="0" @change="(val: number) => handleStatusChange(row, val)" />
          </template>
        </el-table-column>
        <el-table-column prop="remark" label="备注" show-overflow-tooltip />
        <el-table-column prop="createTime" label="创建时间" width="180" align="center" show-overflow-tooltip>
          <template #default="{ row }">
            <span v-if="row.createTime">{{ formatDateTime(row.createTime) }}</span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column prop="publishedTime" label="发布时间" width="180" align="center" show-overflow-tooltip>
          <template #default="{ row }">
            <span v-if="row.publishedTime">{{ formatDateTime(row.publishedTime) }}</span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column label="操作" fixed="right" width="400" align="center">
          <template #default="{ row }">
            <el-button text type="primary" icon="ele-Edit" @click="openEdit(row)">编辑</el-button>
            <el-button text type="danger" icon="ele-Delete" @click="handleDelete(row)">删除</el-button>
            <el-button text type="primary" icon="ele-EditPen" @click="openDesign(row)">设计</el-button>
            <el-button text type="success" icon="ele-Position" @click="openPublish(row)" :disabled="!row.schemaJson || row.schemaJson.trim() === '' || row.isPublished">发布</el-button>
            <el-button v-if="row.isPublished" text type="warning" icon="ele-RefreshLeft" @click="handleUnpublish(row)">取消发布</el-button>
          </template>
        </el-table-column>
      </el-table>
      <el-pagination
        v-model:page-size="state.tableParams.pageSize"
        v-model:currentPage="state.tableParams.page"
        :page-sizes="[10, 20, 50, 100]"
        :total="state.tableParams.total"
        @current-change="handleCurrentChange"
        @size-change="handleSizeChange"
        layout="total, sizes, prev, pager, next, jumper"
        background
      />
    </el-card>

    <!-- 表单编辑对话框 -->
    <el-dialog v-model="formDialog.visible" draggable width="600px" :close-on-click-modal="false" @close="resetFormDialog">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Edit /> </el-icon>
          <span> {{ formDialog.title }} </span>
        </div>
      </template>

      <el-form :model="formDialog.form" ref="formDialogRef" :rules="formDialog.rules" label-width="auto">
        <el-form-item label="表单名称" prop="name">
          <el-input v-model="formDialog.form.name" placeholder="请输入表单名称" maxlength="64" show-word-limit />
        </el-form-item>
        <el-form-item label="表单编码" prop="code">
          <el-input v-model="formDialog.form.code" placeholder="留空自动生成" maxlength="64" show-word-limit />
        </el-form-item>
        <el-form-item label="分类">
          <el-input v-model="formDialog.form.category" placeholder="请输入分类" maxlength="32" show-word-limit />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="formDialog.form.description" type="textarea" :rows="3" placeholder="请输入描述" maxlength="256" show-word-limit />
        </el-form-item>
        <el-form-item label="图标">
          <IconSelector v-model="formDialog.form.icon" :size="getGlobalComponentSize" placeholder="图标" type="all" />
        </el-form-item>
        <el-form-item label="状态">
          <el-radio-group v-model="formDialog.form.status">
            <el-radio :label="1" :value="1">启用</el-radio>
            <el-radio :label="0" :value="0">停用</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="formDialog.form.remark" type="textarea" :rows="3" placeholder="请输入备注" maxlength="512" show-word-limit />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button icon="ele-CircleCloseFilled" @click="formDialog.visible = false">取消</el-button>
        <el-button type="primary" icon="ele-CircleCheckFilled" @click="handleFormSubmit" :loading="formDialog.loading">确定</el-button>
      </template>
    </el-dialog>

    <!-- 表单设计器对话框 -->
    <el-dialog v-model="designerDialog.visible" title="表单设计" :close-on-click-modal="false" @close="handleDesignerClose" fullscreen>
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Edit /> </el-icon>
          <span> 表单设计 </span>
        </div>
      </template>

      <div class="form-designer-wrapper">
        <v-form-designer
          v-if="designerDialog.visible"
          class="form-designer"
          ref="vFormDesignRef"
          :form-json="designerDialog.formJson"
          :key="`designer-${designerDialog.currentForm?.id}-${designerDialog.designerKey}`"
        />
      </div>
      <template #footer>
        <el-button icon="ele-CircleCloseFilled" @click="designerDialog.visible = false">取消</el-button>
        <el-button type="primary" icon="ele-CircleCheckFilled" @click="handleSaveDesign" :loading="designerDialog.loading">保存设计</el-button>
      </template>
    </el-dialog>

    <!-- 发布对话框 -->
    <el-dialog v-model="publishDialog.visible" title="发布表单" width="500px" draggable :close-on-click-modal="false" @close="resetPublishDialog">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Promotion /> </el-icon>
          <span> 发布表单 </span>
        </div>
      </template>

      <el-form :model="publishDialog.form" ref="publishFormRef" label-width="auto">
        <el-form-item label="表单名称">
          <el-input v-model="publishDialog.form.name" disabled />
        </el-form-item>
        <el-form-item label="当前版本">
          <el-input v-model="publishDialog.form.version" disabled />
        </el-form-item>
        <el-form-item label="发布后版本">
          <el-input :value="publishDialog.form.publishedTime ? publishDialog.form.version + 1 : publishDialog.form.version" disabled />
        </el-form-item>
        <el-form-item label="发布备注">
          <el-input v-model="publishDialog.form.remark" type="textarea" :rows="3" placeholder="请输入发布备注（可选）" maxlength="512" show-word-limit />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button icon="ele-CircleCloseFilled" @click="publishDialog.visible = false">取消</el-button>
        <el-button type="primary" icon="ele-CircleCheckFilled" @click="handlePublish" :loading="publishDialog.loading">发布</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script lang="ts" setup name="workFlowFormDesign">
  import { ref, reactive, onMounted, nextTick, computed } from 'vue'
  import { ElMessage, ElMessageBox } from 'element-plus'
  import { formatDate } from '@/utils/formatTime'
  import IconSelector from '@/components/iconSelector/index.vue'
  import SvgIcon from '@/components/svgIcon/index.vue'
  import other from '@/utils/other'

  import {
    getWorkflowForms,
    getWorkflowFormDetail,
    createWorkflowForm,
    updateWorkflowForm,
    deleteWorkflowForm,
    saveWorkflowFormDesign,
    publishWorkflowForm,
    unpublishWorkflowForm,
    setWorkflowFormStatus
  } from '@/api/workflow/index'

  interface WorkflowFormItem {
    id: number
    code: string
    name: string
    category?: string
    description?: string
    icon?: string
    version: number
    isPublished: boolean
    publishedTime?: string
    status: number
    remark?: string
    schemaJson?: string
    uiSchemaJson?: string
    ruleJson?: string
    createTime?: string
    updateTime?: string
  }

  const showAdvanceQueryUI = ref(false)
  const changeAdvanceQueryUI = () => {
    showAdvanceQueryUI.value = !showAdvanceQueryUI.value
  }
  const getGlobalComponentSize = computed(() => {
    return other.globalComponentSize()
  })

  const state = reactive({
    loading: false,
    queryParams: {
      keyword: '',
      category: '',
      isPublished: undefined as boolean | undefined,
      status: undefined as number | undefined
    },
    tableData: [] as WorkflowFormItem[],
    tableParams: {
      page: 1,
      pageSize: 20,
      total: 0
    }
  })

  const formDialog = reactive({
    visible: false,
    title: '新建表单',
    loading: false,
    form: {
      id: 0,
      name: '',
      code: '',
      category: '',
      description: '',
      icon: 'ele-Menu',
      status: 1,
      remark: ''
    },
    rules: {
      name: [{ required: true, message: '请输入表单名称', trigger: 'blur' }]
    }
  })

  const formDialogRef = ref()
  const resetFormDialog = () => {
    formDialog.form = {
      id: 0,
      name: '',
      code: '',
      category: '',
      description: '',
      icon: 'ele-Menu',
      status: 1,
      remark: ''
    }
    formDialogRef.value?.resetFields()
  }

  const designerDialog = reactive({
    visible: false,
    loading: false,
    currentForm: null as WorkflowFormItem | null,
    formJson: null as any,
    designerKey: 0 // 用于强制重新渲染设计器
  })

  const vFormDesignRef = ref()
  const handleDesignerClose = () => {
    designerDialog.currentForm = null
    designerDialog.formJson = null
    designerDialog.designerKey = 0
  }

  const publishDialog = reactive({
    visible: false,
    loading: false,
    form: {
      id: 0,
      name: '',
      version: 0,
      publishedTime: undefined as string | undefined,
      remark: ''
    }
  })

  const publishFormRef = ref()
  const resetPublishDialog = () => {
    publishDialog.form = {
      id: 0,
      name: '',
      version: 0,
      publishedTime: undefined,
      remark: ''
    }
    publishFormRef.value?.resetFields()
  }

  const handleQuery = async () => {
    state.loading = true
    try {
      const params = {
        ...state.queryParams,
        page: state.tableParams.page,
        pageSize: state.tableParams.pageSize
      }
      const res = await getWorkflowForms(params)
      state.tableData = res.data.result?.items ?? []
      state.tableParams.total = res.data.result?.total ?? 0
    } catch (error: any) {
      ElMessage.error(error?.response?.data?.errors || error.message || '查询失败')
    } finally {
      state.loading = false
    }
  }

  const resetQuery = () => {
    state.queryParams = {
      keyword: '',
      category: '',
      isPublished: undefined,
      status: undefined
    }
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

  const openCreate = () => {
    formDialog.title = '新建表单'
    formDialog.visible = true
  }

  const openEdit = async (row: WorkflowFormItem) => {
    try {
      const res = await getWorkflowFormDetail({ id: row.id })
      const detail = res.data.result
      formDialog.form = {
        id: detail.id,
        name: detail.name,
        code: detail.code,
        category: detail.category || '',
        description: detail.description || '',
        icon: detail.icon || '',
        status: detail.status,
        remark: detail.remark || ''
      }
      formDialog.title = '编辑表单'
      formDialog.visible = true
    } catch (error: any) {
      ElMessage.error(error?.response?.data?.errors || error.message || '获取详情失败')
    }
  }

  const handleFormSubmit = async () => {
    if (!formDialogRef.value) return
    await formDialogRef.value.validate(async (valid: boolean) => {
      if (!valid) return
      formDialog.loading = true
      try {
        if (formDialog.form.id > 0) {
          await updateWorkflowForm(formDialog.form)
          ElMessage.success('更新成功')
        } else {
          await createWorkflowForm(formDialog.form)
          ElMessage.success('创建成功')
        }
        formDialog.visible = false
        handleQuery()
      } catch (error: any) {
        ElMessage.error(error?.response?.data?.errors || error.message || '操作失败')
      } finally {
        formDialog.loading = false
      }
    })
  }

  const openDesign = async (row: WorkflowFormItem) => {
    try {
      // 先关闭对话框（如果已打开），清空之前的数据
      if (designerDialog.visible) {
        designerDialog.visible = false
        await nextTick()
      }

      // 重置设计器状态
      designerDialog.currentForm = null
      designerDialog.formJson = null
      designerDialog.designerKey = Date.now() // 使用时间戳确保每次都是新的 key

      // 获取表单详情
      const res = await getWorkflowFormDetail({ id: row.id })
      const detail = res.data.result

      // 设置当前表单
      designerDialog.currentForm = row

      // 解析并设置表单 JSON
      // 保存时使用的是 fullFormJson，格式可能是 { schema: {...}, widgetList: [...] } 或直接是包含 widgetList 的对象
      if (detail.schemaJson && detail.schemaJson.trim() !== '') {
        try {
          const parsedJson = JSON.parse(detail.schemaJson)
          // 直接使用解析后的 JSON，因为保存时就是保存的 getFormJson() 返回的格式或 fullFormJson
          // v-form-designer 应该能识别这种格式
          if (parsedJson && typeof parsedJson === 'object') {
            designerDialog.formJson = parsedJson
          } else {
            designerDialog.formJson = { widgetList: [] }
          }
        } catch (e) {
          console.error('解析表单 JSON 失败:', e, detail.schemaJson)
          // 解析失败时，设置为空对象
          designerDialog.formJson = { widgetList: [] }
        }
      } else {
        // 如果没有设计稿，设置为空对象，确保设计器重置
        designerDialog.formJson = { widgetList: [] }
      }

      // 打开对话框
      designerDialog.visible = true

      // 使用 nextTick 确保对话框和组件已完全渲染
      await nextTick()
      await nextTick() // 双重 nextTick 确保组件完全初始化

      // 尝试调用组件的方法来加载表单数据（如果组件支持）
      if (vFormDesignRef.value && designerDialog.formJson) {
        // 尝试多种可能的加载方法
        if (typeof vFormDesignRef.value.loadFormJson === 'function') {
          vFormDesignRef.value.loadFormJson(designerDialog.formJson)
        } else if (typeof vFormDesignRef.value.setFormJson === 'function') {
          vFormDesignRef.value.setFormJson(designerDialog.formJson)
        } else if (typeof vFormDesignRef.value.loadForm === 'function') {
          vFormDesignRef.value.loadForm(designerDialog.formJson)
        }
      }
    } catch (error: any) {
      ElMessage.error(error?.response?.data?.errors || error.message || '获取详情失败')
    }
  }

  const handleSaveDesign = async () => {
    if (!vFormDesignRef.value || !designerDialog.currentForm) return
    try {
      // 获取设计器的表单 JSON
      // VForm3 设计器可能使用不同的方法名，尝试多种方式
      let formJson: any = null
      if (typeof vFormDesignRef.value.getFormJson === 'function') {
        formJson = vFormDesignRef.value.getFormJson()
      } else if (typeof vFormDesignRef.value.getFormData === 'function') {
        formJson = vFormDesignRef.value.getFormData()
      } else if (vFormDesignRef.value.formJson) {
        formJson = vFormDesignRef.value.formJson
      }

      if (!formJson) {
        ElMessage.warning('表单设计稿为空，请先设计表单')
        return
      }

      designerDialog.loading = true
      // VForm3 设计器返回的格式应该是 { schema, widgetList, ... } 或直接是包含 widgetList 的对象
      // 保存完整的表单 JSON 到 schemaJson，这样渲染器可以直接使用
      const fullFormJson = formJson.schema ? formJson : { schema: formJson, widgetList: formJson.widgetList || [] }
      const uiSchema = formJson.uiSchema || formJson.widgetList
      const ruleJson = formJson.options?.ruleJson || formJson.options

      const designData = {
        id: designerDialog.currentForm.id,
        // 保存完整的表单 JSON（包含 widgetList），这样渲染器可以直接使用
        schemaJson: JSON.stringify(fullFormJson),
        uiSchemaJson: uiSchema ? JSON.stringify(uiSchema) : null,
        ruleJson: ruleJson ? JSON.stringify(ruleJson) : null
      }
      await saveWorkflowFormDesign(designData)
      ElMessage.success('保存成功')
      designerDialog.visible = false
      handleQuery()
    } catch (error: any) {
      ElMessage.error(error?.response?.data?.errors || error.message || '保存失败')
    } finally {
      designerDialog.loading = false
    }
  }

  const openPublish = async (row: WorkflowFormItem) => {
    publishDialog.form = {
      id: row.id,
      name: row.name,
      version: row.version,
      publishedTime: row.publishedTime,
      remark: ''
    }
    publishDialog.visible = true
  }

  const handlePublish = async () => {
    if (!publishFormRef.value) return
    publishDialog.loading = true
    try {
      await publishWorkflowForm({
        id: publishDialog.form.id,
        remark: publishDialog.form.remark
      })
      ElMessage.success('发布成功')
      publishDialog.visible = false
      handleQuery()
    } catch (error: any) {
      ElMessage.error(error?.response?.data?.errors || error.message || '发布失败')
    } finally {
      publishDialog.loading = false
    }
  }

  const handleUnpublish = async (row: WorkflowFormItem) => {
    try {
      await ElMessageBox.confirm(`确认取消发布表单「${row.name}」吗？`, '取消发布确认', {
        type: 'warning'
      })
      await unpublishWorkflowForm({ id: row.id })
      ElMessage.success('取消发布成功')
      handleQuery()
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error(error?.response?.data?.errors || error.message || '取消发布失败')
      }
    }
  }

  const handleDelete = async (row: WorkflowFormItem) => {
    try {
      await ElMessageBox.confirm(`确认删除表单「${row.name}」吗？`, '删除确认', {
        type: 'warning'
      })
      await deleteWorkflowForm({ id: row.id })
      ElMessage.success('删除成功')
      handleQuery()
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error(error?.response?.data?.errors || error.message || '删除失败')
      }
    }
  }

  const handleStatusChange = async (row: WorkflowFormItem, value: number) => {
    try {
      await setWorkflowFormStatus({ id: row.id, status: value })
      ElMessage.success('状态更新成功')
    } catch (error: any) {
      row.status = value === 1 ? 0 : 1
      ElMessage.error(error?.response?.data?.errors || error.message || '状态更新失败')
    }
  }

  const formatDateTime = (value: string | Date) => {
    if (!value) return '-'
    return formatDate(new Date(value), 'YYYY-mm-dd HH:MM:SS')
  }

  onMounted(() => {
    handleQuery()
  })
</script>

<style lang="scss" scoped>
  .workFlow-formDesign-container {
    // display: flex;
    // flex-direction: column;
    // gap: 10px;
    // height: 100%;
  }

  :deep(.el-input),
  :deep(.el-select) {
    width: 100%;
  }

  .full-table {
    flex: 1;
  }

  .mb10 {
    margin-bottom: 10px;
  }

  .form-designer-wrapper {
    height: 100vh;
    overflow: auto;
  }

  .form-designer {
    overflow: unset !important;
    background-color: var(--el-color-white) !important;
  }

  .icon-cell {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 6px;
    white-space: nowrap;
  }
</style>
