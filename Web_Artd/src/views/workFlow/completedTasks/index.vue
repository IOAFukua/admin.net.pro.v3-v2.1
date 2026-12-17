<template>
  <div class="workFlow-completed-container">
    <el-card shadow="hover" :body-style="{ paddingBottom: '0' }">
      <el-form :model="state.queryParams" ref="queryForm">
        <el-row :gutter="10">
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="关键字">
              <el-input v-model="state.queryParams.keyword" placeholder="标题 / 流程名称 / 实例编码" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="状态">
              <el-select v-model="state.queryParams.status" placeholder="全部状态" clearable>
                <el-option label="已处理" :value="1" />
                <el-option label="已拒绝" :value="2" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10" v-if="showAdvanceQueryUI">
            <el-form-item label="类型">
              <el-select v-model="state.queryParams.todoType" placeholder="全部类型" clearable>
                <el-option label="待办" value="todo" />
                <el-option label="抄送" value="cc" />
                <el-option label="通知" value="notify" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10" v-if="showAdvanceQueryUI">
            <el-form-item label="优先级">
              <el-select v-model="state.queryParams.priority" placeholder="全部优先级" clearable>
                <el-option label="高" :value="1" />
                <el-option label="中" :value="2" />
                <el-option label="低" :value="3" />
              </el-select>
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="24" :md="24" :lg="12" class="mb10">
            <el-form-item>
              <el-button-group>
                <el-button type="primary" icon="ele-Search" @click="handleQuery">查询</el-button>
                <el-button icon="ele-Refresh" @click="resetQuery">重置</el-button>
                <el-button icon="ele-ArrowDown" text style="margin-left: 5px" v-if="!showAdvanceQueryUI" @click="changeAdvanceQueryUI" />
                <el-button icon="ele-ArrowUp" text style="margin-left: 5px" v-else @click="changeAdvanceQueryUI" />
              </el-button-group>
            </el-form-item>
          </el-col>
        </el-row>
      </el-form>
    </el-card>

    <el-card class="full-table" shadow="hover" style="margin-top: 5px">
      <el-table :data="filteredTableData" v-loading="state.loading" border row-key="id">
        <el-table-column type="index" label="序号" width="60" align="center" />
        <el-table-column prop="title" label="标题" min-width="150" show-overflow-tooltip />
        <el-table-column prop="flowName" label="流程名称" min-width="150" show-overflow-tooltip />
        <el-table-column prop="flowCategory" label="流程分类" show-overflow-tooltip />
        <!-- <el-table-column prop="businessType" label="业务类型" show-overflow-tooltip>
					<template #default="{ row }">
						{{ row.businessType || '-' }}
					</template>
				</el-table-column> -->
        <el-table-column prop="stepName" label="处理步骤" show-overflow-tooltip />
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
        <el-table-column prop="status" label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.status === 1" type="success">已处理</el-tag>
            <el-tag v-else-if="row.status === 2" type="danger">已拒绝</el-tag>
            <el-tag v-else type="info">--</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="instanceStartTime" label="发起时间" show-overflow-tooltip />
        <el-table-column prop="handleTime" label="处理时间" width="180" show-overflow-tooltip>
          <template #default="{ row }">
            <span v-if="row.handleTime">{{ formatDateTime(row.handleTime) }}</span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column prop="handleComment" label="处理意见" show-overflow-tooltip />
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

    <el-dialog v-model="detailDialog.visible" title="审批详情" width="1000px" draggable v-if="detailDialog.data">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-InfoFilled /> </el-icon>
          <span> 审批详情 </span>
        </div>
      </template>
      <el-tabs v-model="detailDialog.activeTab" @tab-click="handleTabClick">
        <el-tab-pane label="基本信息" name="info">
          <el-descriptions :column="2" border>
            <el-descriptions-item label="标题">{{ detailDialog.data.title }}</el-descriptions-item>
            <el-descriptions-item label="流程名称">{{ detailDialog.data.flowName }}</el-descriptions-item>
            <el-descriptions-item label="步骤">{{ detailDialog.data.stepName }}</el-descriptions-item>
            <el-descriptions-item label="发起人">{{ detailDialog.data.starterName }}</el-descriptions-item>
            <el-descriptions-item label="办理结果">
              <el-tag v-if="detailDialog.data.status === 1" type="success">已处理</el-tag>
              <el-tag v-else-if="detailDialog.data.status === 2" type="danger">已拒绝</el-tag>
            </el-descriptions-item>
            <el-descriptions-item label="处理时间">
              {{ detailDialog.data.handleTime ? formatDateTime(detailDialog.data.handleTime) : '-' }}
            </el-descriptions-item>
            <el-descriptions-item label="处理意见" :span="2">
              {{ detailDialog.data.handleComment || '--' }}
            </el-descriptions-item>
          </el-descriptions>

          <el-divider border-style="dashed">执行日志</el-divider>
          <el-timeline v-if="detailDialog.logs.length">
            <el-timeline-item v-for="log in detailDialog.logs" :key="log.id" :timestamp="formatDateTime(log.createTime)" :type="log.result === 'success' ? 'success' : 'danger'">
              <div class="timeline-item">
                <div class="timeline-title">{{ log.actionContent || log.actionType }}</div>
                <div class="timeline-operator">
                  操作人：
                  <!-- {{ log.operatorName || '-' }} -->
                  <span v-if="log.operatorName">
                    <el-avatar :src="log.avatar" :size="18" :style="{ backgroundColor: log.sex == 1 ? '#409EFF' : '#F56C6C' }">
                      {{ log.operatorName?.slice(0, 1) ?? log.operatorName?.slice(0, 1) }}
                    </el-avatar>
                    {{ log.operatorName }}
                  </span>
                  <span v-else>{{ '-' }}</span>
                </div>
                <div class="timeline-result">
                  结果：<span :class="log.result === 'success' ? 'text-success' : 'text-danger'">{{ log.result }}</span>
                </div>
                <div v-if="log.errorMessage" class="timeline-error">错误：{{ log.errorMessage }}</div>
              </div>
            </el-timeline-item>
          </el-timeline>
          <div v-else class="empty-log">暂无执行日志</div>

          <el-divider border-style="dashed">表单数据</el-divider>
          <FormRender
            :schema-json="detailDialog.formRecord?.schemaJson"
            :form-data="detailDialog.formRecord?.formData"
            :form-version="detailDialog.formRecord?.formVersion"
            :submit-time="detailDialog.formRecord?.submitTime"
            :disabled="true"
            :show-meta="true"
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
                  <el-table-column label="操作" width="100" align="center" fixed="right">
                    <template #default="{ row }">
                      <el-button text type="primary" @click="viewNodeDetail(row)">详情</el-button>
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

    <!-- 节点详情对话框 -->
    <el-dialog v-model="nodeDetailDialog.visible" title="节点详情" width="700px" draggable>
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-InfoFilled /> </el-icon>
          <span> 节点详情 </span>
        </div>
      </template>
      <el-descriptions :column="2" border v-if="nodeDetailDialog.data">
        <el-descriptions-item label="节点ID">{{ nodeDetailDialog.data.nodeId }}</el-descriptions-item>
        <el-descriptions-item label="节点类型">{{ nodeDetailDialog.data.nodeType }}</el-descriptions-item>
        <el-descriptions-item label="节点名称" :span="2">{{ nodeDetailDialog.data.nodeText }}</el-descriptions-item>
        <el-descriptions-item label="审批模式">
          <span v-if="isSpecialNode(nodeDetailDialog.data.nodeType)">-</span>
          <span v-else-if="nodeDetailDialog.data.approvalMode === 'single'">单人审批（仅一人审批）</span>
          <span v-else-if="nodeDetailDialog.data.approvalMode === 'or'">或签（任意一人同意即可）</span>
          <span v-else-if="nodeDetailDialog.data.approvalMode === 'and'">会签（所有人都需同意）</span>
          <span v-else-if="nodeDetailDialog.data.approvalMode === 'sequence'">依次审批（按顺序审批）</span>
          <span v-else>-</span>
        </el-descriptions-item>
        <el-descriptions-item label="审批人类型">
          <span v-if="isSpecialNode(nodeDetailDialog.data.nodeType)">-</span>
          <span v-else-if="nodeDetailDialog.data.approverType === 'user'">指定用户</span>
          <span v-else-if="nodeDetailDialog.data.approverType === 'dept'">部门</span>
          <span v-else-if="nodeDetailDialog.data.approverType === 'role'">角色</span>
          <span v-else-if="nodeDetailDialog.data.approverType === 'starter'">发起人</span>
          <span v-else>-</span>
        </el-descriptions-item>
        <el-descriptions-item label="审批人范围" :span="2">
          <span v-if="isSpecialNode(nodeDetailDialog.data.nodeType)">-</span>
          <span v-else-if="nodeDetailDialog.data.approverNames">{{ nodeDetailDialog.data.approverNames }}</span>
          <span v-else>-</span>
        </el-descriptions-item>
        <el-descriptions-item label="执行状态" :span="2">
          <template v-if="nodeDetailDialog.executionStatus">
            <el-tag v-if="nodeDetailDialog.executionStatus.status === 2" type="success">已完成</el-tag>
            <el-tag v-else-if="nodeDetailDialog.executionStatus.status === 1" type="warning">执行中</el-tag>
            <el-tag v-else-if="nodeDetailDialog.executionStatus.status === 3" type="danger">已拒绝</el-tag>
            <el-tag v-else-if="nodeDetailDialog.executionStatus.status === 4" type="info">已跳过</el-tag>
            <el-tag v-else type="info">待执行</el-tag>
          </template>
          <el-tag v-else-if="nodeDetailDialog.data.nodeType === 'start' || nodeDetailDialog.data.nodeType === 'circle'" type="success">已完成</el-tag>
          <el-tag v-else type="info">未执行</el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="开始时间" :span="2" v-if="nodeDetailDialog.executionStatus">
          {{ nodeDetailDialog.executionStatus.startTime ? formatDateTime(nodeDetailDialog.executionStatus.startTime) : '-' }}
        </el-descriptions-item>
        <el-descriptions-item label="完成时间" :span="2" v-if="nodeDetailDialog.executionStatus">
          {{ nodeDetailDialog.executionStatus.completeTime ? formatDateTime(nodeDetailDialog.executionStatus.completeTime) : '-' }}
        </el-descriptions-item>
        <el-descriptions-item label="审批意见" :span="2" v-if="nodeDetailDialog.executionStatus">
          {{ nodeDetailDialog.executionStatus.approvalComment || '-' }}
        </el-descriptions-item>
      </el-descriptions>
    </el-dialog>
  </div>
</template>

<script setup lang="ts" name="WorkFlowCompletedTasks">
  import { reactive, ref, onMounted, computed } from 'vue'
  import { ElMessage } from 'element-plus'
  import { formatDate } from '@/utils/formatTime'
  import 'vform3-builds/dist/render.style.css'

  import FormRender from '../components/FormRender.vue'
  import { getTodos, getWorkflowLogs, getWorkflowInstance, getAllFlowNodes } from '@/api/workflow'

  interface CompletedTodo {
    id: number
    title: string
    flowName: string
    stepName?: string
    starterName: string
    priority?: number
    status: number
    handleTime?: string
    handleComment?: string
    instanceCode: string
    stepCode: string
    todoType?: string
  }

  const showAdvanceQueryUI = ref(false)
  const changeAdvanceQueryUI = () => {
    showAdvanceQueryUI.value = !showAdvanceQueryUI.value
  }

  const state = reactive({
    loading: false,
    tableData: [] as CompletedTodo[],
    queryParams: {
      keyword: '',
      status: undefined as number | undefined, // 默认显示全部已办任务
      todoType: undefined as string | undefined,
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
    data: null as CompletedTodo | null,
    logs: [] as any[],
    formRecord: null as any,
    activeTab: 'info',
    loadingAllNodes: false,
    allNodesData: null as any
  })

  const nodeDetailDialog = reactive({
    visible: false,
    data: null as any,
    executionStatus: null as any
  })

  // 后端已经通过 isCompleted 参数过滤了待处理状态，这里直接使用表格数据
  // 如果用户选择了状态筛选，在 handleQuery 中已经处理
  const filteredTableData = computed(() => {
    return state.tableData
  })

  onMounted(() => {
    handleQuery()
  })

  const formatDateTime = (value: string) => formatDate(new Date(value), 'YYYY-mm-dd HH:MM:SS')

  const resetQuery = () => {
    state.queryParams.keyword = ''
    state.queryParams.todoType = undefined
    state.queryParams.priority = undefined
    state.queryParams.status = undefined // 重置为全部
    state.tableParams.page = 1
    handleQuery()
  }

  const handleQuery = async () => {
    state.loading = true
    try {
      const params = {
        ...state.queryParams,
        page: state.tableParams.page,
        pageSize: state.tableParams.pageSize,
        isCompleted: true // 标识查询已办任务，后端会自动过滤掉待处理状态
      }

      const res = await getTodos(params)
      // 兼容不同的数据结构：result.items 或 list 或 records 或直接是数组
      const result = res.data?.result ?? res.data

      // 获取数据列表，兼容多种数据结构
      let dataList: any[] = []
      if (Array.isArray(result)) {
        dataList = result
      } else if (result?.items && Array.isArray(result.items)) {
        dataList = result.items
      } else if (result?.list && Array.isArray(result.list)) {
        dataList = result.list
      } else if (result?.records && Array.isArray(result.records)) {
        dataList = result.records
      }

      // 后端已经过滤了待处理状态，这里只需要根据用户选择的状态进一步筛选
      let filteredList = dataList
      if (state.queryParams.status !== undefined && state.queryParams.status !== null) {
        const filterStatus = typeof state.queryParams.status === 'string' ? parseInt(state.queryParams.status, 10) : Number(state.queryParams.status)
        filteredList = dataList.filter((item: any) => {
          const status = item.status
          const statusNum = typeof status === 'string' ? parseInt(status, 10) : Number(status)
          return statusNum === filterStatus
        })
      }

      state.tableData = filteredList
      // 如果返回的是分页数据，使用分页的总数；否则使用过滤后的数量
      if (result?.total !== undefined) {
        state.tableParams.total = result.total
      } else {
        state.tableParams.total = filteredList.length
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

  const viewDetail = async (row: CompletedTodo) => {
    detailDialog.data = row
    detailDialog.visible = true
    detailDialog.loading = true
    detailDialog.logs = []
    detailDialog.formRecord = null
    detailDialog.activeTab = 'info'
    detailDialog.allNodesData = null // 清除之前的全部节点数据
    try {
      const [logsRes, instanceRes] = await Promise.all([getWorkflowLogs(row.instanceCode), getWorkflowInstance(row.instanceCode)])
      // 按操作时间倒序排列（最新的在上面）
      const logs = logsRes.data?.result ?? []
      detailDialog.logs = logs.sort((a: any, b: any) => {
        return new Date(b.createTime).getTime() - new Date(a.createTime).getTime()
      })
      const instance = instanceRes.data?.result ?? instanceRes.data?.data ?? instanceRes.data
      detailDialog.formRecord = instance?.formRecord ?? null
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
    // 根据 stepCode 匹配节点（LogicFlow 的节点 ID 通常会作为 stepCode）
    return detailDialog.allNodesData.executedSteps.find((step: any) => step.stepCode === nodeId || step.stepId === nodeId)
  }

  const viewNodeDetail = (node: any) => {
    nodeDetailDialog.data = node
    nodeDetailDialog.executionStatus = getNodeExecutionStatus(node.nodeId)
    nodeDetailDialog.visible = true
  }

  const isSpecialNode = (nodeType: string) => {
    // 开始节点、结束节点、条件节点等特殊节点没有审批人
    const specialTypes = ['start', 'circle', 'end', 'rect', 'condition', 'gateway', 'parallel', 'exclusive']
    return specialTypes.includes(nodeType?.toLowerCase())
  }
</script>

<style scoped>
  .workFlow-completed-container {
    /* width: 100%;
	height: 100%; */
  }

  .full-table {
    margin-top: 10px;
  }

  .timeline-item {
    font-size: 13px;
  }

  .timeline-title {
    font-weight: 600;
    margin-bottom: 4px;
  }

  .timeline-operator,
  .timeline-result,
  .timeline-error {
    color: #666;
    margin-bottom: 2px;
  }

  .text-success {
    color: #13ce66;
  }

  .text-danger {
    color: #ff4d4f;
  }

  .empty-log {
    text-align: center;
    color: #909399;
    padding: 10px 0;
  }

  .form-meta {
    margin-top: 10px;
    display: flex;
    align-items: center;
    gap: 8px;
  }

  .mb10 {
    margin-bottom: 10px;
  }

  :deep(.el-input),
  :deep(.el-select) {
    width: 100%;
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
</style>
