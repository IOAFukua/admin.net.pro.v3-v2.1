import { PolygonNode, PolygonNodeModel, h } from '@logicflow/core';

/**
 * 并行节点视图组件
 * 显示为菱形形状，内部包含十字形（+）图标表示并行网关
 */
class ParallelNode extends PolygonNode {
	/**
	 * 获取内部十字形图标（并行网关标识）
	 * @returns {Object} 虚拟DOM节点
	 */
	getIconShape() {
		const { model } = this.props;
		const size = Number(model.properties?.boundSize ?? 80);

		return h('g', {}, [
			// 水平横线
			h('rect', {
				x: size / 2 - 12, // 水平居中，宽度24，所以从-12开始
				y: size / 2 - 2, // 垂直居中微调
				width: 24,
				height: 4,
				fill: '#12a182', // 主题绿色
				pointerEvents: 'none', // 点击穿透
				rx: 2, // 圆角
			}),
			// 垂直竖线
			h('rect', {
				x: size / 2 - 2, // 水平居中微调
				y: size / 2 - 12, // 垂直居中，高度24，所以从-12开始
				width: 4,
				height: 24,
				fill: '#12a182',
				pointerEvents: 'none',
				rx: 2,
			}),
		]);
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
			// 十字形图标
			this.getIconShape(),
		]);
	}
}

/**
 * 并行节点数据模型
 * 定义并行网关节点的数据结构、初始化逻辑和样式
 * 并行网关用于流程中的并发执行分支
 */
class ParallelNodeModel extends PolygonNodeModel {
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
			value: data.text?.value || '并行', // 默认文本为"并行"
			x: x,
			y: y + 60, // 位于菱形下方60像素处
			draggable: false, // 文本不可独立拖动
			editable: false, // 文本不可编辑（如需编辑可改为true）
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
		style.fill = '#f0f9ff'; // 浅蓝色填充（区分于普通网关的灰色）
		style.stroke = '#12a182'; // 绿色边框（与图标颜色呼应）
		style.strokeWidth = 1; // 边框粗细
		return style;
	}

	/**
	 * 获取节点选中时的轮廓样式
	 * @returns {Object} 轮廓样式对象
	 */
	getOutlineStyle() {
		const style = super.getOutlineStyle();
		style.stroke = '#8cc5ff'; // 浅蓝色轮廓表示选中状态
		return style;
	}
}

// 导出节点配置
export default {
	type: 'parallel-node', // 节点类型标识（用于注册和使用）
	view: ParallelNode, // 视图组件
	model: ParallelNodeModel, // 数据模型
};
