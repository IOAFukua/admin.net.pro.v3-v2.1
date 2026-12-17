<template>
	<div class="document-card-container">
		<div v-loading="loading" class="card-grid">
			<div
				v-for="document in documents"
				:key="document.id"
				class="document-card"
				:class="{
					selected: selectedDocuments.includes(document.id),
					checked: selectedDocuments.includes(document.id),
				}"
				@click="handleCardClick(document)"
				@contextmenu.prevent="handleContextMenu(document, $event)"
			>
				<div class="card-checkbox">
					<el-checkbox :model-value="selectedDocuments.includes(document.id)" @change="handleCheckboxChange(document, $event)" @click.stop />
				</div>
				<div class="card-thumbnail">
					<el-image v-if="document.thumbnail" :src="document.thumbnail" fit="cover" :lazy="true" class="thumbnail-image" />
					<FileIcons v-else :name="document.name" :width="60" :height="60" />
					<!-- <img v-else :src="getFileIcon(document)" class="file-icon-large" alt="" /> -->
				</div>
				<div class="card-info">
					<div class="card-name" :title="document.name">{{ document.name }}</div>
					<div class="card-meta">
						<span>{{ document.sizeInfo }}</span>
						<span>{{ formatDate(document.createTime) }}</span>
					</div>
				</div>
				<div class="card-actions" @click.stop>
					<el-button circle size="small" @click="$emit('preview', document)">
						<el-icon><ele-View /></el-icon>
					</el-button>
					<el-button circle size="small" @click="$emit('download', document)">
						<el-icon><ele-Download /></el-icon>
					</el-button>
					<el-button circle size="small" @click="$emit('share', document)">
						<el-icon><ele-Share /></el-icon>
					</el-button>
				</div>
			</div>
		</div>
		<el-empty v-if="!loading && documents.length === 0" description="暂无文档" />
	</div>
</template>

<script lang="ts" setup>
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
}>();

// 双击预览
const handleCardClick = (document: any) => {
	emit('preview', document);
};

const handleCheckboxChange = (document: any, checked: boolean) => {
	const currentIds = [...(props.selectedDocuments || [])];
	if (checked) {
		if (!currentIds.includes(document.id)) {
			currentIds.push(document.id);
		}
	} else {
		const index = currentIds.indexOf(document.id);
		if (index > -1) {
			currentIds.splice(index, 1);
		}
	}
	emit('select', currentIds);
};

const handleContextMenu = (document: any, event: MouseEvent) => {
	// TODO: 显示右键菜单
};

const formatDate = (date: string | Date) => {
	if (!date) return '';
	const d = new Date(date);
	return d.toLocaleDateString('zh-CN');
};
</script>

<style lang="scss" scoped>
.document-card-container {
	height: 100%;
	overflow-y: auto;

	.card-grid {
		display: grid;
		grid-template-columns: repeat(auto-fill, minmax(180px, 1fr));
		gap: 20px;
		padding: 10px;
	}

	.document-card {
		position: relative;
		border: 1px solid var(--el-border-color);
		border-radius: 8px;
		padding: 10px;
		cursor: pointer;
		transition: all 0.3s;
		background: var(--el-bg-color);

		&:hover {
			border-color: var(--el-color-primary);
			box-shadow: 0 2px 12px rgba(0, 0, 0, 0.1);

			.card-actions {
				opacity: 1;
			}
		}

		&.selected {
			border-color: var(--el-color-primary);
			background: var(--el-color-primary-light-9);
		}

		.card-checkbox {
			position: absolute;
			top: 5px;
			left: 5px;
			z-index: 10;
			opacity: 0;
			transition: opacity 0.2s;

			:deep(.el-checkbox) {
				--el-checkbox-input-width: 16px;
				--el-checkbox-input-height: 16px;
			}
		}

		&:hover .card-checkbox,
		&.checked .card-checkbox {
			opacity: 1;
		}

		.card-thumbnail {
			width: 100%;
			height: 120px;
			display: flex;
			align-items: center;
			justify-content: center;
			margin-bottom: 10px;
			background: var(--el-fill-color-light);
			border-radius: 4px;

			.thumbnail-image {
				width: 100%;
				height: 100%;
			}

			// .file-icon-large {
			// 	width: 60px;
			// 	height: 60px;
			// 	object-fit: contain;
			// }
		}

		.card-info {
			.card-name {
				font-size: 14px;
				font-weight: 500;
				margin-bottom: 5px;
				overflow: hidden;
				text-overflow: ellipsis;
				white-space: nowrap;
			}

			.card-meta {
				font-size: 12px;
				color: var(--el-text-color-secondary);
				display: flex;
				justify-content: space-between;
			}
		}

		.card-actions {
			position: absolute;
			top: 5px;
			right: 5px;
			opacity: 0;
			transition: opacity 0.3s;
			display: flex;
			gap: 5px;
		}
	}
}
</style>
