<template>
	<div class="panel-control">
		<el-button-group>
			<el-button type="default" icon="ele-ZoomIn" @click="$_zoomIn">放大</el-button>
			<el-button type="default" icon="ele-ZoomOut" @click="$_zoomOut">缩小</el-button>
			<el-button type="default" icon="ele-FullScreen" @click="$_zoomReset">大小适应</el-button>
			<el-button type="default" icon="ele-RefreshLeft" @click="$_translateRest">定位还原</el-button>
			<el-button type="default" icon="ele-Refresh" @click="$_reset">还原(大小&定位)</el-button>
			<el-button type="default" icon="ele-DArrowLeft" @click="$_undo" :disabled="state.undoDisable">撤销(ctrl+z)</el-button>
			<el-button type="default" icon="ele-DArrowRight" @click="$_redo" :disabled="state.redoDisable">恢复(ctrl+y)</el-button>
			<el-button type="default" icon="ele-Download" @click="$_download">下载图片</el-button>
			<el-button type="default" icon="ele-View" @click="$_catData">查看数据</el-button>
			<el-button type="default" icon="ele-Picture" @click="$_showMiniMap">查看缩略图</el-button>
		</el-button-group>
	</div>
</template>

<script setup lang="ts">
import { reactive, ref, watch, onBeforeUnmount } from 'vue';

var props = defineProps({
	lf: Object,
});
const emit = defineEmits(['catData']);

const state = reactive({
	undoDisable: true,
	redoDisable: true,
});

/** 同步 history 状态到按钮禁用态 */
const syncHistoryState = () => {
	const lf = props.lf;
	if (!lf?.history) return;
	state.undoDisable = !lf.history.undoAble();
	state.redoDisable = !lf.history.redoAble();
};

// 当 lf 实例就绪后绑定 history:change 事件
let stopWatch: ReturnType<typeof watch> | undefined;
stopWatch = watch(
	() => props.lf,
	(lf) => {
		if (!lf) return;
		lf.on('history:change', syncHistoryState);
		syncHistoryState(); // 立即同步一次
		stopWatch?.();
	},
	{ immediate: true }
);

onBeforeUnmount(() => {
	props.lf?.off('history:change', syncHistoryState);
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

const miniMapVisible = ref(false);

const $_showMiniMap = () => {
	const miniMap = props.lf?.extension.miniMap;
	if (!miniMap) return;
	if (miniMapVisible.value) {
		miniMap.hide();
		miniMapVisible.value = false;
	} else {
		miniMap.show(props.lf?.graphModel.width - 210, 70);
		miniMapVisible.value = true;
	}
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
