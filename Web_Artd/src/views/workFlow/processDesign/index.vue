<template>
  <div class="workFlow-processDesign-container">
    <el-card shadow="hover" :body-style="{ paddingBottom: '0' }">
      <el-form :model="state.queryParams" ref="queryForm">
        <el-row :gutter="10">
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="关键字">
              <el-input v-model="state.queryParams.keyword" placeholder="流程名称 / 编码" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10" v-if="showAdvanceQueryUI">
            <el-form-item label="分类">
              <el-input v-model="state.queryParams.category" placeholder="请输入分类" clearable />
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
              <el-button type="primary" icon="ele-Plus" style="margin-left: 20px" @click="openCreate">新建流程</el-button>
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
        <el-table-column prop="name" label="流程名称" min-width="120" show-overflow-tooltip />
        <el-table-column prop="code" label="流程编码" min-width="120" show-overflow-tooltip />
        <el-table-column prop="category" label="分类" align="center">
          <template #default="{ row }">
            {{ row.category || '-' }}
          </template>
        </el-table-column>
        <el-table-column prop="icon" label="图标" align="center">
          <template #default="{ row }">
            <span v-if="row.icon" class="icon-cell">
              <SvgIcon :name="row.icon" :size="18" />
            </span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column prop="formType" label="流程类型" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.formType === 1" type="primary">业务模块表单</el-tag>
            <el-tag v-else type="info">自定义表单</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="formName" label="绑定表单" align="center" show-overflow-tooltip>
          <template #default="{ row }">
            <template v-if="row.formType === 1">
              <!-- 业务模块表单：显示业务模块名称 -->
              <span>{{ getBusinessModuleLabel(row.businessModule) || row.businessModule || '-' }}</span>
            </template>
            <template v-else>
              <!-- 自定义表单：显示表单名称 -->
              <span>{{ row.formName || row.formCode || '-' }}</span>
              <el-tag v-if="row.formVersion" type="info" style="margin-left: 6px">v{{ row.formVersion }}</el-tag>
            </template>
          </template>
        </el-table-column>
        <el-table-column prop="latestVersion" label="版本号" width="100" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.latestDefinitionId" type="success">v{{ row.latestVersion }}</el-tag>
            <span v-else>v{{ row.latestVersion }}</span>
          </template>
        </el-table-column>
        <el-table-column prop="latestDefinitionId" label="发布状态" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.latestDefinitionId" type="success">已发布</el-tag>
            <el-tag v-else type="info">未发布</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="status" label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-switch v-model="row.status" :active-value="1" :inactive-value="0" @change="(val: number) => handleStatusChange(row, val)" />
          </template>
        </el-table-column>
        <el-table-column prop="remark" label="备注" show-overflow-tooltip />
        <el-table-column prop="createTime" label="创建时间" align="center" width="180" show-overflow-tooltip />
        <el-table-column prop="latestPublishedTime" label="发布时间" align="center" width="180" show-overflow-tooltip />
        <el-table-column label="操作" fixed="right" width="400" align="center">
          <template #default="{ row }">
            <el-button text type="primary" icon="ele-Edit" @click="openEdit(row)">编辑</el-button>
            <el-button text type="danger" icon="ele-Delete" @click="handleDelete(row)">删除</el-button>
            <el-button text type="primary" icon="ele-EditPen" @click="openDesign(row)">设计</el-button>
            <el-button text type="success" icon="ele-Position" @click="openPublish(row)" :disabled="!row.flowJson || row.flowJson.trim() === ''">发布</el-button>
            <el-button text type="info" icon="ele-Document" @click="viewDefinitions(row)">发布记录</el-button>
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

    <flow-drawer ref="flowDrawerRef" @success="handleQuery" />
    <flow-designer ref="flowDesignerRef" @saved="handleQuery" />
    <publish-dialog ref="publishDialogRef" @success="handleQuery" />

    <el-dialog v-model="definitionDialog.visible" width="900px" draggable :close-on-click-modal="false">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Document /> </el-icon>
          <span> 发布记录 </span>
        </div>
      </template>

      <el-table :data="definitionDialog.list" border v-loading="definitionDialog.loading">
        <el-table-column type="index" label="序号" width="60" align="center" />
        <el-table-column prop="version" label="版本号" width="60" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.isLatest" type="success">v{{ row.version }}</el-tag>
            <span v-else>v{{ row.version }}</span>
          </template>
        </el-table-column>
        <el-table-column prop="workflowCode" label="工作流编码" min-width="220" show-overflow-tooltip />
        <el-table-column prop="isActive" label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag :type="row.isActive ? 'success' : 'info'">{{ row.isActive ? '启用' : '停用' }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="publishedTime" label="发布时间" min-width="140" show-overflow-tooltip />
        <el-table-column label="操作" width="auto" align="center" fixed="right">
          <template #default="{ row }">
            <el-button text type="primary" icon="ele-Switch" @click="toggleDefinitionStatus(row)">
              {{ row.isActive ? '停用' : '启用' }}
            </el-button>
            <el-button text type="danger" icon="ele-Delete" :disabled="row.isActive" @click="deleteDefinition(row)"> 删除 </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-dialog>
  </div>
</template>

<script setup lang="ts" name="WorkFlowProcessDesign">
  import { reactive, ref, onMounted } from 'vue'
  import { ElMessage, ElMessageBox } from 'element-plus'

  import { getBusinessModuleConfig } from '../utils/businessModuleConfig'
  import FlowDrawer from './components/FlowDrawer.vue'
  import FlowDesigner from './components/FlowDesigner.vue'
  import PublishDialog from './components/PublishDialog.vue'
  import SvgIcon from '@/components/svgIcon/index.vue'
  import { getFlowPage, deleteFlow, setFlowStatus, getDefinitions, setDefinitionStatusV2, deleteDefinition as deleteDefinitionApi } from '@/api/workflow'

  interface WorkflowFlowItem {
    id: number
    name: string
    code?: string
    category?: string
    icon?: string
    status: number
    latestDefinitionId?: number
    latestVersion?: number
    flowJson?: string
    formId?: number
    formCode?: string
    formName?: string
    formVersion?: number
    isFormPublished?: boolean
    formJson?: string
    formType?: number
    businessModule?: string
    createTime: string
    remark?: string
  }

  const showAdvanceQueryUI = ref(false)
  const queryForm = ref()
  const flowDrawerRef = ref<InstanceType<typeof FlowDrawer>>()
  const flowDesignerRef = ref<InstanceType<typeof FlowDesigner>>()
  const publishDialogRef = ref<InstanceType<typeof PublishDialog>>()

  const state = reactive({
    loading: false,
    tableData: [] as WorkflowFlowItem[],
    queryParams: {
      keyword: '',
      category: '',
      status: undefined as number | undefined
    },
    tableParams: {
      page: 1,
      pageSize: 20,
      total: 0
    }
  })

  const definitionDialog = reactive({
    visible: false,
    loading: false,
    list: [] as Array<any>,
    currentFlow: null as WorkflowFlowItem | null
  })

  onMounted(() => {
    handleQuery()
  })

  const changeAdvanceQueryUI = () => {
    showAdvanceQueryUI.value = !showAdvanceQueryUI.value
  }

  const resetQuery = () => {
    state.queryParams.keyword = ''
    state.queryParams.category = ''
    state.queryParams.status = undefined
    state.tableParams.page = 1
    handleQuery()
  }

  const handleQuery = async () => {
    state.loading = true
    try {
      const params = {
        ...state.queryParams,
        page: state.tableParams.page,
        pageSize: state.tableParams.pageSize
      }
      const res = await getFlowPage(params)
      state.tableData = res.data.result?.items ?? []
      state.tableParams.total = res.data.result?.total ?? 0
    } finally {
      state.loading = false
    }
  }

  const handleSizeChange = (val: number) => {
    state.tableParams.pageSize = val
    handleQuery()
  }

  const handleCurrentChange = (val: number) => {
    state.tableParams.page = val
    handleQuery()
  }

  const openCreate = () => flowDrawerRef.value?.openDrawer()
  const openEdit = (row: WorkflowFlowItem) => flowDrawerRef.value?.openDrawer(row)

  const openDesign = (row: WorkflowFlowItem) => flowDesignerRef.value?.openDialog(row)

  const openPublish = (row: WorkflowFlowItem) => publishDialogRef.value?.openDialog(row)

  const handleDelete = async (row: WorkflowFlowItem) => {
    // 先检查是否有发布记录
    try {
      const res = await getDefinitions({ flowId: row.id, page: 1, pageSize: 1 })
      const definitions = res.data.result?.items ?? []

      if (definitions.length > 0) {
        // 有发布记录，提供两种选择
        ElMessageBox.confirm(
          `该流程「${row.name}」有 ${definitions.length} 个发布版本，无法直接删除。\n\n` +
            `请选择操作方式：\n` +
            `• 点击"查看版本"：前往版本管理，先删除所有版本后再删除流程\n` +
            `• 点击"强制删除"：同时删除流程及其所有版本（不可恢复）`,
          '删除提示',
          {
            type: 'warning',
            confirmButtonText: '强制删除',
            cancelButtonText: '取消',
            distinguishCancelAndClose: true,
            showCancelButton: true,
            showClose: true,
            beforeClose: (action, instance, done) => {
              if (action === 'confirm') {
                // 强制删除
                done()
              } else {
                done()
              }
            }
          }
        )
          .then(async () => {
            // 用户选择强制删除
            try {
              await deleteFlow({ id: row.id, forceDelete: true })
              ElMessage.success('删除成功')
              handleQuery()
            } catch (error: any) {
              ElMessage.error(error?.response?.data?.errors || error.message || '删除失败')
            }
          })
          .catch(() => {
            // 用户取消
          })
      } else {
        // 没有发布记录，可以直接删除
        ElMessageBox.confirm(`确认删除流程「${row.name}」吗？`, '删除确认', {
          type: 'warning'
        })
          .then(async () => {
            try {
              await deleteFlow({ id: row.id })
              ElMessage.success('删除成功')
              handleQuery()
            } catch (error: any) {
              ElMessage.error(error?.response?.data?.errors || error.message || '删除失败')
            }
          })
          .catch(() => {})
      }
    } catch (error: any) {
      // 查询发布记录失败，直接尝试删除
      ElMessageBox.confirm(`确认删除流程「${row.name}」吗？`, '删除确认', {
        type: 'warning'
      })
        .then(async () => {
          try {
            await deleteFlow({ id: row.id })
            ElMessage.success('删除成功')
            handleQuery()
          } catch (error: any) {
            ElMessage.error(error?.response?.data?.errors || error.message || '删除失败')
          }
        })
        .catch(() => {})
    }
  }

  const handleStatusChange = async (row: WorkflowFlowItem, value: number) => {
    try {
      await setFlowStatus({ id: row.id, status: value, remark: row.remark })
      ElMessage.success('状态更新成功')
    } catch (error) {
      row.status = value === 1 ? 0 : 1
    }
  }

  const viewDefinitions = async (row: WorkflowFlowItem) => {
    definitionDialog.visible = true
    definitionDialog.loading = true
    definitionDialog.currentFlow = row
    try {
      const res = await getDefinitions({ flowId: row.id, page: 1, pageSize: 50 })
      definitionDialog.list = res.data.result?.items ?? []
    } finally {
      definitionDialog.loading = false
    }
  }

  const toggleDefinitionStatus = async (row: any) => {
    const action = row.isActive ? '停用' : '启用'
    try {
      await ElMessageBox.confirm(`确认${action}版本 v${row.version} 吗？`, '提示', {
        type: 'warning'
      })
      await setDefinitionStatusV2({
        id: row.id,
        isActive: !row.isActive
      })
      ElMessage.success(`${action}成功`)
      row.isActive = !row.isActive
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error(`${action}失败`)
      }
    }
  }

  const deleteDefinition = async (row: any) => {
    if (row.isActive) {
      ElMessage.warning('请先停用该版本后再删除')
      return
    }
    try {
      await ElMessageBox.confirm(`确认删除版本 v${row.version} 吗？`, '提示', {
        type: 'warning'
      })
      await deleteDefinitionApi({ id: row.id })
      ElMessage.success('删除成功')
      if (definitionDialog.currentFlow) {
        await viewDefinitions(definitionDialog.currentFlow)
      } else {
        definitionDialog.list = definitionDialog.list.filter((item) => item.id !== row.id)
      }
      handleQuery()
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error('删除失败')
      }
    }
  }

  /**
   * 获取业务模块的显示名称
   */
  const getBusinessModuleLabel = (businessModule?: string): string => {
    if (!businessModule) return ''
    const config = getBusinessModuleConfig(businessModule)
    return config?.label || businessModule
  }
</script>

<style scoped>
  .workFlow-processDesign-container {
    /* display: flex;
	flex-direction: column;
	gap: 10px;
	height: 100%; */
  }

  .full-table {
    flex: 1;
  }

  .mb10 {
    margin-bottom: 10px;
  }

  :deep(.el-input),
  :deep(.el-select) {
    width: 100%;
  }

  .icon-cell {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 6px;
    white-space: nowrap;
  }
</style>
