<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue';
import { useAppMenu } from '/@/composables/useAppMenu';

// 定义事件
const emit = defineEmits(['close']);

// 定义 props
const props = defineProps({
  fileUrl: {
    type: String,
    default: '',
  },
  fileName: {
    type: String,
    default: 'document.pdf',
  },
});

// PDF 查看器状态
const pdfUrl = ref(props.fileUrl);
const pdfName = ref(props.fileName);
const pdfLoaded = ref(false);
const pdfError = ref(false);

// 页面控制
const currentPage = ref(1);
const totalPages = ref(0);
const zoom = ref(1);

// 应用菜单
const menus = [
  {
    id: 'pdfviewer',
    label: 'PDF 查看器',
    items: [{ label: '关于 PDF 查看器', shortcut: '' }, { type: 'separator' }, { label: '退出', shortcut: '⌘Q' }],
  },
  {
    id: 'view',
    label: '视图',
    items: [
      { label: '第一页', shortcut: '' },
      { label: '上一页', shortcut: '←' },
      { label: '下一页', shortcut: '→' },
      { label: '最后一页', shortcut: '' },
      { type: 'separator' },
      { label: '缩小', shortcut: '⌘-' },
      { label: '放大', shortcut: '⌘+' },
      { label: '重置缩放', shortcut: '⌘0' },
    ],
  },
];

useAppMenu(menus);

// 显示 PDF 查看器
function show(url: string, name: string = 'document.pdf') {
  pdfUrl.value = url;
  pdfName.value = name;
  pdfLoaded.value = false;
  pdfError.value = false;
  currentPage.value = 1;
  totalPages.value = 0;
  zoom.value = 1;
}

// 隐藏 PDF 查看器
function close() {
  emit('close');
}

// PDF 加载完成
function onPdfLoad() {
  pdfLoaded.value = true;
  pdfError.value = false;
  // 模拟总页数
  totalPages.value = 10;
}

// PDF 加载失败
function onPdfError() {
  pdfLoaded.value = false;
  pdfError.value = true;
}

// 页面控制
function goToFirstPage() {
  currentPage.value = 1;
}

function goToPreviousPage() {
  if (currentPage.value > 1) {
    currentPage.value--;
  }
}

function goToNextPage() {
  if (currentPage.value < totalPages.value) {
    currentPage.value++;
  }
}

function goToLastPage() {
  currentPage.value = totalPages.value;
}

// 缩放控制
function zoomIn() {
  zoom.value = Math.min(zoom.value + 0.1, 3);
}

function zoomOut() {
  zoom.value = Math.max(zoom.value - 0.1, 0.5);
}

function resetZoom() {
  zoom.value = 1;
}

// 键盘事件处理
function handleKeydown(e: KeyboardEvent) {
  switch (e.key) {
    case 'Escape':
      close();
      break;
    case 'ArrowLeft':
      goToPreviousPage();
      break;
    case 'ArrowRight':
      goToNextPage();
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
  }
}

onMounted(() => {
  window.addEventListener('keydown', handleKeydown);
});

onUnmounted(() => {
  window.removeEventListener('keydown', handleKeydown);
});
</script>

<template>
  <div class="pdf-viewer">
    <!-- 工具栏 -->
    <div class="viewer-toolbar">
      <!-- 页面控制 -->
      <div class="toolbar-group">
        <button class="toolbar-button" @click="goToFirstPage" :disabled="currentPage === 1" title="第一页">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <path
              d="M12 12L4 8L12 4"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
            />
            <path d="M4 8H12" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
          </svg>
        </button>
        <button class="toolbar-button" @click="goToPreviousPage" :disabled="currentPage === 1" title="上一页">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <path
              d="M10 12L4 8L10 4"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
            />
          </svg>
        </button>
        <div class="page-info">
          <input type="number" v-model.number="currentPage" :min="1" :max="totalPages" class="page-input" />
          <span class="page-separator">/</span>
          <span class="page-total">{{ totalPages }}</span>
        </div>
        <button class="toolbar-button" @click="goToNextPage" :disabled="currentPage === totalPages" title="下一页">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <path
              d="M6 12L12 8L6 4"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
            />
          </svg>
        </button>
        <button class="toolbar-button" @click="goToLastPage" :disabled="currentPage === totalPages" title="最后一页">
          <svg width="16" height="16" viewBox="0 0 16 16" fill="none">
            <path
              d="M4 12L12 8L4 4"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
            />
            <path d="M12 8H4" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
          </svg>
        </button>
      </div>

      <!-- 缩放控制 -->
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
        <div class="zoom-info">{{ Math.round(zoom * 100) }}%</div>
      </div>
    </div>

    <!-- PDF 显示区域 -->
    <div class="viewer-content">
      <!-- 加载状态 -->
      <div v-if="!pdfLoaded && !pdfError" class="loading-state">
        <div class="loading-spinner"></div>
        <p>加载中...</p>
      </div>

      <!-- 错误状态 -->
      <div v-if="pdfError" class="error-state">
        <svg width="64" height="64" viewBox="0 0 64 64" fill="none">
          <circle cx="32" cy="32" r="24" fill="#ff5f56" />
          <path d="M20 20l24 24M44 20L20 44" stroke="white" stroke-width="4" stroke-linecap="round" />
        </svg>
        <p>无法加载 PDF 文件</p>
      </div>

      <!-- PDF 内容 -->
      <div v-if="pdfLoaded" class="pdf-content" :style="{ transform: `scale(${zoom})` }">
        <!-- 模拟 PDF 页面 -->
        <div class="pdf-page">
          <div class="pdf-page-header">
            <span>{{ pdfName }}</span>
            <span>第 {{ currentPage }} 页，共 {{ totalPages }} 页</span>
          </div>
          <div class="pdf-page-content">
            <h1>PDF 文档示例</h1>
            <p>这是一个 PDF 文档的示例页面。在实际应用中，这里会显示真实的 PDF 内容。</p>
            <p>页面 {{ currentPage }} / {{ totalPages }}</p>
            <p>
              Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed do eiusmod tempor incididunt ut labore et
              dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex
              ea commodo consequat.
            </p>
          </div>
          <div class="pdf-page-footer">
            <span>{{ new Date().toLocaleDateString() }}</span>
          </div>
        </div>
      </div>
    </div>

    <!-- 状态栏 -->
    <div class="viewer-statusbar">
      <div class="status-item">
        <span>页面 {{ currentPage }} / {{ totalPages }}</span>
      </div>
      <div class="status-item">
        <span>缩放: {{ Math.round(zoom * 100) }}%</span>
      </div>
      <div class="status-item">
        <span>{{ pdfName }}</span>
      </div>
    </div>
  </div>
</template>

<style scoped>
.pdf-viewer {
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
  align-items: center;
  gap: 8px;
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

.toolbar-button:hover:not(:disabled) {
  background: rgba(255, 255, 255, 0.15);
  color: rgba(255, 255, 255, 1);
}

.toolbar-button:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.page-info {
  display: flex;
  align-items: center;
  gap: 4px;
  color: rgba(255, 255, 255, 0.8);
  font-size: 13px;
}

.page-input {
  width: 40px;
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 4px;
  color: rgba(255, 255, 255, 0.8);
  padding: 2px 4px;
  text-align: center;
  font-size: 13px;
}

.page-input:focus {
  outline: none;
  border-color: rgba(139, 92, 246, 0.5);
}

.zoom-info {
  color: rgba(255, 255, 255, 0.8);
  font-size: 13px;
  min-width: 50px;
  text-align: right;
}

.viewer-content {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  position: relative;
  overflow: auto;
  padding: 24px;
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

.pdf-content {
  transition: transform 0.2s ease;
  transform-origin: center center;
}

.pdf-page {
  width: 800px;
  min-height: 1056px;
  background: white;
  border-radius: 4px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.3);
  padding: 48px;
  color: #333;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, sans-serif;
}

.pdf-page-header {
  display: flex;
  justify-content: space-between;
  font-size: 12px;
  color: #666;
  margin-bottom: 24px;
  padding-bottom: 12px;
  border-bottom: 1px solid #eee;
}

.pdf-page-content {
  flex: 1;
}

.pdf-page-content h1 {
  font-size: 24px;
  margin-bottom: 16px;
  color: #111;
}

.pdf-page-content p {
  margin-bottom: 12px;
  line-height: 1.5;
}

.pdf-page-footer {
  margin-top: 48px;
  padding-top: 12px;
  border-top: 1px solid #eee;
  font-size: 12px;
  color: #666;
  text-align: right;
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
  .pdf-viewer {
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

  .viewer-content {
    padding: 16px;
  }

  .pdf-page {
    width: 100%;
    padding: 24px;
  }

  .viewer-statusbar {
    padding: 6px 12px;
  }

  .status-item {
    font-size: 11px;
  }
}
</style>
