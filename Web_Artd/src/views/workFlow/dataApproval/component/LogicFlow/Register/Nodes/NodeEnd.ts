import { CircleNode, CircleNodeModel, h } from '@logicflow/core';

/**
 * 自定义结束节点 - 视图层
 * 负责节点的视觉呈现，红色圆圈内显示白色方框（停止/结束标志）
 */
class EndNode extends CircleNode {
	/**
	 * 获取结束图标SVG元素
	 * 在圆圈中心显示白色方框，表示结束/停止
	 */
	getIconShape() {
		const { model } = this.props;
		const { x, y, r } = model;

		// 图标大
		const iconSize = 30;
		const iconX = x - iconSize / 2;
		const iconY = y - iconSize / 2;

		return h(
			'svg',
			{
				x: iconX,
				y: iconY,
				width: iconSize,
				height: iconSize,
				viewBox: '0 0 24 24', // 标准24x24视图框
			},
			h('rect', {
				x: 7, // 从x=7开始（左右边距各7px，宽度10px）
				y: 7, // 从y=7开始（上下边距各7px，高度10px）
				width: 10, // 宽度10px（原12px偏大，改为10px更协调）
				height: 10, // 高度10px
				rx: 2, // 圆角半径2px（原1.5稍小，改为2更圆润）
				fill: '#ffffff', // 白色填充，与红色背景形成对比
			})
		);
	}

	/**
	 * 获取节点整体形状
	 * 组合圆形背景和结束图标
	 */
	getShape() {
		const { model } = this.props;
		const { x, y, r } = model;
		const { fill, stroke, strokeWidth } = model.getNodeStyle();

		return h('g', {}, [
			// 1. 圆形背景
			h('circle', { cx: x, cy: y, r, fill, stroke, strokeWidth }),
			// 2. 结束图标（方框）
			this.getIconShape(),
		]);
	}
}

/**
 * 自定义结束节点 - 数据模型层
 * 管理节点的数据、尺寸、样式、连接规则等
 */
class EndNodeModel extends CircleNodeModel {
	/**
	 * 初始化节点数据
	 * 设置节点文本和尺寸
	 */
	initNodeData(data) {
		// 设置节点下方文本（LogicFlow 默认文本位置）
		data.text = {
			value: (data.text && data.text.value) || '结束', // 默认文本为'结束'
			x: data.x,
			y: data.y + 35, // 文本显示在节点下方35px处
			dragable: false, // 文本不可拖拽
			editable: true, // 文本可编辑
		};

		super.initNodeData(data);

		// 节点尺寸：直径40px，半径20px
		this.r = 20;
	}

	/**
	 * 获取节点样式
	 * 定义红色主题的结束节点样式
	 */
	getNodeStyle() {
		const style = super.getNodeStyle();

		style.fill = '#f56c6c'; // 红色填充（Element Plus 危险色）
		style.stroke = '#f56c6c'; // 边框与填充同色
		style.strokeWidth = 2; // 边框宽度2px

		return style;
	}

	/**
	 * 自定义锚点样式
	 * 定义节点连接点的交互样式
	 */
	getAnchorStyle() {
		const style = super.getAnchorStyle();

		// 鼠标悬浮时的样式
		style.hover.r = 8; // 悬浮时半径增大到8px
		style.hover.fill = 'rgb(24, 125, 255)'; // 蓝色填充
		style.hover.stroke = 'rgb(24, 125, 255)'; // 蓝色边框

		return style;
	}

	/**
	 * 自定义节点轮廓样式
	 * 节点被选中时的外框样式
	 */
	getOutlineStyle() {
		const style = super.getOutlineStyle();

		style.stroke = '#88f'; // 浅蓝色外框（选中时显示）

		return style;
	}

	/**
	 * 获取连接源规则
	 * 定义节点可以作为连线的终点，但不能作为起点
	 */
	getConnectedSourceRules() {
		const rules = super.getConnectedSourceRules();

		// 添加规则：结束节点不能作为连线的起点
		const notAsSource = {
			message: '结束节点不能作为连线的起点', // 违反规则时的提示信息
			validate: () => false, // 始终返回false，禁止作为起点
		};

		rules.push(notAsSource);

		return rules;
	}
}

// 导出节点配置（供 LogicFlow 注册使用）
export default {
	type: 'end-node', // 节点类型标识符
	view: EndNode, // 视图层组件
	model: EndNodeModel, // 数据层模型
};
