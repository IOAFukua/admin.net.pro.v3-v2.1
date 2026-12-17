import { PolygonNode, PolygonNodeModel, h } from '@logicflow/core';

/**
 * 网关节点视图组件
 * 显示为菱形形状，内部包含问号图标
 */
class GatewayNode extends PolygonNode {
	/**
	 * 获取内部问号图标
	 * @returns {Object} 虚拟DOM节点
	 */
	getIconShape() {
		const { model } = this.props;
		const size = Number(model.properties?.boundSize ?? 80);

		return h(
			'text',
			{
				x: size / 2, // 水平居中
				y: size / 2 + 6, // 垂直居中并微调
				fill: '#fcb70a', // 黄色填充
				fontSize: 30, // 字体大小
				textAnchor: 'middle', // 水平居中
				dominantBaseline: 'middle', // 垂直居中
				fontWeight: 700, // 粗体
				pointerEvents: 'none', // 允许点击穿透
				fontFamily: 'Arial, sans-serif',
			},
			'?' // 问号内容
		);
	}

	/**
	 * 获取节点整体形状
	 * @returns {Object} 虚拟DOM节点
	 */
	getShape() {
		const { model } = this.props;
		const { x = 0, y = 0, points = [] } = model;
		const size = Number(model.properties?.boundSize ?? 80);
		const style = model.getNodeStyle();

		// 将点阵转换为路径字符串
		const pathPoints = points.map((point) => point.join(',')).join(' ');

		// 计算变换矩阵，将菱形移动到正确位置
		const transform = `matrix(1 0 0 1 ${x - size / 2} ${y - size / 2})`;

		return h('g', { transform }, [
			// 菱形背景
			h('polygon', {
				points: pathPoints,
				fill: style.fill,
				stroke: style.stroke,
				strokeWidth: style.strokeWidth,
			}),
			// 问号图标
			this.getIconShape(),
		]);
	}
}

/**
 * 网关节点数据模型
 * 定义节点的数据结构、初始化逻辑和样式
 */
class GatewayNodeModel extends PolygonNodeModel {
	/**
	 * 初始化节点数据
	 * @param {Object} data 节点初始化数据
	 */
	initNodeData(data) {
		super.initNodeData(data);

		// 确保坐标有默认值
		const x = this.x ?? data.x ?? 0;
		const y = this.y ?? data.y ?? 0;

		// 设置节点文本（显示在菱形下方）
		this.text = {
			value: data.text?.value || '条件',
			x: x,
			y: y + 60,
			draggable: false, // 文本不可拖动
			editable: false, // 文本不可编辑
		};

		// 统一节点大小：70x70
		const size = 70;
		const half = size / 2;

		// 存储节点大小供视图使用
		if (!this.properties) {
			this.properties = {};
		}
		this.properties.boundSize = size;

		// 定义菱形的四个顶点坐标
		// 顺序：上 -> 右 -> 下 -> 左
		this.points = [
			[half, 0], // 上顶点
			[size, half], // 右顶点
			[half, size], // 下顶点
			[0, half], // 左顶点
		];
	}

	/**
	 * 获取节点样式配置
	 * @returns {Object} 样式对象
	 */
	getNodeStyle() {
		const style = super.getNodeStyle();
		style.fill = '#f9f4dc'; // 浅黄色填充
		style.stroke = '#fcb70a'; // 深黄色边框
		style.strokeWidth = 1; // 边框粗细
		return style;
	}

	/**
	 * 获取节点选中时的轮廓样式
	 * @returns {Object} 轮廓样式对象
	 */
	getOutlineStyle() {
		const style = super.getOutlineStyle();
		style.stroke = '#f5d19a'; // 橙色轮廓表示选中状态
		return style;
	}
}

// 导出节点配置
export default {
	type: 'gateway-node', // 节点类型标识
	view: GatewayNode, // 视图组件
	model: GatewayNodeModel, // 数据模型
};
