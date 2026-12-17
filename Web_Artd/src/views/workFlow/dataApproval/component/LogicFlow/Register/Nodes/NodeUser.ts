import { RectNode, RectNodeModel, h } from '@logicflow/core'

/**
 * 自定义审批节点 - 视图层
 * 负责节点的视觉呈现，包括背景、标题栏、图标、节点ID等
 * 根据审批模式显示不同颜色：
 * - 单人审批：主题蓝色
 * - 会签：黄色/橙色
 * - 或签：绿色
 */
class UserNode extends RectNode {
  /**
   * 根据审批模式获取标题栏颜色
   * @param {string} approvalMode - 审批模式
   * @returns {string} 颜色值
   */
  getHeaderColor(approvalMode) {
    const colorMap = {
      single: '#576A95', // 单人 - 蓝色
      and: '#FF943E', // 会签 - 橙色/黄色
      or: '#1ba784' // 或签 - 绿色
    }
    return colorMap[approvalMode] || 'var(--el-color-primary-light-1)'
  }

  /**
   * 根据审批模式获取边框颜色（比主题色淡一点）
   * @param {string} approvalMode - 审批模式
   * @returns {string} 边框颜色值
   */
  getBorderColor(approvalMode) {
    const colorMap = {
      single: 'rgba(87, 106, 149, 0.4)', // 单人 - 淡蓝色边框
      and: 'rgba(255, 148, 62, 0.4)', // 会签 - 淡橙色边框
      or: 'rgba(27, 167, 132, 0.4)' // 或签 - 淡绿色边框
    }
    return colorMap[approvalMode] || '#e0e0e0'
  }

  /**
   * 获取图标SVG元素
   * 在标题栏左侧显示用户/审批图标
   */
  getIconShape() {
    const { model } = this.props
    const { width, height, x, y, properties } = model

    // 获取审批模式，用于确定图标颜色
    const approvalMode = properties?.approvalMode || 'single'
    const iconColor = this.getIconColor(approvalMode)

    // 图标尺寸（像素）
    const iconSize = 20

    // 图标位置：标题栏最左边，距离左边缘 10px
    const iconX = x - width / 2 + 5

    // 图标垂直居中于标题栏（标题栏高度30px）
    const iconY = y - height / 2 + (30 - iconSize) / 2

    // 返回用户图标（SVG path）
    return h(
      'svg',
      {
        x: iconX,
        y: iconY,
        width: iconSize,
        height: iconSize,
        viewBox: '0 0 24 24'
      },
      h('path', {
        fill: '#ffffff',
        d: 'M12 12c2.21 0 4-1.79 4-4s-1.79-4-4-4-4 1.79-4 4 1.79 4 4 4zm0 2c-2.67 0-8 1.34-8 4v2h16v-2c0-2.66-5.33-4-8-4z'
      })
    )
  }

  /**
   * 根据审批模式获取图标颜色
   * @param {string} approvalMode - 审批模式
   * @returns {string} 颜色值
   */
  getIconColor(approvalMode) {
    const colorMap = {
      single: '#576A95', // 单人 - 蓝色
      and: '#FF943E', // 会签 - 橙色/黄色
      or: '#15BC83' // 或签 - 绿色
    }
    return colorMap[approvalMode] || 'var(--el-color-primary-light-1)'
  }

  /**
   * 获取节点ID显示区域（固定显示，不对外暴露修改）
   * 在节点内容区域顶部显示节点ID
   */
  getNodeIdShape() {
    const { model } = this.props
    const { width, height, x, y, id } = model

    // 计算节点内容区域的位置
    const contentStartX = x - width / 2 + 10 // 左对齐，距离左边缘10px
    const contentStartY = y - height / 2 + 40 // 标题栏下方10px（标题栏高30px）

    // 返回节点ID显示组（左对齐，固定显示）
    return h('g', {}, [
      h(
        'text',
        {
          x: contentStartX,
          y: contentStartY + 5,
          fill: '#909399',
          'font-size': '10px',
          'text-anchor': 'start',
          'font-family': 'monospace'
        },
        `ID: ${id.substring(0, 32)}${id.length > 32 ? '...' : ''}`
      )
    ])
  }

  /**
   * 格式化审批模式显示文本
   * @param {string} mode - 审批模式
   * @returns {string} 格式化后的文本
   */
  formatApprovalMode(mode) {
    const modeMap = {
      single: '单人审批',
      and: '会签(全部同意)',
      or: '或签(任意同意)'
    }
    return modeMap[mode] || '单人审批'
  }

  /**
   * 格式化审批人类型显示文本
   * @param {string} type - 审批人类型
   * @returns {string} 格式化后的文本
   */
  formatApproverType(type) {
    const typeMap = {
      user: '指定成员',
      role: '指定角色',
      dept: '指定部门',
      orgparent: '上级部门审批'
    }
    return typeMap[type] || '指定角色'
  }

  /**
   * 获取业务内容显示区域（由审批配置动态生成）
   * 显示格式：审批人类型 | 审批范围名称
   */
  getBusinessContentShape() {
    const { model } = this.props
    const { width, height, x, y, properties } = model

    // 获取审批配置
    const approverType = properties?.approverType || 'role'
    // 使用 approverScopeName，如果没有则显示 "-"
    const approverScopeName = properties?.approverScopeName || ''

    // 格式化显示文本
    const typeText = this.formatApproverType(approverType)
    // 名称空就显示 "-"
    const scopeText = approverScopeName || '未配置'

    // 组合显示文本
    const businessContent = `${typeText} | ${scopeText}`

    // 计算节点内容区域的位置
    const contentStartX = x - width / 2 + 10 // 左对齐，距离左边缘10px
    const contentStartY = y - height / 2 + 40 // 标题栏下方10px（标题栏高30px）

    // 返回业务内容显示组
    return h('g', {}, [
      h(
        'text',
        {
          x: contentStartX,
          y: contentStartY + 25,
          fill: '#303133',
          'font-size': '11px',
          'font-weight': '500',
          'text-anchor': 'start'
        },
        `${businessContent.substring(0, 20)}${businessContent.length > 20 ? '...' : ''}`
      )
    ])
  }

  /**
   * 获取抄送标识（右边中间）
   * 仅在配置了抄送时显示
   */
  getCcBadgeShape() {
    const { model } = this.props
    const { width, height, x, y, properties } = model

    // 检查是否有抄送配置
    const hasCc = !!(properties?.ccType && properties?.ccScope)
    if (!hasCc) return null

    // 标识位置：右侧垂直中间
    const circleRadius = 11 // 圆圈半径
    const circleCenterX = x + width / 2 - circleRadius - 3 // 圆圈中心X坐标，距离右边边缘留出边距
    const circleCenterY = y + 26 // 节点的中心Y坐标

    // 返回带圆圈的抄标识
    return h('g', {}, [
      // 圆圈背景（淡绿色填充）
      h('circle', {
        cx: circleCenterX,
        cy: circleCenterY,
        r: circleRadius,
        fill: 'rgba(18, 161, 130, 0.2)', // 稍微深一点的淡绿色
        stroke: '#12a182',
        'stroke-width': '0.5',
        opacity: '0.6'
      }),
      // 抄字
      h(
        'text',
        {
          x: circleCenterX,
          y: circleCenterY + 4, // 调整垂直偏移使文字视觉居中
          fill: '#12a182',
          'font-size': '12px',
          'font-weight': 'bold',
          'text-anchor': 'middle',
          'font-family': 'monospace',
          opacity: '0.7'
        },
        '抄'
      )
    ])
  }

  /**
   * 获取节点整体形状
   */
  getShape() {
    const { model } = this.props
    const { width, height, x, y, properties } = model

    // 获取审批模式，确定颜色
    const approvalMode = properties?.approvalMode || 'single'
    const headerColor = this.getHeaderColor(approvalMode)
    const borderColor = this.getBorderColor(approvalMode)

    // 使用 getHeaderColor 获取主题色，然后转换为 rgba 格式用于阴影
    const getShadowColor = (color) => {
      // 将十六进制颜色转换为 rgba
      const hex = color.replace('#', '')
      const r = parseInt(hex.substring(0, 2), 16)
      const g = parseInt(hex.substring(2, 4), 16)
      const b = parseInt(hex.substring(4, 6), 16)
      return `rgba(${r}, ${g}, ${b}, 0.12)`
    }

    const shadowColor = getShadowColor(headerColor)

    const position = {
      x: x - width / 2,
      y: y - height / 2
    }

    const style = model.getNodeStyle()
    const titleHeight = 30

    // 收集所有要渲染的元素
    const elements = [
      // 0. 阴影效果（与主题色保持一致，向下偏移3px，模糊6px）
      h('rect', {
        x: position.x,
        y: position.y + 3,
        width: width,
        height: height,
        rx: 6,
        fill: shadowColor,
        stroke: 'none'
      }),

      // 1. 主体矩形（白色背景，灰色边框）
      h('rect', { ...style, ...position, width, height, rx: 6, stroke: borderColor, strokeWidth: 0.6 }),

      // 2. 标题栏背景（根据审批模式动态改变颜色）
      h('rect', {
        x: position.x,
        y: position.y,
        width: width,
        height: titleHeight,
        fill: headerColor,
        rx: 6
      }),

      // 3. 覆盖顶部圆角下方的直角部分（保持颜色一致）
      h('rect', {
        x: position.x,
        y: position.y + 4,
        width: width,
        height: titleHeight - 4,
        fill: headerColor
      }),

      // 4. 标题文字（根据模式不同，可能会有不同文字）
      h(
        'text',
        {
          x: position.x + 28,
          y: position.y + titleHeight / 2 + 5,
          fill: '#ffffff',
          'font-size': '12px',
          'font-weight': 'bold',
          'text-anchor': 'start'
        },
        this.getTitleText(approvalMode)
      ),

      // 5. 图标元素
      this.getIconShape(),

      // 6. 节点ID显示区域
      this.getNodeIdShape(),

      // 7. 业务内容显示区域（动态显示审批配置）
      this.getBusinessContentShape()
    ]

    // 8. 如果有抄送配置，添加抄送标识
    const ccBadge = this.getCcBadgeShape()
    if (ccBadge) {
      elements.push(ccBadge)
    }

    return h('g', {}, elements)
  }

  /**
   * 根据审批模式获取标题文字
   * @param {string} approvalMode - 审批模式
   * @returns {string} 标题文字
   */
  getTitleText(approvalMode) {
    const titleMap = {
      single: '单人审批',
      and: '会签(全部同意)',
      or: '或签(任意同意)'
    }
    return titleMap[approvalMode] || '流程审批'
  }
}

/**
 * 自定义审批节点 - 数据模型层
 * 管理节点的数据、尺寸、样式等
 */
class UserNodeModel extends RectNodeModel {
  /**
   * 构造函数
   */
  constructor(data, graphModel) {
    // 从 properties 中获取节点内容，默认为'审批节点'
    const nodeName = (data.properties && data.properties.name) || '审批节点'

    // 设置节点下方文本（LogicFlow 默认文本位置）
    data.text = {
      value: nodeName,
      x: data.x,
      y: data.y + 60
    }

    super(data, graphModel)
  }

  /**
   * 初始化节点数据
   */
  initNodeData(data) {
    super.initNodeData(data)

    // 节点尺寸配置（宽度加宽以显示更多内容）
    this.width = 220 // 宽度增加到220px，显示完整的审批配置
    this.height = 80
    this.radius = 6

    // 初始化 properties
    if (!this.properties) {
      this.properties = {}
    }

    // 设置默认审批配置
    if (!this.properties.approvalMode) {
      this.properties.approvalMode = 'single'
    }
    if (!this.properties.approverType) {
      this.properties.approverType = 'role'
    }
    if (!this.properties.approverScope) {
      this.properties.approverScope = ''
    }
    if (!this.properties.approverScopeName) {
      this.properties.approverScopeName = ''
    }
  }

  /**
   * 获取节点样式
   */
  getNodeStyle() {
    const style = super.getNodeStyle()
    style.fill = '#ffffff'
    style.stroke = '#e0e0e0'
    style.strokeWidth = 1
    return style
  }

  /**
   * 自定义锚点样式
   */
  getAnchorStyle() {
    const style = super.getAnchorStyle()
    style.hover.r = 8
    style.hover.fill = 'rgb(24, 125, 255)'
    style.hover.stroke = 'rgb(24, 125, 255)'
    return style
  }

  /**
   * 更新节点显示内容（根据审批配置自动生成）
   * 当审批配置发生变化时，调用此方法更新节点显示
   */
  updateBusinessContent() {
    if (!this.graphModel || !this.id) return

    // 触发节点重新渲染
    this.graphModel.eventCenter.emit('node:properties:change', {
      id: this.id,
      properties: this.properties
    })

    // 更新节点数据
    this.graphModel.updateNode(this.id, {
      properties: this.properties
    })
  }

  /**
   * 设置审批模式
   * @param {string} mode - 审批模式: single, and, or
   */
  setApprovalMode(mode) {
    this.properties.approvalMode = mode
    this.updateBusinessContent()
  }

  /**
   * 设置审批人类型
   * @param {string} type - 审批人类型: user, role, dept, orgparent
   */
  setApproverType(type) {
    this.properties.approverType = type
    this.updateBusinessContent()
  }

  /**
   * 设置审批范围
   * @param {string} scope - 审批范围字符串
   */
  setApproverScope(scope) {
    this.properties.approverScope = scope
    this.updateBusinessContent()
  }

  /**
   * 设置审批范围名称
   * @param {string} scopeName - 审批范围名称字符串
   */
  setApproverScopeName(scopeName) {
    this.properties.approverScopeName = scopeName
    this.updateBusinessContent()
  }

  /**
   * 设置抄送类型
   * @param {string} type - 抄送类型: user, role, dept
   */
  setCcType(type) {
    this.properties.ccType = type
    this.updateBusinessContent()
  }

  /**
   * 设置抄送范围
   * @param {string} scope - 抄送范围字符串
   */
  setCcScope(scope) {
    this.properties.ccScope = scope
    this.updateBusinessContent()
  }

  /**
   * 批量设置审批配置
   * @param {Object} config - 审批配置对象
   */
  setApprovalConfig(config) {
    let hasChange = false

    if (config.approvalMode !== undefined && this.properties.approvalMode !== config.approvalMode) {
      this.properties.approvalMode = config.approvalMode
      hasChange = true
    }
    if (config.approverType !== undefined && this.properties.approverType !== config.approverType) {
      this.properties.approverType = config.approverType
      hasChange = true
    }
    if (config.approverScope !== undefined && this.properties.approverScope !== config.approverScope) {
      this.properties.approverScope = config.approverScope
      hasChange = true
    }
    if (config.approverScopeName !== undefined && this.properties.approverScopeName !== config.approverScopeName) {
      this.properties.approverScopeName = config.approverScopeName
      hasChange = true
    }
    if (config.ccType !== undefined && this.properties.ccType !== config.ccType) {
      this.properties.ccType = config.ccType
      hasChange = true
    }
    if (config.ccScope !== undefined && this.properties.ccScope !== config.ccScope) {
      this.properties.ccScope = config.ccScope
      hasChange = true
    }

    if (hasChange) {
      this.updateBusinessContent()
    }
  }

  /**
   * 获取审批配置
   * @returns {Object} 审批配置对象
   */
  getApprovalConfig() {
    return {
      approvalMode: this.properties?.approvalMode || 'single',
      approverType: this.properties?.approverType || 'role',
      approverScope: this.properties?.approverScope || '',
      approverScopeName: this.properties?.approverScopeName || '',
      ccType: this.properties?.ccType,
      ccScope: this.properties?.ccScope
    }
  }
}

// 导出节点配置
export default {
  type: 'user-node',
  view: UserNode,
  model: UserNodeModel
}
