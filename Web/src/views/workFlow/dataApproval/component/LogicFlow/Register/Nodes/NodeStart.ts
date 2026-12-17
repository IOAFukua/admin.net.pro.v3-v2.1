import { CircleNode, CircleNodeModel, h } from '@logicflow/core';

/**
 * 自定义开始节点 - 视图层
 * 负责节点的视觉呈现，绿色圆圈内显示白色播放/开始图标（三角形）
 * 与结束节点的方框图标形成呼应：三角形→开始，方框→结束
 */
class StartNode extends CircleNode {
	/**
	 * 获取开始图标SVG元素
	 * 在圆圈中心显示白色三角形（播放图标），表示开始/启动
	 * 与结束节点的方框图标形成视觉对应关系
	 */
	getIconShape() {
		const { model } = this.props;
		const { x, y, r } = model;

		// 图标大小：节点直径40px，图标24x24px（占比60%）
		// 与结束节点图标尺寸保持一致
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
			h('path', {
				// 向右的三角形（播放图标），表示"开始/启动"
				// 路径解析：M9 6L19 12L9 18Z → 从(9,6)开始，画到(19,12)，再到(9,18)，闭合
				d: 'M9 6L19 12L9 18Z',
				fill: '#ffffff', // 白色填充，与绿色背景形成对比
				stroke: 'none', // 无边框，纯色填充
			})
		);
	}

	/**
	 * 获取节点整体形状
	 * 组合圆形背景和开始图标
	 */
	getShape() {
		const { model } = this.props;
		const { x, y, r } = model;
		const { fill, stroke, strokeWidth } = model.getNodeStyle();

		return h('g', {}, [
			// 1. 圆形背景
			h('circle', { cx: x, cy: y, r, fill, stroke, strokeWidth }),
			// 2. 开始图标（三角形）
			this.getIconShape(),
		]);
	}
}

/**
 * 自定义开始节点 - 数据模型层
 * 管理节点的数据、尺寸、样式、连接规则等
 */
class StartModel extends CircleNodeModel {
	/**
	 * 初始化节点数据
	 * 设置节点文本和尺寸
	 */
	initNodeData(data) {
		// 设置节点下方文本（LogicFlow 默认文本位置）
		data.text = {
			value: (data.text && data.text.value) || '开始', // 默认文本为'开始'
			x: data.x,
			y: data.y + 35, // 文本显示在节点下方35px处
			dragable: false, // 文本不可拖拽
			editable: true, // 文本可编辑
		};

		super.initNodeData(data);

		// 节点尺寸：直径40px，半径20px
		// 与结束节点尺寸保持一致
		this.r = 20;
	}

	/**
	 * 获取节点样式
	 * 定义绿色主题的开始节点样式
	 */
	getNodeStyle() {
		const style = super.getNodeStyle();

		style.fill = '#12a182'; // 墨绿色填充（代表开始/启动）
		style.stroke = '#12a182'; // 边框与填充同色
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
	 * 获取连接目标规则
	 * 定义节点可以作为连线的起点，但不能作为终点
	 */
	getConnectedTargetRules() {
		const rules = super.getConnectedTargetRules();

		// 添加规则：起始节点不能作为连线的终点
		const notAsTarget = {
			message: '开始节点不能作为连线的终点', // 违反规则时的提示信息
			validate: () => false, // 始终返回false，禁止作为终点
		};

		rules.push(notAsTarget);

		return rules;
	}
}

// 导出节点配置（供 LogicFlow 注册使用）
export default {
	type: 'start-node', // 节点类型标识符
	view: StartNode, // 视图层组件
	model: StartModel, // 数据层模型
};
