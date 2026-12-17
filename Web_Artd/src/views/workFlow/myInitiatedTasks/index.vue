<template>
  <div class="workFlow-initiated-container">
    <el-card shadow="hover" :body-style="{ paddingBottom: '0' }">
      <el-form :model="state.queryParams" ref="queryForm">
        <el-row :gutter="10">
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="关键字">
              <el-input v-model="state.queryParams.keyword" placeholder="流程名称 / 实例编码" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="8" :lg="6" class="mb10">
            <el-form-item label="状态">
              <el-select v-model="state.queryParams.status" placeholder="全部状态" clearable>
                <el-option v-for="item in statusOptions" :key="item.value" :label="item.label" :value="item.value" />
              </el-select>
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
      <el-table :data="state.tableData" v-loading="state.loading" border row-key="instanceCode">
        <el-table-column type="index" label="序号" width="60" align="center" />
        <el-table-column prop="flowName" label="流程名称" min-width="120" show-overflow-tooltip />
        <el-table-column prop="instanceCode" label="实例编码" min-width="200" show-overflow-tooltip />
        <el-table-column prop="version" label="版本" width="100" align="center">
          <template #default="{ row }">
            <el-tag type="info">v{{ row.version }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="starterName" label="所属模块" show-overflow-tooltip>
          <template #default="{ row }">
            {{ row.businessModule || '通用流程' }}
          </template>
        </el-table-column>
        <el-table-column prop="starterName" label="发起人" show-overflow-tooltip />
        <el-table-column prop="starterDeptName" label="发起部门" show-overflow-tooltip />
        <el-table-column prop="status" label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag :type="statusTagType(row.status)">{{ statusText(row.status) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="startTime" label="发起时间" width="180">
          <template #default="{ row }">
            {{ formatDateTime(row.startTime) }}
          </template>
        </el-table-column>
        <el-table-column prop="completeTime" label="完成时间" width="180">
          <template #default="{ row }">
            <span v-if="row.completeTime">{{ formatDateTime(row.completeTime) }}</span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column prop="remark" label="备注" show-overflow-tooltip />
        <el-table-column label="操作" width="400" fixed="right" align="center">
          <template #default="{ row }">
            <el-button text type="info" icon="ele-InfoFilled" @click="openDetail(row)">详情</el-button>
            <el-button text type="warning" icon="ele-VideoPause" @click="handleControl(row, 'pause')" :disabled="row.status !== WorkflowStatusEnum.Running"> 暂停 </el-button>
            <el-button text type="success" icon="ele-VideoPlay" @click="handleControl(row, 'resume')" :disabled="row.status !== WorkflowStatusEnum.Suspended"> 恢复 </el-button>
            <el-button text type="danger" icon="ele-RefreshLeft" @click="handleControl(row, 'cancel')" :disabled="row.status !== WorkflowStatusEnum.Running"> 取消 </el-button>
            <el-button text type="danger" icon="ele-Delete" @click="handleDelete(row)" :disabled="!canDelete(row.status)"> 删除 </el-button>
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

    <el-dialog v-model="detailDialog.visible" title="流程详情" width="1000px" draggable :close-on-click-modal="false" :destroy-on-close="true">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-InfoFilled /> </el-icon>
          <span> 流程详情 </span>
        </div>
      </template>

      <el-tabs v-model="detailDialog.activeTab" @tab-click="handleTabClick">
        <el-tab-pane label="基本信息" name="info">
          <el-skeleton :loading="detailDialog.loading" animated>
            <template #template>
              <el-skeleton-item variant="h3" style="width: 30%" />
              <el-skeleton-item variant="text" v-for="n in 4" :key="n" />
            </template>
            <template #default>
              <el-descriptions :column="2" border v-if="detailDialog.baseInfo">
                <el-descriptions-item label="流程名称">{{ detailDialog.baseInfo.flowName }}</el-descriptions-item>
                <el-descriptions-item label="实例编码">{{ detailDialog.baseInfo.instanceCode }}</el-descriptions-item>
                <el-descriptions-item label="状态">
                  <el-tag :type="statusTagType(detailDialog.baseInfo.status)">{{ statusText(detailDialog.baseInfo.status) }}</el-tag>
                </el-descriptions-item>
                <el-descriptions-item label="版本号">
                  <el-tag>v{{ detailDialog.baseInfo.version }}</el-tag>
                </el-descriptions-item>
                <el-descriptions-item label="发起时间">{{ formatDateTime(detailDialog.baseInfo.startTime) }}</el-descriptions-item>
                <el-descriptions-item label="完成时间">
                  {{ detailDialog.baseInfo.completeTime ? formatDateTime(detailDialog.baseInfo.completeTime) : '-' }}
                </el-descriptions-item>
                <el-descriptions-item label="备注" :span="2">
                  {{ detailDialog.baseInfo.remark || '--' }}
                </el-descriptions-item>
                <el-descriptions-item label="业务数据" :span="2">
                  <el-input type="textarea" :autosize="{ minRows: 4, maxRows: 6 }" :model-value="formatJson(detailDialog.baseInfo.businessData)" readonly />
                </el-descriptions-item>
              </el-descriptions>

              <!-- 业务模块详情 -->
              <BusinessModuleDetail
                :business-module="detailDialog.baseInfo?.businessModule || detailDialog.baseInfo?.BusinessModule"
                :business-id="detailDialog.baseInfo?.businessId ?? detailDialog.baseInfo?.BusinessId"
              />
            </template>
          </el-skeleton>
        </el-tab-pane>
        <el-tab-pane label="表单数据" name="form">
          <el-skeleton :loading="detailDialog.loading" animated>
            <template #default>
              <FormRender
                :schema-json="detailDialog.formRecord?.schemaJson || detailDialog.formRecord?.SchemaJson"
                :form-data="detailDialog.formRecord?.formData || detailDialog.formRecord?.FormData"
                :form-version="detailDialog.formRecord?.formVersion || detailDialog.formRecord?.FormVersion"
                :submit-time="detailDialog.formRecord?.submitTime || detailDialog.formRecord?.SubmitTime"
                :disabled="true"
                :show-meta="true"
              />
            </template>
          </el-skeleton>
        </el-tab-pane>
        <el-tab-pane label="步骤进度" name="steps">
          <el-table :data="detailDialog.steps" style="width: 100%; margin-bottom: 20px" row-key="id" border default-expand-all v-loading="detailDialog.loading" :tree-props="{ children: 'children' }">
            <el-table-column type="expand">
              <template #default="{ row }">
                <div v-if="row.todos && row.todos.length > 0" style="padding: 10px 50px">
                  <el-descriptions title="待办任务详情" :column="1" border>
                    <el-descriptions-item v-for="(todo, index) in row.todos" :key="todo.todoId">
                      <template #label>
                        <span>{{ todo.todoUserName }}</span>
                      </template>
                      <div>
                        <el-tag :type="getTodoStatusInfo(todo).tagType">
                          {{ getTodoStatusInfo(todo).text }}
                        </el-tag>
                        <span v-if="todo.handleTime" style="margin-left: 10px; color: #909399; font-size: 12px">
                          {{ formatDateTime(todo.handleTime) }}
                        </span>
                        <div v-if="todo.handleComment" style="margin-top: 5px; color: #606266">审批意见：{{ todo.handleComment }}</div>
                      </div>
                    </el-descriptions-item>
                  </el-descriptions>
                </div>
                <div v-else style="padding: 10px 50px; color: #909399; text-align: center">该步骤无待办任务</div>
              </template>
            </el-table-column>
            <el-table-column prop="stepName" label="步骤名称" min-width="200" />
            <el-table-column prop="stepType" label="类型" width="120" />
            <el-table-column prop="approvalMode" label="审批模式" width="100" align="center">
              <template #default="{ row }">
                <span v-if="row.approvalMode === 'single'">单人</span>
                <span v-else-if="row.approvalMode === 'or'">或签</span>
                <span v-else-if="row.approvalMode === 'and'">会签</span>
                <span v-else>-</span>
              </template>
            </el-table-column>
            <el-table-column prop="status" label="状态" width="100" align="center">
              <template #default="{ row }">
                <el-tag v-if="row.status === 2" type="success">已完成</el-tag>
                <el-tag v-else-if="row.status === 1" type="warning">执行中</el-tag>
                <el-tag v-else-if="row.status === 3" type="danger">已拒绝</el-tag>
                <el-tag v-else-if="row.status === 4" type="info">已跳过</el-tag>
                <el-tag v-else type="info">待执行</el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="startTime" label="开始时间" width="160">
              <template #default="{ row }">
                {{ row.startTime ? formatDateTime(row.startTime) : '-' }}
              </template>
            </el-table-column>
            <el-table-column prop="completeTime" label="完成时间" width="160">
              <template #default="{ row }">
                {{ row.completeTime ? formatDateTime(row.completeTime) : '-' }}
              </template>
            </el-table-column>
            <el-table-column label="待办人数" width="100" align="center">
              <template #default="{ row }">
                <span v-if="row.todos && getTodoCount(row.todos) > 0" style="cursor: pointer"> {{ getTodoCount(row.todos) }}人 </span>
                <span v-else>-</span>
              </template>
            </el-table-column>
          </el-table>
        </el-tab-pane>
        <el-tab-pane label="执行日志" name="logs">
          <el-skeleton :loading="detailDialog.loading" animated>
            <template #default>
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
            </template>
          </el-skeleton>
        </el-tab-pane>
        <el-tab-pane label="全部节点" name="allNodes">
          <el-skeleton :loading="detailDialog.loadingAllNodes" animated>
            <template #default>
              <div v-if="detailDialog.allNodesData">
                <el-alert title="节点说明" type="info" :closable="false" style="margin-bottom: 15px">
                  <template #default>
                    <div>此页面展示流程设计中的所有节点，包括待执行的节点。</div>
                    <div style="margin-top: 5px">
                      <el-tag type="success" style="margin-right: 5px">已完成</el-tag>
                      <el-tag type="warning" style="margin-right: 5px">执行中</el-tag>
                      <el-tag type="info" style="margin-right: 5px">待执行</el-tag>
                      <el-tag type="danger">已拒绝</el-tag>
                    </div>
                  </template>
                </el-alert>
                <el-table :data="detailDialog.allNodesData.allNodes" style="width: 100%" border>
                  <!-- <el-table-column prop="nodeId" label="节点ID" width="200" show-overflow-tooltip />
									<el-table-column prop="nodeType" label="节点类型" width="110" /> -->
                  <el-table-column prop="nodeText" label="节点名称" align="center" min-width="150" show-overflow-tooltip />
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
                      <span v-else>-</span>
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
          <el-tag v-else type="info">待执行</el-tag>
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

<script setup lang="ts" name="WorkFlowMyInitiatedTasks">
  import { reactive, onMounted } from 'vue'
  import { useRoute } from 'vue-router'
  import { ElMessage, ElMessageBox } from 'element-plus'
  import 'vform3-builds/dist/render.style.css'
  import { myInstances, getWorkflowInstance, getWorkflowSteps, getWorkflowLogs, getAllFlowNodes, cancelWorkflow, pauseWorkflow, resumeWorkflow, deleteWorkflowInstance } from '@/api/workflow'
  import { formatDate } from '@/utils/formatTime'
  import FormRender from '../components/FormRender.vue'
  import BusinessModuleDetail from '../components/BusinessModuleDetail.vue'

  enum WorkflowStatusEnum {
    Pending = 0,
    Running = 1,
    Completed = 2,
    Terminated = 3,
    Suspended = 4
  }

  interface WorkflowInstanceItem {
    id: number
    instanceCode: string
    workflowCode: string
    flowName: string
    status: number
    startTime: string
    completeTime?: string
    remark?: string
    version: number
  }

  interface WorkflowLog {
    id: number
    actionContent?: string
    actionType?: string
    operatorName?: string
    result?: string
    errorMessage?: string
    createTime: string
  }

  const state = reactive({
    loading: false,
    tableData: [] as WorkflowInstanceItem[],
    queryParams: {
      keyword: '',
      status: undefined as number | undefined
    },
    tableParams: {
      page: 1,
      pageSize: 20,
      total: 0
    }
  })

  const statusOptions = [
    { label: '待执行', value: WorkflowStatusEnum.Pending },
    { label: '运行中', value: WorkflowStatusEnum.Running },
    { label: '已完成', value: WorkflowStatusEnum.Completed },
    { label: '已终止', value: WorkflowStatusEnum.Terminated },
    { label: '已暂停', value: WorkflowStatusEnum.Suspended }
  ]

  const detailDialog = reactive({
    visible: false,
    loading: false,
    activeTab: 'info',
    baseInfo: null as any,
    steps: [] as any[],
    logs: [] as WorkflowLog[],
    formRecord: null as any,
    loadingAllNodes: false,
    allNodesData: null as any
  })

  const nodeDetailDialog = reactive({
    visible: false,
    data: null as any,
    executionStatus: null as any
  })

  const formatDateTime = (value: string | Date) => {
    if (!value) return '-'
    return formatDate(new Date(value), 'YYYY-mm-dd HH:MM:SS')
  }

  const formatJson = (value?: string | null) => {
    if (!value) return ''
    try {
      return JSON.stringify(JSON.parse(value), null, 2)
    } catch (error) {
      return value
    }
  }

  // 规范化步骤数据，统一字段名为 camelCase
  const normalizeStepsData = (steps: any[]): any[] => {
    if (!Array.isArray(steps)) return []

    return steps.map((step: any) => {
      const normalized: any = {
        id: step.id || step.Id,
        instanceCode: step.instanceCode || step.InstanceCode,
        stepId: step.stepId || step.StepId,
        stepCode: step.stepCode || step.StepCode,
        parentStepId: step.parentStepId || step.ParentStepId,
        parentStepCode: step.parentStepCode || step.ParentStepCode,
        stepName: step.stepName || step.StepName,
        stepType: step.stepType || step.StepType,
        status: step.status || step.Status,
        approvalMode: step.approvalMode || step.ApprovalMode,
        approverType: step.approverType || step.ApproverType,
        approverIds: step.approverIds || step.ApproverIds,
        currentApproverId: step.currentApproverId || step.CurrentApproverId,
        approvalComment: step.approvalComment || step.ApprovalComment,
        autoPass: step.autoPass || step.AutoPass,
        parallelGroup: step.parallelGroup || step.ParallelGroup,
        expectedCompleteTime: step.expectedCompleteTime || step.ExpectedCompleteTime,
        startTime: step.startTime || step.StartTime,
        completeTime: step.completeTime || step.CompleteTime,
        sort: step.sort || step.Sort,
        todos: step.todos || step.Todos,
        children: null as any
      }

      // 递归处理子节点
      if (step.children || step.Children) {
        normalized.children = normalizeStepsData(step.children || step.Children)
      }

      return normalized
    })
  }

  const statusText = (status: number) => {
    switch (status) {
      case WorkflowStatusEnum.Pending:
        return '待执行'
      case WorkflowStatusEnum.Running:
        return '运行中'
      case WorkflowStatusEnum.Completed:
        return '已完成'
      case WorkflowStatusEnum.Terminated:
        return '已终止'
      case WorkflowStatusEnum.Suspended:
        return '已暂停'
      default:
        return '未知'
    }
  }

  const statusTagType = (status: number) => {
    switch (status) {
      case WorkflowStatusEnum.Pending:
        return 'info'
      case WorkflowStatusEnum.Running:
        return 'warning'
      case WorkflowStatusEnum.Completed:
        return 'success'
      case WorkflowStatusEnum.Terminated:
        return 'danger'
      case WorkflowStatusEnum.Suspended:
        return 'warning'
      default:
        return 'info'
    }
  }

  const stepStatusText = (status: number) => {
    switch (status) {
      case 0:
        return '待执行'
      case 1:
        return '执行中'
      case 2:
        return '已完成'
      case 3:
        return '已拒绝'
      case 4:
        return '已跳过'
      default:
        return '未知'
    }
  }

  // 待办任务状态与类型展示（审批 / 抄送 / 通知等）
  const getTodoStatusInfo = (todo: any) => {
    // 兼容后端可能的大小写字段
    const todoType = todo.todoType || todo.TodoType || 'todo'
    const status = typeof todo.status === 'number' ? todo.status : typeof todo.Status === 'number' ? todo.Status : 0

    // 抄送/通知类：不展示为“待处理”，而是单独的类型文案
    if (todoType === 'cc') {
      return { text: '抄送', tagType: 'info' }
    }
    if (todoType === 'notify') {
      return { text: '通知', tagType: 'info' }
    }

    // 默认视为审批待办
    switch (status) {
      case 1:
        return { text: '已处理', tagType: 'success' }
      case 2:
        return { text: '已拒绝', tagType: 'danger' }
      case 3:
        return { text: '已退回', tagType: 'warning' }
      case 4:
        return { text: '已跳过', tagType: 'info' }
      default:
        return { text: '待处理', tagType: 'warning' }
    }
  }

  // 统计真实待办人数（不包含抄送/通知等）
  const getTodoCount = (todos: any[] = []) => {
    return todos.filter((todo) => {
      const todoType = todo.todoType || todo.TodoType || 'todo'
      return todoType === 'todo'
    }).length
  }

  // 判断是否可以删除
  const canDelete = (status: number) => {
    // 所有状态的流程都可以删除（只有发起人可以删除）
    // 运行中和已暂停的流程删除时会提示先取消
    return true
  }

  const parsePagedResult = (res: any) => {
    const data = res?.data?.result ?? res?.data?.data ?? res?.data
    return {
      items: data?.items ?? data?.list ?? data?.rows ?? [],
      total: data?.total ?? data?.totalCount ?? data?.count ?? 0
    }
  }

  const parseData = (res: any) => res?.data?.result ?? res?.data?.data ?? res?.data ?? null

  const handleQuery = async () => {
    state.loading = true
    try {
      const params = {
        ...state.queryParams,
        page: state.tableParams.page,
        pageSize: state.tableParams.pageSize
      }
      const res = await myInstances(params)
      const parsed = parsePagedResult(res)
      state.tableData = parsed.items
      state.tableParams.total = parsed.total
    } catch (error: any) {
      ElMessage.error(error.message || '查询失败')
    } finally {
      state.loading = false
    }
  }

  const resetQuery = () => {
    state.queryParams.keyword = ''
    state.queryParams.status = undefined
    state.tableParams.page = 1
    handleQuery()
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

  const openDetail = async (row: WorkflowInstanceItem) => {
    detailDialog.visible = true
    detailDialog.loading = true
    detailDialog.activeTab = 'info'
    detailDialog.allNodesData = null // 清除之前的全部节点数据
    try {
      const [infoRes, stepsRes, logsRes] = await Promise.all([getWorkflowInstance(row.instanceCode), getWorkflowSteps(row.instanceCode), getWorkflowLogs(row.instanceCode)])
      detailDialog.baseInfo = parseData(infoRes)
      // 确保正确获取 formRecord（兼容 PascalCase 和 camelCase）
      const rawFormRecord = detailDialog.baseInfo?.formRecord || detailDialog.baseInfo?.FormRecord

      if (rawFormRecord) {
        // 统一转换为 camelCase 格式，方便前端使用
        detailDialog.formRecord = {
          id: rawFormRecord.id || rawFormRecord.Id,
          formId: rawFormRecord.formId || rawFormRecord.FormId,
          formCode: rawFormRecord.formCode || rawFormRecord.FormCode,
          formVersion: rawFormRecord.formVersion || rawFormRecord.FormVersion,
          formName: rawFormRecord.formName || rawFormRecord.FormName,
          formType: rawFormRecord.formType || rawFormRecord.FormType,
          schemaJson: rawFormRecord.schemaJson || rawFormRecord.SchemaJson,
          uiSchemaJson: rawFormRecord.uiSchemaJson || rawFormRecord.UiSchemaJson,
          ruleJson: rawFormRecord.ruleJson || rawFormRecord.RuleJson,
          formData: rawFormRecord.formData || rawFormRecord.FormData,
          submitTime: rawFormRecord.submitTime || rawFormRecord.SubmitTime,
          submitterName: rawFormRecord.submitterName || rawFormRecord.SubmitterName
        }
      } else {
        detailDialog.formRecord = null
      }

      // 处理步骤数据，确保字段名统一为 camelCase，并处理树形结构
      const rawSteps = parseData(stepsRes) ?? []
      detailDialog.steps = normalizeStepsData(rawSteps)
      // 按操作时间倒序排列（最新的在上面）
      const logs = parseData(logsRes) ?? []
      detailDialog.logs = logs.sort((a: WorkflowLog, b: WorkflowLog) => {
        return new Date(b.createTime).getTime() - new Date(a.createTime).getTime()
      })
    } catch (error: any) {
      ElMessage.error(error.message || '获取详情失败')
    } finally {
      detailDialog.loading = false
    }
  }

  const controlApiMap = {
    cancel: cancelWorkflow,
    pause: pauseWorkflow,
    resume: resumeWorkflow
  }

  const actionTextMap: Record<string, string> = {
    cancel: '取消流程',
    pause: '暂停流程',
    resume: '恢复流程'
  }

  const handleControl = (row: WorkflowInstanceItem, action: 'cancel' | 'pause' | 'resume') => {
    const api = controlApiMap[action]
    if (!api) return

    ElMessageBox.prompt('请输入备注（可选）', actionTextMap[action], {
      // type: 'info',
      inputPlaceholder: '可填写原因或备注',
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      inputType: 'textarea',
      inputValue: ''
    })
      .then(async (data: any) => {
        const value = data?.value
        try {
          await api({
            instanceCode: row.instanceCode,
            remark: value || undefined
          })
          ElMessage.success(`${actionTextMap[action]}成功`)
          handleQuery()
          if (detailDialog.visible) {
            openDetail(row)
          }
        } catch (error: any) {
          ElMessage.error(error.message || `${actionTextMap[action]}失败`)
        }
      })
      .catch(() => {
        /* 用户取消 */
      })
  }

  const handleDelete = (row: WorkflowInstanceItem) => {
    const currentStatusText = statusText(row.status)
    const isRunning = row.status === WorkflowStatusEnum.Running
    const isSuspended = row.status === WorkflowStatusEnum.Suspended

    let confirmMessage = `确认删除流程实例「${row.instanceCode}」吗？\n\n当前状态：${currentStatusText}`
    if (isRunning || isSuspended) {
      confirmMessage += `\n\n⚠️ 该流程正在${isRunning ? '运行中' : '已暂停'}，删除前系统会自动取消该流程。`
    }
    confirmMessage += `\n\n删除后将无法恢复，请谨慎操作！`

    ElMessageBox.confirm(confirmMessage, '删除确认', {
      confirmButtonText: '确定删除',
      cancelButtonText: '取消',
      type: 'warning',
      dangerouslyUseHTMLString: false
    })
      .then(async () => {
        try {
          // 执行删除（后端会自动处理运行中和已暂停的流程）
          await deleteWorkflowInstance({
            instanceCode: row.instanceCode,
            remark: isRunning || isSuspended ? '删除前自动取消' : undefined
          })
          ElMessage.success('删除成功')
          handleQuery()
          if (detailDialog.visible && detailDialog.baseInfo?.instanceCode === row.instanceCode) {
            detailDialog.visible = false
          }
        } catch (error: any) {
          ElMessage.error(error?.message || '删除失败')
        }
      })
      .catch(() => {
        /* 用户取消 */
      })
  }

  const handleTabClick = async (tab: any) => {
    if (tab.paneName === 'allNodes' && !detailDialog.allNodesData && detailDialog.baseInfo) {
      await loadAllFlowNodes(detailDialog.baseInfo.instanceCode)
    }
  }

  const loadAllFlowNodes = async (instanceCode: string) => {
    detailDialog.loadingAllNodes = true
    try {
      const res = await getAllFlowNodes(instanceCode)
      detailDialog.allNodesData = parseData(res)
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

  const route = useRoute()

  onMounted(async () => {
    await handleQuery()

    // 检查路由参数，如果有 instanceCode，自动打开详情对话框
    const instanceCode = route.query.instanceCode as string
    if (instanceCode) {
      // 在表格数据中查找对应的流程实例
      const instance = state.tableData.find((item) => item.instanceCode === instanceCode)
      if (instance) {
        // 找到对应的流程实例，打开详情对话框
        await openDetail(instance)
      } else {
        // 如果表格中没有找到，可能是数据还没加载完或者是其他用户的流程
        // 直接通过 instanceCode 打开详情（openDetail 方法只需要 instanceCode）
        const tempInstance: WorkflowInstanceItem = {
          instanceCode: instanceCode
        } as WorkflowInstanceItem
        await openDetail(tempInstance)
      }
    }
  })
</script>

<style scoped>
  .workFlow-initiated-container {
    /* width: 100%;
	height: 100%;
	display: flex;
	flex-direction: column;
	gap: 10px; */
  }

  .full-table {
    flex: 1;
    display: flex;
    flex-direction: column;
  }

  .full-table .el-table {
    flex: 1;
    margin-bottom: 10px;
  }

  .mb10 {
    margin-bottom: 10px;
  }

  :deep(.el-input),
  :deep(.el-select) {
    width: 100%;
  }

  .timeline-item {
    font-size: 13px;
  }

  .form-meta {
    margin-top: 10px;
    display: flex;
    align-items: center;
    gap: 8px;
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
</style>
