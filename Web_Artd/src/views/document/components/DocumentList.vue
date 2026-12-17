<template>
	<div class="document-list" ref="tableContainerRef">
		<el-table :data="documents" :loading="loading" @selection-change="handleSelectionChange" style="width: 100%" row-key="id" class="document-table" :height="tableHeight">
			<el-table-column type="selection" width="50" />
			<el-table-column type="index" label="序号" width="60" align="center" />
			<el-table-column label="缩略图" width="100" align="center">
				<template #default="{ row }">
					<div class="thumbnail-wrapper" @click="handleThumbnailClick(row)">
						<el-image v-if="row.thumbnail" :src="row.thumbnail" class="thumbnail-image" fit="contain" lazy :preview-src-list="row.thumbnail ? [row.thumbnail] : []" :preview-teleported="true" />
						<FileIcons v-else :name="row.name" :width="30" :height="30" />
						<!-- <img v-else :src="getFileIcon(row)" class="thumbnail-icon" alt="" loading="lazy" /> -->
					</div>
				</template>
			</el-table-column>
			<el-table-column prop="name" label="名称" sortable :sort-method="sortName">
				<template #default="{ row }">
					<span class="file-name" @click="$emit('preview', row)">{{ row.name }}</span>
				</template>
			</el-table-column>
			<el-table-column prop="documentNo" label="编号" />

			<el-table-column prop="sizeInfo" label="大小" width="100" sortable :sort-method="sortSize" />
			<el-table-column prop="categoryName" label="分类" width="120">
				<template #default="{ row }">
					<el-tag v-if="row.categoryName" :color="row.categoryColor || '#409EFF'" effect="dark" size="small">
						{{ row.categoryName }}
					</el-tag>
					<span v-else style="color: #909399">未分类</span>
				</template>
			</el-table-column>
			<el-table-column prop="tags" label="标签" sortable :sort-method="sortTags">
				<template #default="{ row }">
					<div class="tag-list">
						<el-tag v-for="tag in row.tags" :key="tag.id" :color="tag.color || '#409EFF'" effect="dark" size="small" style="margin-right: 5px; margin-bottom: 2px">
							{{ tag.name }}
						</el-tag>
						<span v-if="!row.tags || row.tags.length === 0" style="color: #909399; font-size: 12px">无标签</span>
					</div>
				</template>
			</el-table-column>
			<el-table-column prop="sort" label="排序码" width="100" sortable />
			<el-table-column prop="createUserName" label="创建人" width="100" />
			<el-table-column prop="createTime" label="创建时间" width="180">
				<template #default="{ row }">
					{{ formatDate(row.createTime) }}
				</template>
			</el-table-column>
			<el-table-column label="操作" width="150" fixed="right">
				<template #default="{ row }">
					<div class="action-buttons">
						<el-button link type="primary" size="small" @click="$emit('preview', row)" title="预览">
							<el-icon><ele-View /></el-icon>
						</el-button>
						<el-button link type="primary" size="small" @click="$emit('edit', row)" title="编辑">
							<el-icon><ele-Edit /></el-icon>
						</el-button>
						<el-dropdown trigger="click" @command="(cmd: string | number) => handleCommand(cmd, row)">
							<el-button link type="primary" size="small" title="更多">
								更多
								<el-icon class="el-icon--right"><ele-ArrowDown /></el-icon>
							</el-button>
							<template #dropdown>
								<el-dropdown-menu>
									<el-dropdown-item command="download">
										<el-icon><ele-Download /></el-icon>
										<span>下载</span>
									</el-dropdown-item>
									<el-dropdown-item command="share" divided>
										<el-icon><ele-Share /></el-icon>
										<span>分享</span>
									</el-dropdown-item>
									<el-dropdown-item command="permission">
										<el-icon><ele-Lock /></el-icon>
										<span>权限</span>
									</el-dropdown-item>
									<el-dropdown-item command="delete" divided>
										<el-icon><ele-Delete /></el-icon>
										<span style="color: var(--el-color-danger)">删除</span>
									</el-dropdown-item>
								</el-dropdown-menu>
							</template>
						</el-dropdown>
					</div>
				</template>
			</el-table-column>
		</el-table>
	</div>
</template>

<script lang="ts" setup>
import { ref, computed, onMounted, onUnmounted, nextTick } from 'vue';
import FileIconsModule from 'file-icons-vue';
const FileIcons = FileIconsModule.default || FileIconsModule;

const props = defineProps<{
	documents: any[];
	loading: boolean;
	selectedDocuments: number[];
}>();

const emit = defineEmits<{
	select: [ids: number[]];
	preview: [document: any];
	download: [document: any];
	delete: [document: any];
	share: [document: any];
	permission: [document: any];
	edit: [document: any];
	rename: [document: any];
}>();

// 排序方法
const sortName = (a: any, b: any) => {
	const nameA = a.name || '';
	const nameB = b.name || '';
	return nameA.localeCompare(nameB, 'zh-CN', { numeric: true });
};

const sortSize = (a: any, b: any) => {
	const getSizeBytes = (row: any) => {
		if (row.sizeBytes !== undefined && row.sizeBytes !== null) return Number(row.sizeBytes);
		if (row.size !== undefined && typeof row.size === 'number') return row.size;

		// 解析 sizeInfo 字符串 (例如 "1.5 MB")
		const str = row.sizeInfo || '';
		if (!str) return 0;

		// 移除逗号，统一格式
		const normalized = str.replace(/,/g, '').trim();
		const units = ['B', 'KB', 'MB', 'GB', 'TB', 'PB'];

		// 匹配数字和单位
		const match = normalized.match(/^([\d.]+)\s*([a-zA-Z]*)$/);
		if (match) {
			const num = parseFloat(match[1]);
			let unit = match[2] ? match[2].toUpperCase() : '';

			// 处理无单位情况，默认视为B
			if (!unit) return num;

			const index = units.indexOf(unit);
			return index !== -1 ? num * Math.pow(1024, index) : num;
		}
		return 0;
	};

	return getSizeBytes(a) - getSizeBytes(b);
};

const sortTags = (a: any, b: any) => {
	const tagA = a.tags && a.tags.length > 0 ? a.tags[0].name : '';
	const tagB = b.tags && b.tags.length > 0 ? b.tags[0].name : '';
	return tagA.localeCompare(tagB, 'zh-CN');
};

const tableContainerRef = ref<HTMLElement>();
const containerHeight = ref(0);
let resizeObserver: ResizeObserver | null = null;

// 计算表格高度
const tableHeight = computed(() => {
	return containerHeight.value > 0 ? containerHeight.value : undefined;
});

// 更新容器高度
const updateHeight = () => {
	nextTick(() => {
		if (tableContainerRef.value) {
			containerHeight.value = tableContainerRef.value.clientHeight;
		}
	});
};

// 监听窗口大小变化
const handleResize = () => {
	updateHeight();
};

onMounted(() => {
	window.addEventListener('resize', handleResize);
	// 等待 DOM 渲染完成后初始化
	nextTick(() => {
		updateHeight();
		// 使用 ResizeObserver 监听容器大小变化
		if (tableContainerRef.value) {
			resizeObserver = new ResizeObserver(() => {
				updateHeight();
			});
			resizeObserver.observe(tableContainerRef.value);
		}
	});
});

onUnmounted(() => {
	window.removeEventListener('resize', handleResize);
	if (resizeObserver) {
		resizeObserver.disconnect();
		resizeObserver = null;
	}
});

const handleSelectionChange = (selection: any[]) => {
	emit(
		'select',
		selection.map((item) => item.id)
	);
};

const handleCommand = (command: string | number, row: any) => {
	switch (command) {
		case 'download':
			emit('download', row);
			break;
		case 'share':
			emit('share', row);
			break;
		case 'permission':
			emit('permission', row);
			break;
		case 'delete':
			emit('delete', row);
			break;
	}
};

const formatDate = (date: string | Date) => {
	if (!date) return '';
	const d = new Date(date);
	return d.toLocaleString('zh-CN');
};

// 处理缩略图点击
const handleThumbnailClick = (row: any) => {
	// 如果有缩略图，el-image 会自动处理预览
	// 如果没有缩略图，点击图标时预览文档
	if (!row.thumbnail) {
		emit('preview', row);
	}
};
</script>

<style lang="scss" scoped>
.document-list {
	height: 100%;
	width: 100%;

	:deep(.document-table) {
		// 调整复选框大小（只调整大小，让Element Plus自动处理对勾样式）
		.el-table__header-wrapper,
		.el-table__body-wrapper {
			.el-checkbox {
				--el-checkbox-input-width: 16px;
				--el-checkbox-input-height: 16px;
			}
		}

		// 增加表格行高以容纳更大的缩略图
		.el-table__body {
			td {
				padding: 12px 0;
			}
		}
	}

	.thumbnail-wrapper {
		display: flex;
		align-items: center;
		justify-content: center;
		cursor: pointer;
		transition: transform 0.2s;

		&:hover {
			transform: scale(1.05);
		}
	}

	.thumbnail-image {
		width: 30px;
		height: 30px;
		object-fit: contain;
	}

	// .thumbnail-icon {
	// 	width: 64px;
	// 	height: 64px;
	// 	object-fit: contain;
	// }

	.file-name {
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
		cursor: pointer;
		transition: color 0.2s;

		&:hover {
			color: var(--el-color-primary);
			text-decoration: underline;
		}
	}

	.tag-list {
		display: flex;
		flex-wrap: wrap;
		align-items: center;
		gap: 0;
	}

	.action-buttons {
		display: flex;
		align-items: center;

		> * {
			&:not(:last-child) {
				margin-right: 8px;
			}
		}
	}
}
</style>
