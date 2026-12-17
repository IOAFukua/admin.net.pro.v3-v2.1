<template>
	<div class="panel-control">
		<el-button-group>
			<el-button type="default" icon="ele-ZoomIn" @click="$_zoomIn">放大</el-button>
			<el-button type="default" icon="ele-ZoomOut" @click="$_zoomOut">缩小</el-button>
			<el-button type="default" icon="ele-FullScreen" @click="$_zoomReset">大小适应</el-button>
			<el-button type="default" icon="ele-RefreshLeft" @click="$_translateRest">定位还原</el-button>
			<el-button type="default" icon="ele-Refresh" @click="$_reset">还原(大小&定位)</el-button>
			<el-button type="default" icon="ele-DArrowLeft" @click="$_undo" :disabled="state.undoDisable">上一步(ctrl+z)</el-button>
			<el-button type="default" icon="ele-DArrowRight" @click="$_redo" :disabled="state.redoDisable">下一步(ctrl+y)</el-button>
			<el-button type="default" icon="ele-Download" @click="$_download">下载图片</el-button>
			<el-button type="default" icon="ele-View" @click="$_catData">查看数据</el-button>
			<el-button type="default" icon="ele-Picture" @click="$_showMiniMap">查看缩略图</el-button>
		</el-button-group>
	</div>
</template>

<script setup lang="ts">
import { reactive } from 'vue';

var props = defineProps({
	lf: Object,
});
const emit = defineEmits(['catData']);

const state = reactive({
	undoDisable: true,
	redoDisable: true,
});

const $_zoomIn = () => {
	props.lf?.zoom(true);
};

const $_zoomOut = () => {
	props.lf?.zoom(false);
};

const $_zoomReset = () => {
	props.lf?.resetZoom();
};

const $_translateRest = () => {
	props.lf?.resetTranslate();
};

const $_reset = () => {
	props.lf?.resetZoom();
	props.lf?.resetTranslate();
};

const $_undo = () => {
	props.lf?.undo();
};

const $_redo = () => {
	props.lf?.redo();
};

const $_download = () => {
	props.lf?.getSnapshot();
};

const $_catData = () => {
	emit('catData');
};

const $_showMiniMap = () => {
	props.lf?.extension.miniMap.show(props.lf.graphModel.width - 210, 70);
};
</script>

<style lang="scss" scoped>
.panel-control {
	position: absolute;
	top: 30px;
	right: 50px;
	z-index: 2;
}
</style>
