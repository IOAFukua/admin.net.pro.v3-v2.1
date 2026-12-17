import { BezierEdge, BezierEdgeModel } from '@logicflow/core';

/**
 * 自定义贝塞尔曲线边视图组件
 * 用于 SQL 节点之间的连线
 * 支持基于锚点的精确连接
 */
class CustomEdge extends BezierEdge {
	// 无需额外重写，使用父类的渲染逻辑即可
	// 如需自定义边的视觉效果，可在此重写相应方法
}

/**
 * 自定义贝塞尔曲线边数据模型
 * 扩展功能：
 * - 保存锚点连接信息
 * - 支持基于锚点位置的路径更新
 * - 自定义边的样式
 */
class CustomEdgeModel extends BezierEdgeModel {
	/**
	 * 获取边的样式配置
	 * @returns {Object} 样式对象
	 */
	getEdgeStyle() {
		const style = super.getEdgeStyle();

		// SVG 样式属性配置
		style.strokeWidth = 1; // 线条宽度 1px
		style.stroke = '#ababac'; // 线条颜色（浅灰色）

		// 可选：添加更多样式配置
		// style.strokeDasharray = '5, 5';  // 虚线样式
		// style.opacity = 0.8;              // 透明度

		return style;
	}

	/**
	 * 获取边的数据（重写父类方法）
	 * 在保存数据时带上锚点信息，确保数据完整性
	 * @returns {Object} 边数据对象
	 */
	getData() {
		const data = super.getData();

		// 添加锚点ID到保存的数据中
		// 这样在重新加载流程图时，边能正确连接到指定的锚点
		data.sourceAnchorId = this.sourceAnchorId; // 起点锚点ID
		data.targetAnchorId = this.targetAnchorId; // 终点锚点ID

		return data;
	}

	/**
	 * 基于锚点位置更新边的路径
	 * 当节点大小变化、位置移动或锚点改变时，需要重新计算边的连接点
	 *
	 * 使用场景：
	 * 1. SQL 节点动态添加/删除字段时，锚点位置发生变化
	 * 2. 节点移动后，需要更新连接线
	 * 3. 节点大小调整后，需要重新计算连接点
	 */
	updatePathByAnchor() {
		const { graphModel } = this;

		// 1. 获取起点节点和对应的锚点
		const sourceNodeModel = graphModel.getNodeModelById(this.sourceNodeId);
		if (!sourceNodeModel) {
			console.warn(`[CustomEdge] 找不到起点节点: ${this.sourceNodeId}`);
			return;
		}

		const sourceAnchor = sourceNodeModel.getDefaultAnchor().find((anchor) => anchor.id === this.sourceAnchorId);

		if (!sourceAnchor) {
			console.warn(`[CustomEdge] 找不到起点锚点: ${this.sourceAnchorId}`);
			return;
		}

		// 2. 获取终点节点和对应的锚点
		const targetNodeModel = graphModel.getNodeModelById(this.targetNodeId);
		if (!targetNodeModel) {
			console.warn(`[CustomEdge] 找不到终点节点: ${this.targetNodeId}`);
			return;
		}

		const targetAnchor = targetNodeModel.getDefaultAnchor().find((anchor) => anchor.id === this.targetAnchorId);

		if (!targetAnchor) {
			console.warn(`[CustomEdge] 找不到终点锚点: ${this.targetAnchorId}`);
			return;
		}

		// 3. 更新边的起点位置
		const startPoint = {
			x: sourceAnchor.x,
			y: sourceAnchor.y,
		};
		this.updateStartPoint(startPoint);

		// 4. 更新边的终点位置
		const endPoint = {
			x: targetAnchor.x,
			y: targetAnchor.y,
		};
		this.updateEndPoint(endPoint);

		// 5. 清空自定义的控制点列表
		// 将 pointsList 设置为空数组，让贝塞尔曲线自动计算控制点
		// 这样可以生成平滑的曲线路径
		this.pointsList = [];

		// 6. 重新初始化边的路径点
		// initPoints 方法会根据起点、终点和类型自动计算路径
		this.initPoints();
	}

	/**
	 * 初始化边模型（可选）
	 * @param {Object} data - 边数据
	 */
	initNodeData(data) {
		super.initNodeData(data);

		// 确保锚点ID属性被正确初始化
		// 从保存的数据中恢复锚点连接信息
		this.sourceAnchorId = data.sourceAnchorId || '';
		this.targetAnchorId = data.targetAnchorId || '';
	}
}

// 导出边配置
export default {
	type: 'edge-sql', // 边类型标识（与 SQL 节点配套使用）
	view: CustomEdge, // 视图组件
	model: CustomEdgeModel, // 数据模型
};
