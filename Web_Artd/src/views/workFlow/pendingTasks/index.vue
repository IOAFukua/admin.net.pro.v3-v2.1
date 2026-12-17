<template>
  <div class="sys-workFlow-pendingTasks-container">
    <el-card shadow="hover" :body-style="{ paddingBottom: '0' }">
      <el-form :model="state.queryParams" ref="queryForm">
        <el-row :gutter="10">
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="关键字">
              <el-input v-model="state.queryParams.keyword" placeholder="标题/流程名称/实例编码" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="状态">
              <el-select v-model="state.queryParams.status" placeholder="全部状态" clearable>
                <el-option label="待处理" :value="0" />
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
        <el-table-column prop="stepName" label="当前步骤" show-overflow-tooltip />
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
        <el-table-column prop="priority" width="100" align="center">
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
          </template>
        </el-table-column>
        <el-table-column prop="status" label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag v-if="getTodoType(row) === 'cc'" type="info">已抄送</el-tag>
            <el-tag v-else-if="row.status === 0" type="warning">待处理</el-tag>
            <el-tag v-else-if="row.status === 1 && row.isTransferred" type="info">已转办</el-tag>
            <el-tag v-else-if="row.status === 1" type="success">已处理</el-tag>
            <el-tag v-else-if="row.status === 2" type="danger">已拒绝</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="instanceStartTime" label="创建时间" show-overflow-tooltip />
        <el-table-column prop="createTime" label="发起时间" width="180" show-overflow-tooltip>
          <template #default="{ row }">
            <span v-if="row.createTime">{{ formatDateTime(row.createTime) }}</span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column label="操作" fixed="right" width="250" align="center">
          <template #default="{ row }">
            <el-button v-if="row.status === 0 && getTodoType(row) !== 'cc'" text type="primary" icon="ele-Check" @click="openApprove(row, 'approve')">同意</el-button>
            <el-button v-if="row.status === 0 && getTodoType(row) !== 'cc'" text type="danger" icon="ele-Close" @click="openApprove(row, 'reject')">拒绝</el-button>
            <el-button v-if="row.status === 0 && getTodoType(row) !== 'cc'" text type="warning" icon="ele-Connection" @click="openApprove(row, 'transfer')">转办</el-button>
            <el-button v-if="getTodoType(row) === 'cc'" text type="danger" icon="ele-Delete" @click="handleDelete(row)">删除</el-button>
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

    <!-- 审批对话框 -->
    <el-dialog v-model="approveDialog.visible" width="700px" draggable :close-on-click-modal="false" @close="resetApproveDialog">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Stamp /> </el-icon>
          <span> {{ approveDialog.title }} </span>
        </div>
      </template>

      <el-form :model="approveDialog.form" ref="approveFormRef" :rules="approveDialog.rules" label-width="auto" label-position="top">
        <el-form-item v-if="approveDialog.action === 'transfer'" label="转办给" prop="nextApproverId">
          <el-select v-model="approveDialog.form.nextApproverId" placeholder="请选择转办目标用户" filterable :loading="loadingUsers" style="width: 100%">
            <el-option v-for="user in userList" :key="user.id" :label="user.realName || user.account" :value="user.id">
              <span>{{ user.realName || user.account }}</span>
              <span style="color: #8492a6; font-size: 13px; margin-left: 10px">{{ user.account }}</span>
            </el-option>
          </el-select>
        </el-form-item>
        <el-form-item label="审批意见" prop="comment">
          <el-input v-model="approveDialog.form.comment" type="textarea" :rows="4" placeholder="请输入审批意见" maxlength="512" show-word-limit />
        </el-form-item>
      </el-form>
      <!-- 业务模块详情 -->
      <BusinessModuleDetail :business-module="approveDialog.businessModule" :business-id="approveDialog.businessId" />
      <el-divider border-style="dashed">表单数据</el-divider>
      <FormRender
        :schema-json="approveDialog.formRecord?.schemaJson"
        :form-data="approveDialog.formRecord?.formData"
        :form-version="approveDialog.formRecord?.formVersion"
        :submit-time="approveDialog.formRecord?.submitTime"
        :disabled="true"
        :show-meta="true"
      />
      <template #footer>
        <el-button icon="ele-CircleCloseFilled" @click="approveDialog.visible = false">取消</el-button>
        <el-button type="primary" icon="ele-CircleCheckFilled" @click="handleApprove" :loading="approveDialog.loading">确定</el-button>
      </template>
    </el-dialog>

    <!-- 详情对话框 -->
    <el-dialog v-model="detailDialog.visible" title="待办详情" width="1000px" draggable v-if="detailDialog.data">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-InfoFilled /> </el-icon>
          <span> 待办详情 </span>
        </div>
      </template>

      <el-tabs v-model="detailDialog.activeTab" @tab-click="handleTabClick">
        <el-tab-pane label="基本信息" name="info">
          <el-descriptions :column="2" border>
            <el-descriptions-item label="标题">{{ detailDialog.data.title }}</el-descriptions-item>
            <el-descriptions-item label="流程名称">{{ detailDialog.data.flowName }}</el-descriptions-item>
            <el-descriptions-item label="当前步骤">{{ detailDialog.data.stepName }}</el-descriptions-item>
            <el-descriptions-item label="发起人">{{ detailDialog.data.starterName }}</el-descriptions-item>
            <el-descriptions-item label="优先级">
              <el-tag v-if="detailDialog.data.priority === 1" type="danger">高</el-tag>
              <el-tag v-else-if="detailDialog.data.priority === 2" type="warning">中</el-tag>
              <el-tag v-else-if="detailDialog.data.priority === 3" type="info">低</el-tag>
            </el-descriptions-item>
            <el-descriptions-item label="状态">
              <el-tag v-if="getTodoType(detailDialog.data) === 'cc'" type="info">已抄送</el-tag>
              <el-tag v-else-if="detailDialog.data.status === 0" type="warning">待处理</el-tag>
              <el-tag v-else-if="detailDialog.data.status === 1 && detailDialog.data.isTransferred" type="info">已转办</el-tag>
              <el-tag v-else-if="detailDialog.data.status === 1" type="success">已处理</el-tag>
              <el-tag v-else-if="detailDialog.data.status === 2" type="danger">已拒绝</el-tag>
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

<script setup lang="ts" name="WorkFlowPendingTasks">
  import { reactive, ref, onMounted } from 'vue'
  import { ElMessage, ElMessageBox } from 'element-plus'
  import { formatDate } from '@/utils/formatTime'
  import 'vform3-builds/dist/render.style.css'

  import FormRender from '../components/FormRender.vue'
  import BusinessModuleDetail from '../components/BusinessModuleDetail.vue'
  import { getTodos, approveWorkflow, getWorkflowInstance, getWorkflowSteps, getAllFlowNodes, deleteTodo } from '@/api/workflow'

  import { getAPI } from '@/utils/axios-utils'
  import { SysUserApi } from '@/api-services/system/api'

  interface TodoItem {
    id: number
    title: string
    flowName: string
    stepName?: string
    starterName: string
    priority?: number
    status: number
    todoType?: string
    deadline?: string
    instanceStartTime?: string
    instanceCode: string
    stepCode: string
    handleComment?: string
    isTransferred?: boolean
  }

  const showAdvanceQueryUI = ref(false)
  const changeAdvanceQueryUI = () => {
    showAdvanceQueryUI.value = !showAdvanceQueryUI.value
  }

  const queryForm = ref()
  const approveFormRef = ref()
  const userList = ref<any[]>([])
  const loadingUsers = ref(false)

  const state = reactive({
    loading: false,
    tableData: [] as TodoItem[],
    queryParams: {
      keyword: '',
      status: 0 as number | undefined, // 默认只显示待处理的任务
      todoType: undefined as string | undefined,
      priority: undefined as number | undefined
    },
    tableParams: {
      page: 1,
      pageSize: 20,
      total: 0
    }
  })

  const approveDialog = reactive({
    visible: false,
    loading: false,
    action: '' as 'approve' | 'reject' | 'transfer',
    title: '',
    currentTodo: null as TodoItem | null,
    form: {
      comment: '',
      nextApproverId: undefined as number | undefined,
      nextApproverName: ''
    },
    rules: {
      comment: [{ required: true, message: '请输入审批意见', trigger: 'blur' }],
      nextApproverId: [{ required: true, message: '请选择转办目标用户', trigger: 'change' }]
    },
    formRecord: null as any,
    businessModule: undefined as string | undefined,
    businessId: undefined as string | number | undefined
  })

  const detailDialog = reactive({
    visible: false,
    loading: false,
    data: null as TodoItem | null,
    formRecord: null as any,
    activeTab: 'info',
    loadingAllNodes: false,
    allNodesData: null as any,
    businessModule: undefined as string | undefined,
    businessId: undefined as string | number | undefined
  })

  const nodeDetailDialog = reactive({
    visible: false,
    data: null as any,
    executionStatus: null as any
  })

  onMounted(() => {
    handleQuery()
  })

  const formatDateTime = (dateTime: string) => {
    return formatDate(new Date(dateTime), 'YYYY-mm-dd HH:MM:SS')
  }

  const getTodoType = (row: any) => {
    return row?.todoType || row?.TodoType || 'todo'
  }

  const resetQuery = () => {
    state.queryParams.keyword = ''
    state.queryParams.status = 0 // 重置时恢复为待处理状态
    state.queryParams.todoType = undefined
    state.queryParams.priority = undefined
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
      const res = await getTodos(params)
      // 兼容不同的数据结构：result.items 或 list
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
      // 返回表单记录和业务模块信息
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

  const loadUserList = async () => {
    if (userList.value.length > 0) return // 已加载过，避免重复请求

    try {
      loadingUsers.value = true
      const res = await getAPI(SysUserApi).apiSysUserPagePost({
        page: 1,
        pageSize: 10000 // 设置一个较大的值以获取所有用户
      })
      userList.value = res.data.result?.items ?? []
    } catch (error) {
      console.error('获取用户列表失败:', error)
      ElMessage.error('获取用户列表失败')
    } finally {
      loadingUsers.value = false
    }
  }

  const openApprove = async (row: TodoItem, action: 'approve' | 'reject' | 'transfer') => {
    approveDialog.action = action
    approveDialog.currentTodo = row
    approveDialog.title = action === 'approve' ? '审批通过' : action === 'reject' ? '审批拒绝' : '转办'
    approveDialog.form.comment = ''
    approveDialog.form.nextApproverId = undefined
    approveDialog.form.nextApproverName = ''
    const result = await fetchInstanceFormRecord(row.instanceCode)
    approveDialog.formRecord = result.formRecord
    approveDialog.businessModule = result.businessModule
    approveDialog.businessId = result.businessId
    approveDialog.visible = true

    // 如果是转办，需要加载用户列表
    if (action === 'transfer') {
      loadUserList()
    }
  }

  const resetApproveDialog = () => {
    approveDialog.form.comment = ''
    approveDialog.form.nextApproverId = undefined
    approveDialog.form.nextApproverName = ''
    approveDialog.currentTodo = null
    approveDialog.formRecord = null
    approveDialog.businessModule = undefined
    approveDialog.businessId = undefined
    if (approveFormRef.value) {
      approveFormRef.value.resetFields()
    }
  }

  const handleApprove = async () => {
    if (!approveFormRef.value || !approveDialog.currentTodo) return

    await approveFormRef.value.validate(async (valid: boolean) => {
      if (!valid || !approveDialog.currentTodo) return

      approveDialog.loading = true
      try {
        const params: any = {
          todoId: approveDialog.currentTodo.id,
          action: approveDialog.action,
          comment: approveDialog.form.comment
        }

        if (approveDialog.action === 'transfer') {
          if (!approveDialog.form.nextApproverId) {
            ElMessage.warning('请选择转办目标用户')
            return
          }
          params.nextApproverId = approveDialog.form.nextApproverId
          // 获取用户名
          const selectedUser = userList.value.find((u) => u.id === approveDialog.form.nextApproverId)
          params.nextApproverName = selectedUser ? selectedUser.realName || selectedUser.account : ''
        }

        await approveWorkflow(params)
        ElMessage.success(approveDialog.action === 'approve' ? '审批通过成功' : approveDialog.action === 'reject' ? '审批拒绝成功' : '转办成功')
        approveDialog.visible = false
        handleQuery()
      } catch (error: any) {
        ElMessage.error(error.message || '操作失败')
      } finally {
        approveDialog.loading = false
      }
    })
  }

  const handleDelete = async (row: TodoItem) => {
    ElMessageBox.confirm('确认删除该抄送记录吗？删除后将不再显示。', '删除确认', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning',
      dangerouslyUseHTMLString: false
    })
      .then(async () => {
        try {
          await deleteTodo({ id: row.id })
          ElMessage.success('删除成功')
          if (detailDialog.visible && detailDialog.data?.id === row.id) {
            detailDialog.visible = false
          }
          handleQuery()
        } catch (error: any) {
          ElMessage.error(error?.message || '删除失败')
        }
      })
      .catch(() => {
        /* 用户取消 */
      })
  }

  const viewDetail = async (row: TodoItem) => {
    detailDialog.visible = true
    detailDialog.loading = true
    detailDialog.data = row
    detailDialog.formRecord = null
    detailDialog.activeTab = 'info'
    detailDialog.allNodesData = null // 清除之前的全部节点数据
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
  .sys-workFlow-pendingTasks-container {
    /* width: 100%;
	height: 100%; */
  }

  .form-meta {
    margin-top: 10px;
    display: flex;
    align-items: center;
    gap: 8px;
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
