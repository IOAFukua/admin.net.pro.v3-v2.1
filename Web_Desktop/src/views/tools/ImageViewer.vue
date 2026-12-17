<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { useAppMenu } from '/@/composables/useAppMenu';

// 定义事件
const emit = defineEmits(['close']);

// 定义 props
const props = defineProps({
  imageUrl: {
    type: String,
    default: '',
  },
  imageName: {
    type: String,
    default: '',
  },
});

// 图片查看器状态
const imageUrl = ref(props.imageUrl);
const imageName = ref(props.imageName);
const imageLoaded = ref(false);
const imageError = ref(false);

// 图片操作状态
const zoom = ref(1);
const rotation = ref(0);
const isDragging = ref(false);
const dragStart = ref({ x: 0, y: 0 });
const position = ref({ x: 0, y: 0 });

// 应用菜单
const menus = [
  {
    id: 'imageviewer',
    label: '图片查看器',
    items: [{ label: '关于图片查看器', shortcut: '' }, { type: 'separator' }, { label: '退出', shortcut: '⌘Q' }],
  },
  {
    id: 'view',
    label: '视图',
    items: [
      { label: '缩小', shortcut: '⌘-' },
      { label: '放大', shortcut: '⌘+' },
      { label: '重置缩放', shortcut: '⌘0' },
      { type: 'separator' },
      { label: '向左旋转', shortcut: '←' },
      { label: '向右旋转', shortcut: '→' },
    ],
  },
];

useAppMenu(menus);

// 显示图片查看器
function show(url: string, name: string = 'image') {
  imageUrl.value = url;
  imageName.value = name;
  imageLoaded.value = false;
  imageError.value = false;
  zoom.value = 1;
  rotation.value = 0;
  position.value = { x: 0, y: 0 };
}

// 隐藏图片查看器
function close() {
  emit('close');
}

// 图片加载完成
function onImageLoad() {
  imageLoaded.value = true;
  imageError.value = false;
}

// 图片加载失败
function onImageError() {
  imageLoaded.value = false;
  imageError.value = true;
}

// 缩放图片
function zoomIn() {
  zoom.value = Math.min(zoom.value + 0.1, 3);
}

function zoomOut() {
  zoom.value = Math.max(zoom.value - 0.1, 0.1);
}

function resetZoom() {
  zoom.value = 1;
  rotation.value = 0;
  position.value = { x: 0, y: 0 };
}

// 旋转图片
function rotateLeft() {
  rotation.value = (rotation.value - 90) % 360;
}

function rotateRight() {
  rotation.value = (rotation.value + 90) % 360;
}

// 拖动图片
function startDrag(e: MouseEvent) {
  isDragging.value = true;
  dragStart.value = {
    x: e.clientX - position.value.x,
    y: e.clientY - position.value.y,
  };
}

function drag(e: MouseEvent) {
  if (isDragging.value) {
    position.value = {
      x: e.clientX - dragStart.value.x,
      y: e.clientY - dragStart.value.y,
    };
  }
}

function stopDrag() {
  isDragging.value = false;
}

// 键盘事件处理
function handleKeydown(e: KeyboardEvent) {
  switch (e.key) {
    case 'Escape':
      close();
      break;
    case '+':
    case '=':
      zoomIn();
      break;
    case '-':
      zoomOut();
      break;
    case '0':
      resetZoom();
      break;
    case 'ArrowLeft':
      rotateLeft();
      break;
    case 'ArrowRight':
      rotateRight();
      break;
  }
}

onMounted(() => {
  window.addEventListener('keydown', handleKeydown);
});

onUnmounted(() => {
  window.removeEventListener('keydown', handleKeydown);
});

// 图片样式
const imageStyle = computed(() => {
  return {
    transform: `translate(${position.value.x}px, ${position.value.y}px) scale(${zoom.value}) rotate(${rotation.value}deg)`,
    opacity: imageLoaded.value ? 1 : 0,
    transition: imageLoaded.value ? 'transform 0.2s ease' : 'opacity 0.3s ease',
  };
});
</script>

<template>
  <div class="image-viewer">
    <!-- 工具栏 -->
    <div class="viewer-toolbar">
      <div class="toolbar-group">
        <button class="toolbar-button" @click="zoomOut" title="缩小">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <circle cx="8" cy="8" r="6" fill="none" stroke="currentColor" stroke-width="2" />
            <line x1="6" y1="8" x2="10" y2="8" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
          </svg>
        </button>
        <button class="toolbar-button" @click="resetZoom" title="重置缩放">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <circle cx="8" cy="8" r="6" fill="none" stroke="currentColor" stroke-width="2" />
            <line x1="6" y1="6" x2="10" y2="10" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
            <line x1="10" y1="6" x2="6" y2="10" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
          </svg>
        </button>
        <button class="toolbar-button" @click="zoomIn" title="放大">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <circle cx="8" cy="8" r="6" fill="none" stroke="currentColor" stroke-width="2" />
            <line x1="6" y1="8" x2="10" y2="8" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
            <line x1="8" y1="6" x2="8" y2="10" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
          </svg>
        </button>
      </div>

      <div class="toolbar-group">
        <button class="toolbar-button" @click="rotateLeft" title="向左旋转">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <path d="M12 8a4 4 0 1 0-8 0" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
            <path
              d="M8 4v4l3 3"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
            />
          </svg>
        </button>
        <button class="toolbar-button" @click="rotateRight" title="向右旋转">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <path d="M4 8a4 4 0 1 0 8 0" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
            <path
              d="M8 12V8l-3-3"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
            />
          </svg>
        </button>
      </div>
    </div>

    <!-- 图片显示区域 -->
    <div class="viewer-content" @mousedown="startDrag" @mousemove="drag" @mouseup="stopDrag" @mouseleave="stopDrag">
      <!-- 加载状态 -->
      <div v-if="!imageLoaded && !imageError" class="loading-state">
        <div class="loading-spinner"></div>
        <p>加载中...</p>
      </div>

      <!-- 错误状态 -->
      <div v-if="imageError" class="error-state">
        <svg width="64" height="64" viewBox="0 0 64 64" fill="none">
          <circle cx="32" cy="32" r="24" fill="#ff5f56" />
          <path d="M20 20l24 24M44 20L20 44" stroke="white" stroke-width="4" stroke-linecap="round" />
        </svg>
        <p>无法加载图片</p>
      </div>

      <!-- 图片 -->
      <img
        v-if="imageUrl"
        :src="imageUrl"
        :alt="imageName"
        class="viewer-image"
        :style="imageStyle"
        @load="onImageLoad"
        @error="onImageError"
      />
    </div>

    <!-- 状态栏 -->
    <div class="viewer-statusbar">
      <div class="status-item">
        <span>{{ Math.round(zoom * 100) }}%</span>
      </div>
      <div class="status-item">
        <span>{{ rotation }}°</span>
      </div>
      <div class="status-item">
        <span>{{ imageName }}</span>
      </div>
    </div>
  </div>
</template>

<style scoped>
.image-viewer {
  width: 100%;
  height: 100%;
  background: rgba(255, 255, 255, 0.05);
  backdrop-filter: blur(20px) saturate(200%);
  -webkit-backdrop-filter: blur(20px) saturate(200%);
  border-radius: 0;
  box-shadow: none;
  border: none;
  overflow: hidden;
  animation: none;
  display: flex;
  flex-direction: column;
}

.viewer-toolbar {
  display: flex;
  justify-content: space-between;
  padding: 8px 16px;
  background: rgba(255, 255, 255, 0.05);
  border-bottom: 1px solid rgba(255, 255, 255, 0.05);
}

.toolbar-group {
  display: flex;
  gap: 4px;
}

.toolbar-button {
  width: 32px;
  height: 32px;
  border: none;
  border-radius: 6px;
  background: rgba(255, 255, 255, 0.1);
  color: rgba(255, 255, 255, 0.8);
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.2s ease;
}

.toolbar-button:hover {
  background: rgba(255, 255, 255, 0.15);
  color: rgba(255, 255, 255, 1);
}

.viewer-content {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  position: relative;
  overflow: hidden;
  cursor: grab;
}

.viewer-content:active {
  cursor: grabbing;
}

.viewer-image {
  max-width: 100%;
  max-height: 100%;
  object-fit: contain;
  user-select: none;
}

.loading-state,
.error-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 16px;
  color: rgba(255, 255, 255, 0.8);
}

.loading-spinner {
  width: 40px;
  height: 40px;
  border: 3px solid rgba(255, 255, 255, 0.3);
  border-top-color: rgba(255, 255, 255, 0.8);
  border-radius: 50%;
  animation: spin 1s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

.viewer-statusbar {
  display: flex;
  justify-content: space-between;
  padding: 8px 16px;
  background: rgba(255, 255, 255, 0.05);
  border-top: 1px solid rgba(255, 255, 255, 0.05);
}

.status-item {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.6);
}

/* 响应式设计 */
@media (max-width: 768px) {
  .image-viewer {
    width: 95vw;
    height: 95vh;
  }

  .viewer-toolbar {
    padding: 6px 12px;
  }

  .toolbar-button {
    width: 28px;
    height: 28px;
  }

  .viewer-statusbar {
    padding: 6px 12px;
  }

  .status-item {
    font-size: 11px;
  }
}
</style>
