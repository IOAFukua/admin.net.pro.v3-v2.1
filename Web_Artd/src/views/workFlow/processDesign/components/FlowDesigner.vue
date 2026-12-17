<template>
  <div class="flow-designer">
    <!-- 
			流程设计器对话框
			- 全屏显示，可拖拽
			- 包含左侧画布区域和右侧属性面板
		-->
    <el-dialog v-model="state.visible" :title="state.title" draggable :close-on-click-modal="false" fullscreen class="flow-designer-dialog" @opened="handleOpened" @close="handleDialogClose">
      <!-- 自定义对话框头部 -->
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle">
            <ele-Edit />
          </el-icon>
          <span> {{ state.title }} </span>
        </div>
      </template>

      <!-- 左右分屏布局：画布区域(80%) + 属性面板(20%) -->
      <splitpanes class="default-theme">
        <!-- 左侧画布区域 -->
        <pane size="80" style="display: flex; position: relative">
          <!-- 框选功能开关 -->
          <div class="designer-switch">
            <el-switch v-model="state.enableSelection" @change="toggleSelection" active-text="框选开启" inactive-text="框选关闭" />
          </div>

          <!-- 工具栏面板 -->
          <PanelControl v-if="lf" :lf="lf" @catData="previewGraph"></PanelControl>

          <!-- 节点面板（拖拽添加节点） -->
          <FlowNodePanel v-if="lf" :lf="lf" />

          <!-- 画布容器 -->
          <div class="canvas-wrapper" ref="canvasRef" />

          <!-- 图数据预览对话框 -->
          <el-dialog title="图数据" v-model="preview.visible" width="50%" class="preview-data-dialog">
            <template #header>
              <div style="color: #fff">
                <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle">
                  <ele-Edit />
                </el-icon>
                <span>图数据</span>
              </div>
            </template>
            <PanelDataDialog :graphData="preview.graphData" />
          </el-dialog>
        </pane>

        <!-- 右侧属性面板区域 -->
        <pane size="20" style="display: flex; flex-direction: column">
          <PropertyDialog
            :lf="lf"
            :node-data="selectedElement"
            :form-json="formJson"
            :form-type="currentFlow?.formType ?? 0"
            :business-module="currentFlow?.businessModule"
            :flow-id="currentFlow?.id"
          />
        </pane>
      </splitpanes>

      <!-- 底部操作栏 -->
      <template #footer>
        <div class="foot-wrapper">
          <!-- 提示信息 -->
          <NoticeBar text="修改节点属性后请先点击右侧面板的'保存属性'按钮，再点击此处'保存流程'" />

          <!-- 操作按钮 -->
          <div class="footer-actions">
            <el-button icon="ele-CircleCloseFilled" @click="handleCancel">取消编辑</el-button>
            <el-button type="primary" icon="ele-CircleCheckFilled" :loading="state.saving" @click="handleSave">保存流程</el-button>
          </div>
        </div>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts" name="WorkFlowFlowDesigner">
  /**
   * 工作流流程设计器组件
   * 基于 LogicFlow 实现的流程图编辑器
   * 功能：
   * - 可视化编辑流程图（节点、连线）
   * - 节点/连线属性配置
   * - 流程保存与预览
   */
  import { reactive, ref, nextTick } from 'vue'
  import { ElMessage } from 'element-plus'
  import LogicFlow from '@logicflow/core'
  import { BpmnElement, InsertNodeInPolyline, Menu, MiniMap, SelectionSelect, Snapshot } from '@logicflow/extension'
  import '@logicflow/core/dist/index.css'
  import '@logicflow/extension/lib/style/index.css'
  import { Splitpanes, Pane } from 'splitpanes'
  import 'splitpanes/dist/splitpanes.css'
  import NoticeBar from '@/components/noticeBar/index.vue'
  import XEUtils from 'xe-utils'

  // 自定义组件导入
  // @ts-ignore
  import PanelControl from '@/views/workFlow/dataApproval/component/LogicFlow/Panel/PanelControl.vue'
  // @ts-ignore
  import PanelDataDialog from '@/views/workFlow/dataApproval/component/LogicFlow/Panel/PanelDataDialog.vue'
  // @ts-ignore
  import FlowNodePanel from './FlowNodePanel.vue'
  import PropertyDialog from './PropertyDialog.vue'
  import RegisterNode from '@/views/workFlow/dataApproval/component/LogicFlow/Register/RegisterNode'
  import RegisterEdge from '@/views/workFlow/dataApproval/component/LogicFlow/Register/RegisterEdge'
  import { saveFlowDesign, getWorkflowFormDetail } from '@/api/workflow'

  // 组件事件定义
  const emit = defineEmits(['saved'])

  /**
   * 工作流流程项接口定义
   */
  interface WorkflowFlowItem {
    id: number // 流程ID
    name: string // 流程名称
    code?: string // 流程编码
    flowJson?: string // 流程图数据JSON
    formJson?: string // 表单配置JSON
    formId?: number // 表单ID
    formCode?: string // 表单编码
    formName?: string // 表单名称
    formType?: number // 表单类型
    businessModule?: string // 业务模块
  }

  // LogicFlow 实例引用
  const lf = ref<InstanceType<typeof LogicFlow>>()
  // 画布容器引用
  const canvasRef = ref<HTMLElement>()
  // 当前编辑的流程数据
  const currentFlow = ref<WorkflowFlowItem>()
  // 是否正在初始化（用于防止重复初始化）
  const pendingInit = ref(false)

  /**
   * 组件状态管理
   */
  const state = reactive({
    visible: false, // 对话框显示状态
    title: '流程设计', // 对话框标题
    enableSelection: false, // 是否开启框选功能
    graphData: { nodes: [], edges: [] } as any, // 流程图数据
    saving: false // 保存中状态
  })

  /**
   * 预览对话框状态
   */
  const preview = reactive({
    visible: false, // 显示状态
    graphData: {} as Record<string, any> // 预览数据
  })

  // 当前选中的元素（节点或连线）
  const selectedElement = ref<any>(null)
  // 表单配置JSON字符串
  const formJson = ref<string>('')

  /**
   * 打开流程设计器对话框
   * @param flow - 要编辑的流程数据
   */
  const openDialog = async (flow: WorkflowFlowItem) => {
    currentFlow.value = flow
    state.title = `流程设计 - ${flow.name}`
    state.graphData = flow.flowJson ? JSON.parse(flow.flowJson) : { nodes: [], edges: [] }

    // 清空选中的元素，避免显示上一次的属性信息
    selectedElement.value = null

    // 获取表单配置
    // 优先使用流程中的 formJson，如果为空且有 formId，则从 API 获取
    if (flow.formJson && flow.formJson.trim() !== '') {
      formJson.value = flow.formJson
    } else if (flow.formId) {
      // 如果流程有 formId 但没有 formJson，尝试获取表单详情
      try {
        const res = await getWorkflowFormDetail({ id: flow.formId })
        const detail = res?.data?.result ?? res?.data?.data ?? res?.data
        formJson.value = detail?.schemaJson || ''
      } catch (error) {
        console.error('[FlowDesigner] 获取表单详情失败:', error)
        formJson.value = ''
      }
    } else {
      formJson.value = ''
    }

    state.visible = true
    pendingInit.value = true
  }

  /**
   * 对话框打开完成后的回调
   * 等待 DOM 渲染完成后初始化 LogicFlow
   */
  const handleOpened = () => {
    if (!pendingInit.value) return
    pendingInit.value = false
    nextTick(() => initLogicFlow())
  }

  /**
   * 初始化 LogicFlow 实例
   * 配置画布、插件、事件监听等
   */
  const initLogicFlow = () => {
    const container = canvasRef.value
    if (!container) return

    // 设置容器尺寸
    const parent = container.parentElement
    if (parent) {
      container.style.width = parent.clientWidth + 'px'
      container.style.height = parent.clientHeight + 'px'
    }

    // 如果已存在实例，先安全地销毁
    if (lf.value) {
      try {
        // 清理事件监听器
        const graphModel = (lf.value as any)?.graphModel
        if (graphModel?.eventCenter) {
          try {
            graphModel.eventCenter.off()
          } catch (e) {
            // 忽略事件清理错误
          }
        }
        // 销毁实例
        if (typeof lf.value.destroy === 'function') {
          lf.value.destroy()
        }
      } catch (error) {
        console.warn('[FlowDesigner] 销毁 LogicFlow 实例警告:', error)
      }
      lf.value = undefined

      // 清空容器 DOM
      if (container) {
        container.innerHTML = ''
      }

      // 清空选中的元素
      selectedElement.value = null

      // 等待 DOM 更新后继续初始化
      nextTick(() => {
        doInitLogicFlow()
      })
    } else {
      // 初始化新流程时，确保清空选中的元素
      selectedElement.value = null
      doInitLogicFlow()
    }
  }

  /**
   * 执行实际的 LogicFlow 初始化
   */
  const doInitLogicFlow = () => {
    const container = canvasRef.value
    if (!container) return

    // LogicFlow 基础配置
    const config = {
      stopScrollGraph: true, // 禁止鼠标滚轮滚动画布（使用键盘/手势代替）
      stopZoomGraph: false, // 允许鼠标滚轮缩放画布
      metaKeyMultipleSelected: true, // 支持 Ctrl/Cmd 多选
      keyboard: { enabled: true }, // 开启键盘快捷键
      snapline: true // 开启对齐线
    }

    // 创建 LogicFlow 实例
    lf.value = new LogicFlow({
      ...config,
      container,
      width: container.clientWidth,
      height: container.clientHeight,
      // 注册插件
      plugins: [BpmnElement, InsertNodeInPolyline, Menu, MiniMap, SelectionSelect, Snapshot],
      // 自定义ID生成器
      idGenerator: (type) => {
        let timestamp = XEUtils.toDateString(new Date(), 'yyyyMMddHHmmssSSS')
        if (type === 'start-node') {
          timestamp += '_snode'
        } else if (type === 'end-node') {
          timestamp += '_enode'
        } else if (type === 'user-node') {
          timestamp += '_unode'
        } else if (type === 'gateway-node') {
          timestamp += '_gnode'
        } else if (type === 'parallel-node') {
          timestamp += '_pnode'
        } else {
          timestamp += '_unknown'
        }
        return timestamp
      }
    })

    // 注册自定义节点
    RegisterNode.Register(lf.value)
    // 注册自定义边
    RegisterEdge.Register(lf.value)

    // 设置主题样式
    lf.value.setTheme({
      // 对齐线样式
      snapline: {
        stroke: '#FF0000', // 蓝色对齐线
        strokeWidth: 1
      },
      // 折线样式（连线）
      polyline: {
        stroke: 'var(--el-color-primary)', // 使用 Element Plus 主题色
        strokeWidth: 1.5,
        strokeDasharray: '10, 5' // 长虚线效果：实线10px，空白5px
      },
      // 边动画配置
      edgeAnimation: {
        stroke: '#FF6B6B', // 流动光点的颜色（红色/橙色更醒目）
        strokeDasharray: '20 10', // 动画虚线样式：流动线段长度20px，间隔10px
        animationDuration: '8s', // 动画周期：8秒完成一次流动
        animationIterationCount: 'infinite', // 无限循环播放
        animationTimingFunction: 'linear' // 匀速动画
      }
    })

    // ========== 事件监听 ==========

    /**
     * 节点点击事件
     * 选中节点并显示其属性
     */
    lf.value.on('node:click', ({ data }) => {
      selectedElement.value = { ...data, elementType: 'node' }
    })

    /**
     * 连线点击事件
     * 从图数据中获取最新属性并选中
     * 注意：LogicFlow 事件回调中的 data 可能不包含最新的 properties，
     * 因此必须从图数据中获取最新的边数据
     */
    lf.value.on('edge:click', ({ data }) => {
      if (!lf.value) return
      const graphData = lf.value.getGraphData() as any
      const edgeData = graphData.edges?.find((e: any) => e.id === data.id)

      if (edgeData) {
        // 合并属性：图数据中的 properties 优先级更高（包含最新保存的属性）
        selectedElement.value = {
          ...data,
          ...edgeData,
          properties: {
            ...(data.properties || {}),
            ...(edgeData.properties || {})
          },
          elementType: 'edge'
        }
      } else {
        // 新创建的边可能还在临时状态，使用事件数据
        selectedElement.value = { ...data, elementType: 'edge' }
      }
    })

    // 连线添加事件
    lf.value.on('edge:add', (args) => {
      let timestamp = XEUtils.toDateString(new Date(), 'yyyyMMddHHmmssSSS')
      lf.value?.changeEdgeId(args.data.id, `edge_${timestamp}`)
    })

    /**
     * 画布空白区域点击事件
     * 取消选中状态
     */
    lf.value.on('blank:click', () => {
      selectedElement.value = null
    })

    // 渲染流程图
    const graphData = state.graphData && (state.graphData.nodes || state.graphData.edges) ? state.graphData : { nodes: [], edges: [] }

    lf.value.render(graphData)

    // 聚焦到画布中心点
    lf.value.focusOn({ coordinate: { x: 300, y: 300 } })
  }

  /**
   * 切换框选功能
   * @param enable - 是否开启框选
   */
  const toggleSelection = (enable: boolean) => {
    if (!lf.value) return
    const selection = (lf.value as any)?.extension?.selectionSelect
    if (!selection) return

    enable ? selection.openSelectionSelect() : selection.closeSelectionSelect()
  }

  /**
   * 预览流程图数据
   */
  const previewGraph = () => {
    if (!lf.value) return
    preview.graphData = lf.value.getGraphData() as any
    preview.visible = true
  }

  /**
   * 对话框关闭时的回调
   * 清空选中状态
   */
  const handleDialogClose = () => {
    selectedElement.value = null
  }

  /**
   * 取消编辑，关闭对话框
   */
  const handleCancel = () => {
    selectedElement.value = null
    state.visible = false
  }

  /**
   * 保存流程
   * 获取当前画布数据并提交到后端
   */
  const handleSave = async () => {
    if (!lf.value || !currentFlow.value) return

    // 获取当前画布的图数据
    const graph = lf.value.getGraphData()

    state.saving = true
    try {
      await saveFlowDesign({
        id: currentFlow.value.id,
        flowJson: JSON.stringify(graph)
      })
      ElMessage.success('流程设计已保存')

      // 关闭对话框并清理状态
      selectedElement.value = null
      state.visible = false

      // 通知父组件刷新列表
      emit('saved')
    } finally {
      state.saving = false
    }
  }

  // 暴露给父组件的方法
  defineExpose({
    openDialog
  })
</script>

<style scoped lang="scss">
  // 隐藏对话框默认头部
  .flow-designer-dialog :deep(.el-dialog__header) {
    display: none;
  }

  // 对话框底部样式
  .flow-designer-dialog :deep(.el-dialog__footer) {
    display: flex;
    flex-direction: column;
    align-items: stretch;
    padding: 15px 20px;
    gap: 12px;
  }

  // 框选开关按钮容器
  .designer-switch {
    position: absolute;
    top: 10px;
    left: 20px;
    z-index: 2;
    background-color: rgba(255, 255, 255, 0.9);
    padding: 6px 12px;
    border-radius: 6px;
  }

  // 画布容器
  .canvas-wrapper {
    width: 100%;
    height: 100%;
  }

  // 底部操作栏容器
  .foot-wrapper {
    display: flex;
    justify-content: flex-end;
    gap: 10px;
    align-items: center;

    // 底部操作按钮容器
    .footer-actions {
      display: flex;
      justify-content: flex-end;
    }
  }

  :deep(.preview-data-dialog) {
    .el-dialog__body {
      max-height: calc(100vh - 160px) !important;
    }
  }
</style>
