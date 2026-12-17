<template>
	<div class="flow-node-panel">
		<div class="panel-title">
			<el-icon color="var(--el-color-primary)"><ele-Grid /></el-icon>
			<span>节点库</span>
		</div>
		<div class="panel-group" v-for="group in nodeGroups" :key="group.name">
			<div class="group-title">{{ group.name }}</div>
			<div class="node-list">
				<div v-for="item in group.items" :key="item.type" class="node-item" @mousedown.stop.prevent="(e) => startDrag(e, item.type)" :title="item.desc">
					<div class="node-icon-wrapper" :class="item.type">
						<component :is="item.icon" class="node-icon-svg" />
					</div>
					<div class="node-label">{{ item.label }}</div>
				</div>
			</div>
		</div>
	</div>
</template>

<script setup lang="ts">
import { h } from 'vue';

const props = defineProps<{
	lf: any;
}>();

// 开始节点图标
const StartIcon = () => {
	return h(
		'svg',
		{
			viewBox: '0 0 24 24',
			width: '20',
			height: '20',
			fill: 'currentColor',
		},
		[
			h('circle', {
				cx: '12',
				cy: '12',
				r: '10',
				fill: '#12a182',
				stroke: '#12a182',
			}),
			h('path', {
				d: 'M9 6L19 12L9 18Z',
				fill: '#ffffff', // 白色填充，与绿色背景形成对比
				stroke: 'none', // 无边框，纯色填充
			}),
		]
	);
};

// 结束节点图标
const EndIcon = () => {
	return h(
		'svg',
		{
			viewBox: '0 0 24 24',
			width: '20',
			height: '20',
			fill: 'currentColor',
		},
		[
			h('circle', {
				cx: '12',
				cy: '12',
				r: '10',
				fill: '#f56c6c',
				stroke: '#f56c6c',
			}),
			h('rect', {
				x: '7',
				y: '7',
				width: '10',
				height: '10',
				rx: '1',
				fill: '#fff',
			}),
		]
	);
};

// 审批节点图标
const UserIcon = () => {
	return h(
		'svg',
		{
			viewBox: '0 0 24 24',
			width: '20',
			height: '20',
			fill: 'currentColor',
		},
		[
			h('path', {
				d: 'M12 12c2.21 0 4-1.79 4-4s-1.79-4-4-4-4 1.79-4 4 1.79 4 4 4zm0 2c-2.67 0-8 1.34-8 4v2h16v-2c0-2.66-5.33-4-8-4z',
				fill: 'var(--el-color-primary-light-1)',
			}),
		]
	);
};

// 任务节点图标
const TaskIcon = () => {
	return h(
		'svg',
		{
			viewBox: '0 0 24 24',
			width: '20',
			height: '20',
			fill: 'currentColor',
		},
		[
			h('rect', {
				x: '4',
				y: '6',
				width: '16',
				height: '12',
				rx: '2',
				fill: '#e6a23c',
			}),
			h('path', {
				d: 'M8 10h8M8 14h6',
				stroke: '#fff',
				'stroke-width': '1.5',
				'stroke-linecap': 'round',
			}),
		]
	);
};

// 条件网关图标
const GatewayIcon = () => {
	return h(
		'svg',
		{
			viewBox: '0 0 24 24',
			width: '20',
			height: '20',
			fill: 'currentColor',
		},
		[
			h('polygon', {
				points: '12,2 22,12 12,22 2,12',
				fill: '#fcb70a',
			}),
			h(
				'text',
				{
					x: '12',
					y: '16',
					'text-anchor': 'middle',
					'font-size': '12',
					'font-weight': 'bold',
					fill: '#fff',
				},
				'?'
			),
		]
	);
};

// 并行网关图标
const ParallelIcon = () => {
	return h(
		'svg',
		{
			viewBox: '0 0 24 24',
			width: '20',
			height: '20',
			fill: 'currentColor',
		},
		[
			h('polygon', {
				points: '12,2 22,12 12,22 2,12',
				fill: '#12a182',
			}),
			h('rect', {
				x: '10',
				y: '6',
				width: '4',
				height: '12',
				fill: '#fff',
			}),
			h('rect', {
				x: '6',
				y: '10',
				width: '12',
				height: '4',
				fill: '#fff',
			}),
		]
	);
};

const nodeGroups = [
	{
		name: '基础',
		items: [
			{ label: '开始', type: 'start-node', desc: '流程开始节点', icon: StartIcon },
			{ label: '结束', type: 'end-node', desc: '流程结束节点', icon: EndIcon },
		],
	},
	{
		name: '审批节点',
		items: [{ label: '审批节点', type: 'user-node', desc: '人工审批节点（支持多种审批模式）', icon: UserIcon }],
	},
	{
		name: '控制节点',
		items: [
			{ label: '条件网关', type: 'gateway-node', desc: '根据条件分支流转', icon: GatewayIcon },
			{ label: '并行网关', type: 'parallel-node', desc: '同时执行多个分支', icon: ParallelIcon },
		],
	},
];

const startDrag = (e: MouseEvent, type: string) => {
	e.stopPropagation();
	e.preventDefault();
	if (!props.lf) return;
	props.lf.dnd.startDrag({
		type,
	});
};
</script>

<style scoped lang="scss">
.flow-node-panel {
	position: absolute;
	top: 100px;
	left: 30px;
	width: 180px;
	max-height: calc(100% - 120px);
	overflow-y: auto;
	padding: 16px;
	background: #fff;
	border-radius: 8px;
	box-shadow: 0 2px 12px rgba(0, 0, 0, 0.08);
	border: 1px solid #ebeef5;
	z-index: 10;
	display: flex;
	flex-direction: column;
	gap: 12px;

	&::-webkit-scrollbar {
		width: 6px;
	}

	&::-webkit-scrollbar-track {
		background: #f5f5f5;
		border-radius: 3px;
	}

	&::-webkit-scrollbar-thumb {
		background: #c0c4cc;
		border-radius: 3px;

		&:hover {
			background: #a8abb2;
		}
	}
}

.panel-title {
	font-weight: 600;
	font-size: 15px;
	color: #303133;
	display: flex;
	align-items: center;
	gap: 6px;
	padding-bottom: 8px;
	border-bottom: 2px solid #f0f0f0;
	margin-bottom: 4px;
}

.panel-group {
	border-top: 1px solid #f0f0f0;
	padding-top: 10px;
}

.panel-group:first-of-type {
	border-top: none;
	padding-top: 0;
}

.group-title {
	font-size: 12px;
	color: #909399;
	margin-bottom: 8px;
	font-weight: 500;
	letter-spacing: 0.5px;
}

.node-list {
	display: flex;
	flex-direction: column;
	gap: 8px;
}

.node-item {
	display: flex;
	align-items: center;
	gap: 10px;
	padding: 10px 12px;
	border: 1px solid #ebeef5;
	border-radius: 6px;
	cursor: grab;
	transition: all 0.25s cubic-bezier(0.4, 0, 0.2, 1);
	background: #fff;

	&:hover {
		border-color: #409eff;
		background: linear-gradient(135deg, #f5f9ff 0%, #ecf5ff 100%);
		transform: translateY(-1px);
		box-shadow: 0 2px 8px rgba(64, 158, 255, 0.15);
	}

	&:active {
		cursor: grabbing;
		transform: translateY(0);
	}
}

.node-icon-wrapper {
	width: 32px;
	height: 32px;
	border-radius: 6px;
	display: flex;
	align-items: center;
	justify-content: center;
	flex-shrink: 0;
	background: #f5f7fa;
	transition: all 0.25s;

	.node-icon-svg {
		width: 20px;
		height: 20px;
	}
}

// 开始节点
.node-icon-wrapper.start-node {
	background: #f0f9ff;
	border: 1px solid #12a182;

	.node-icon-svg {
		color: #12a182;
	}
}

// 结束节点
.node-icon-wrapper.end-node {
	background: #fef0f0;
	border: 1px solid #f56c6c;

	.node-icon-svg {
		color: #f56c6c;
	}
}

// 审批节点 - 统一使用蓝色系，体现审批类节点共性
.node-icon-wrapper.user-node {
	background: linear-gradient(135deg, #ecf5ff 0%, var(--el-color-primary-light-9) 100%);
	border: 1px solid var(--el-color-primary-light-1);
	position: relative;

	// &::after {
	// 	content: '';
	// 	position: absolute;
	// 	top: -2px;
	// 	right: -2px;
	// 	width: 8px;
	// 	height: 8px;
	// 	background: #409eff;
	// 	border-radius: 50%;
	// 	border: 2px solid #fff;
	// }

	// .node-icon-svg {
	// 	color: #409eff;
	// }
}

// 任务节点 - 与审批节点使用相同的视觉特征（蓝色系），但用橙色区分
.node-icon-wrapper.task-node {
	background: linear-gradient(135deg, #fdf6ec 0%, #faecd8 100%);
	border: 1px solid #e6a23c;
	position: relative;

	&::after {
		content: '';
		position: absolute;
		top: -2px;
		right: -2px;
		width: 8px;
		height: 8px;
		background: #e6a23c;
		border-radius: 50%;
		border: 2px solid #fff;
	}

	.node-icon-svg {
		color: #e6a23c;
	}
}

// 条件网关
.node-icon-wrapper.gateway-node {
	background: linear-gradient(135deg, #f4f4f5 0%, #f9f4dc 100%);
	border: 1px solid #fcb70a;

	.node-icon-svg {
		color: #fcb70a;
	}
}

// 并行网关
.node-icon-wrapper.parallel-node {
	background: linear-gradient(135deg, #f0f9ff 0%, #e1f3d8 100%);
	border: 1px solid #12a182;

	.node-icon-svg {
		color: #12a182;
	}
}

.node-label {
	font-size: 13px;
	color: #303133;
	font-weight: 500;
	flex: 1;
}
</style>
