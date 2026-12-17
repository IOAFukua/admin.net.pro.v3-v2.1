<template>
  <div class="workFlow-ccTasks-container">
    <el-card shadow="hover" :body-style="{ paddingBottom: '0' }">
      <el-form :model="state.queryParams" ref="queryForm">
        <el-row :gutter="10">
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="关键字">
              <el-input v-model="state.queryParams.keyword" placeholder="标题 / 流程名称 / 实例编码" clearable />
            </el-form-item>
          </el-col>

          <el-col :xs="24" :sm="24" :md="24" :lg="12" class="mb10">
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

    <el-card class="full-table" shadow="hover" style="margin-top: 5px">
      <el-table :data="state.tableData" v-loading="state.loading" border row-key="id">
        <el-table-column type="index" label="序号" width="60" align="center" />
        <el-table-column prop="title" label="标题" min-width="150" show-overflow-tooltip />
        <el-table-column prop="flowName" label="流程名称" min-width="150" show-overflow-tooltip />
        <el-table-column prop="flowCategory" label="流程分类" show-overflow-tooltip />
        <!-- <el-table-column prop="businessType" label="业务类型" show-overflow-tooltip>
					<template #default="{ row }">
						{{ row.businessType || '-' }}
					</template>
				</el-table-column> -->
        <el-table-column prop="stepName" label="抄送节点" show-overflow-tooltip />
        <el-table-column label="审批模式" width="110" align="center">
          <template #default="{ row }">
            <span v-if="isSpecialNode(row.nodeType)">-</span>
            <span v-else-if="row.approvalMode === 'single'">单人</span>
            <span v-else-if="row.approvalMode === 'or'">或签</span>
            <span v-else-if="row.approvalMode === 'and'">会签</span>
            <span v-else-if="row.approvalMode === 'sequence'">依次</span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column prop="starterName" label="发起人" show-overflow-tooltip />
        <el-table-column prop="starterDeptName" label="发起部门" show-overflow-tooltip />
        <el-table-column prop="priority" label="优先级" width="100" align="center">
          <template #header>
            <span class="priority-header">
              <span>优先级</span>
              <el-tooltip content="优先级定义：普通审批和抄送默认中；驳回重办、驳回到发起人等需要立即处理的任务为高；低为预留值，当前系统不会自动生成；转办继承原任务优先级。" placement="top">
                <el-icon class="priority-help-icon"><ele-InfoFilled /></el-icon>
              </el-tooltip>
            </span>
          </template>
          <template #default="{ row }">
            <el-tag v-if="row.priority === 1" type="danger">高</el-tag>
            <el-tag v-else-if="row.priority === 2" type="warning">中</el-tag>
            <el-tag v-else-if="row.priority === 3" type="info">低</el-tag>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column prop="instanceStartTime" label="发起时间" width="180" show-overflow-tooltip />
        <el-table-column prop="createTime" label="抄送时间" width="180" show-overflow-tooltip>
          <template #default="{ row }">
            <span v-if="row.createTime">{{ formatDateTime(row.createTime) }}</span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column label="操作" fixed="right" width="120" align="center">
          <template #default="{ row }">
            <el-button text type="info" icon="ele-InfoFilled" @click="viewDetail(row)">详情</el-button>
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

    <!-- 详情对话框：仅查看，不可操作 -->
    <el-dialog v-model="detailDialog.visible" width="1000px" draggable :close-on-click-modal="false" v-if="detailDialog.data">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-InfoFilled /> </el-icon>
          <span> 抄送详情 </span>
        </div>
      </template>
      <el-tabs v-model="detailDialog.activeTab" @tab-click="handleTabClick">
        <el-tab-pane label="基本信息" name="info">
          <el-descriptions :column="2" border>
            <el-descriptions-item label="标题">{{ detailDialog.data.title }}</el-descriptions-item>
            <el-descriptions-item label="流程名称">{{ detailDialog.data.flowName }}</el-descriptions-item>
            <el-descriptions-item label="抄送节点">{{ detailDialog.data.stepName }}</el-descriptions-item>
            <el-descriptions-item label="发起人">{{ detailDialog.data.starterName }}</el-descriptions-item>

            <el-descriptions-item label="抄送时间">
              <span v-if="detailDialog.data.createTime">{{ formatDateTime(detailDialog.data.createTime) }}</span>
              <span v-else>-</span>
            </el-descriptions-item>
          </el-descriptions>

          <!-- 业务模块详情 -->
          <BusinessModuleDetail :business-module="detailDialog.businessModule" :business-id="detailDialog.businessId" />

          <el-divider border-style="dashed">表单信息</el-divider>
          <FormRender
            :schema-json="detailDialog.formRecord?.schemaJson"
            :form-data="detailDialog.formRecord?.formData"
            :form-version="detailDialog.formRecord?.formVersion"
            :submit-time="detailDialog.formRecord?.submitTime"
            :disabled="true"
            :show-meta="true"
            :loading="detailDialog.loading"
          />
        </el-tab-pane>
        <el-tab-pane label="全部节点" name="allNodes">
          <el-skeleton :loading="detailDialog.loadingAllNodes" animated>
            <template #default>
              <div v-if="detailDialog.allNodesData">
                <el-alert title="节点说明" type="info" :closable="false" style="margin-bottom: 15px">
                  <template #default>
                    <div>此页面展示流程设计中的所有节点，包括未执行的节点。</div>
                    <div style="margin-top: 5px">
                      <el-tag type="success" style="margin-right: 5px">已完成</el-tag>
                      <el-tag type="warning" style="margin-right: 5px">执行中</el-tag>
                      <el-tag type="info" style="margin-right: 5px">待执行</el-tag>
                      <el-tag type="danger">已拒绝</el-tag>
                    </div>
                  </template>
                </el-alert>
                <el-table :data="detailDialog.allNodesData.allNodes" style="width: 100%" border>
                  <el-table-column prop="nodeId" label="节点ID" width="200" show-overflow-tooltip />
                  <el-table-column prop="nodeType" label="节点类型" width="110" />
                  <el-table-column prop="nodeText" label="节点名称" min-width="150" show-overflow-tooltip />
                  <el-table-column label="执行状态" width="100" align="center">
                    <template #default="{ row }">
                      <template v-if="getNodeExecutionStatus(row.nodeId)">
                        <el-tag v-if="getNodeExecutionStatus(row.nodeId).status === 2" type="success">已完成</el-tag>
                        <el-tag v-else-if="getNodeExecutionStatus(row.nodeId).status === 1" type="warning">执行中</el-tag>
                        <el-tag v-else-if="getNodeExecutionStatus(row.nodeId).status === 3" type="danger">已拒绝</el-tag>
                        <el-tag v-else-if="getNodeExecutionStatus(row.nodeId).status === 4" type="info">已跳过</el-tag>
                        <el-tag v-else type="info">待执行</el-tag>
                      </template>
                      <el-tag v-else-if="row.nodeType === 'start' || row.nodeType === 'circle'" type="success">已完成</el-tag>
                      <el-tag v-else type="info">未执行</el-tag>
                    </template>
                  </el-table-column>
                  <el-table-column label="审批模式" width="110" align="center">
                    <template #default="{ row }">
                      <span v-if="isSpecialNode(row.nodeType)">-</span>
                      <span v-else-if="row.approvalMode === 'single'">单人</span>
                      <span v-else-if="row.approvalMode === 'or'">或签</span>
                      <span v-else-if="row.approvalMode === 'and'">会签</span>
                      <span v-else-if="row.approvalMode === 'sequence'">依次</span>
                      <span v-else>-</span>
                    </template>
                  </el-table-column>
                  <el-table-column label="审批人类型" width="110" align="center">
                    <template #default="{ row }">
                      <span v-if="isSpecialNode(row.nodeType)">-</span>
                      <span v-else-if="row.approverType === 'user'">指定用户</span>
                      <span v-else-if="row.approverType === 'dept'">部门</span>
                      <span v-else-if="row.approverType === 'role'">角色</span>
                      <span v-else-if="row.approverType === 'starter'">发起人</span>
                      <span v-else>-</span>
                    </template>
                  </el-table-column>
                  <el-table-column label="审批人范围" min-width="150">
                    <template #default="{ row }">
                      <span v-if="isSpecialNode(row.nodeType)">-</span>
                      <el-popover v-else-if="row.approverNames" placement="top" :width="300" trigger="hover">
                        <template #reference>
                          <span class="approver-names-text">{{ row.approverNames }}</span>
                        </template>
                        <div style="max-height: 300px; overflow-y: auto">
                          <el-tag v-for="(name, index) in row.approverNames.split('、')" :key="index" type="success" style="margin: 2px">
                            {{ name }}
                          </el-tag>
                        </div>
                      </el-popover>
                      <span v-else>-</span>
                    </template>
                  </el-table-column>
                  <el-table-column label="开始时间" width="160">
                    <template #default="{ row }">
                      <span v-if="getNodeExecutionStatus(row.nodeId)?.startTime">
                        {{ formatDateTime(getNodeExecutionStatus(row.nodeId).startTime) }}
                      </span>
                      <span v-else>-</span>
                    </template>
                  </el-table-column>
                  <el-table-column label="完成时间" width="160">
                    <template #default="{ row }">
                      <span v-if="getNodeExecutionStatus(row.nodeId)?.completeTime">
                        {{ formatDateTime(getNodeExecutionStatus(row.nodeId).completeTime) }}
                      </span>
                      <span v-else>-</span>
                    </template>
                  </el-table-column>
                </el-table>
              </div>
              <el-empty v-else description="暂无节点数据" />
            </template>
          </el-skeleton>
        </el-tab-pane>
      </el-tabs>
    </el-dialog>
  </div>
</template>

<script setup lang="ts" name="WorkFlowCcTasks">
  import { reactive, onMounted } from 'vue'
  import { ElMessage } from 'element-plus'
  import { formatDate } from '@/utils/formatTime'
  import 'vform3-builds/dist/render.style.css'

  import FormRender from '../components/FormRender.vue'
  import BusinessModuleDetail from '../components/BusinessModuleDetail.vue'
  import { getTodos, getWorkflowInstance, getAllFlowNodes } from '@/api/workflow'

  interface CcTodo {
    id: number
    title: string
    flowName: string
    stepName?: string
    starterName: string
    priority?: number
    status: number
    createTime?: string
    instanceCode: string
    stepCode: string
    todoType?: string
  }

  const state = reactive({
    loading: false,
    tableData: [] as CcTodo[],
    queryParams: {
      keyword: '',
      priority: undefined as number | undefined
    },
    tableParams: {
      page: 1,
      pageSize: 20,
      total: 0
    }
  })

  const detailDialog = reactive({
    visible: false,
    loading: false,
    data: null as CcTodo | null,
    formRecord: null as any,
    activeTab: 'info',
    loadingAllNodes: false,
    allNodesData: null as any,
    businessModule: undefined as string | undefined,
    businessId: undefined as string | number | undefined
  })

  onMounted(() => {
    handleQuery()
  })

  const formatDateTime = (value: string) => formatDate(new Date(value), 'YYYY-mm-dd HH:MM:SS')

  const resetQuery = () => {
    state.queryParams.keyword = ''
    state.queryParams.priority = undefined
    state.tableParams.page = 1
    handleQuery()
  }

  const handleQuery = async () => {
    state.loading = true
    try {
      const params: any = {
        ...state.queryParams,
        page: state.tableParams.page,
        pageSize: state.tableParams.pageSize,
        // 只查询抄送类型
        todoType: 'cc'
      }

      const res = await getTodos(params)
      const result = res.data?.result ?? res.data
      if (result?.items) {
        state.tableData = result.items
        state.tableParams.total = result.total || 0
      } else if (result?.list) {
        state.tableData = result.list
        state.tableParams.total = result.total || 0
      } else {
        state.tableData = []
        state.tableParams.total = 0
      }
    } catch (error: any) {
      ElMessage.error(error.message || '查询失败')
    } finally {
      state.loading = false
    }
  }

  const handleCurrentChange = (page: number) => {
    state.tableParams.page = page
    handleQuery()
  }

  const handleSizeChange = (size: number) => {
    state.tableParams.pageSize = size
    state.tableParams.page = 1
    handleQuery()
  }

  const fetchInstanceFormRecord = async (instanceCode: string) => {
    try {
      const res = await getWorkflowInstance(instanceCode)
      const instance = res.data?.result ?? res.data?.data ?? res.data
      const businessModule = instance?.businessModule || instance?.BusinessModule
      const businessId = instance?.businessId ?? instance?.BusinessId
      return {
        formRecord: instance?.formRecord ?? null,
        businessModule,
        businessId
      }
    } catch (error: any) {
      ElMessage.error(error?.message || '获取表单信息失败')
      return {
        formRecord: null,
        businessModule: undefined,
        businessId: undefined
      }
    }
  }

  const viewDetail = async (row: CcTodo) => {
    detailDialog.visible = true
    detailDialog.loading = true
    detailDialog.data = row
    detailDialog.formRecord = null
    detailDialog.activeTab = 'info'
    detailDialog.allNodesData = null
    detailDialog.businessModule = undefined
    detailDialog.businessId = undefined
    try {
      const result = await fetchInstanceFormRecord(row.instanceCode)
      detailDialog.formRecord = result.formRecord
      detailDialog.businessModule = result.businessModule
      detailDialog.businessId = result.businessId
    } catch (error: any) {
      ElMessage.error(error.message || '获取详情失败')
    } finally {
      detailDialog.loading = false
    }
  }

  const handleTabClick = async (tab: any) => {
    if (tab.paneName === 'allNodes' && !detailDialog.allNodesData && detailDialog.data) {
      await loadAllFlowNodes(detailDialog.data.instanceCode)
    }
  }

  const loadAllFlowNodes = async (instanceCode: string) => {
    detailDialog.loadingAllNodes = true
    try {
      const res = await getAllFlowNodes(instanceCode)
      const result = res.data?.result ?? res.data?.data ?? res.data
      detailDialog.allNodesData = result
    } catch (error: any) {
      ElMessage.error(error.message || '获取全部节点信息失败')
    } finally {
      detailDialog.loadingAllNodes = false
    }
  }

  const getNodeExecutionStatus = (nodeId: string) => {
    if (!detailDialog.allNodesData?.executedSteps) return null
    return detailDialog.allNodesData.executedSteps.find((step: any) => step.stepCode === nodeId || step.stepId === nodeId)
  }

  const isSpecialNode = (nodeType: string) => {
    const specialTypes = ['start', 'circle', 'end', 'rect', 'condition', 'gateway', 'parallel', 'exclusive']
    return specialTypes.includes(nodeType?.toLowerCase())
  }
</script>

<style scoped>
  .workFlow-ccTasks-container {
    /* width: 100%;
	height: 100%; */
  }

  .full-table {
    margin-top: 10px;
  }

  .mb10 {
    margin-bottom: 10px;
  }

  .approver-names-text {
    cursor: pointer;
    color: #409eff;
    text-decoration: underline dotted;
    display: inline-block;
    max-width: 100%;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .approver-names-text:hover {
    color: #66b1ff;
  }

  .priority-header {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 4px;
  }

  .priority-help-icon {
    cursor: help;
    color: #909399;
    font-size: 15px;
    vertical-align: middle;
  }

  .priority-help-icon:hover {
    color: #409eff;
  }

  ::deep(.el-input),
  ::deep(.el-select) {
    width: 100%;
  }
</style>
