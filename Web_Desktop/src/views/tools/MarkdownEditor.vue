<script setup lang="ts">
import { ref, onMounted, onUnmounted, watch, computed } from 'vue';
import { useAppMenu } from '/@/composables/useAppMenu';

// 定义事件
const emit = defineEmits(['close']);

// 定义 props
const props = defineProps({
  fileName: {
    type: String,
    default: 'untitled.md',
  },
  content: {
    type: String,
    default: '',
  },
});

// MD 编辑器状态
const fileName = ref(props.fileName);
const mdContent = ref(props.content);
const isModified = ref(false);
const isSaved = ref(true);

// 编辑器状态
const fontSize = ref(14);
const lineNumbers = ref(true);
const wordWrap = ref(true);
const darkMode = ref(true);
const viewMode = ref<'edit' | 'preview' | 'split'>('split');

// 应用菜单
const menus = [
  {
    id: 'markdown',
    label: 'Markdown',
    items: [{ label: '关于 Markdown 编辑器', shortcut: '' }, { type: 'separator' }, { label: '退出', shortcut: '⌘Q' }],
  },
  {
    id: 'file',
    label: '文件',
    items: [
      { label: '新建', shortcut: '⌘N' },
      { label: '打开', shortcut: '⌘O' },
      { type: 'separator' },
      { label: '保存', shortcut: '⌘S' },
      { type: 'separator' },
      { label: '关闭', shortcut: '⌘W' },
    ],
  },
  {
    id: 'edit',
    label: '编辑',
    items: [
      { label: '撤销', shortcut: '⌘Z' },
      { label: '重做', shortcut: '⇧⌘Z' },
      { type: 'separator' },
      { label: '剪切', shortcut: '⌘X' },
      { label: '拷贝', shortcut: '⌘C' },
      { label: '粘贴', shortcut: '⌘V' },
      { type: 'separator' },
      { label: '全选', shortcut: '⌘A' },
    ],
  },
  {
    id: 'view',
    label: '视图',
    items: [
      { label: '缩小字体', shortcut: '⌘-' },
      { label: '放大字体', shortcut: '⌘+' },
      { type: 'separator' },
      { label: '显示行号', shortcut: '' },
      { label: '自动换行', shortcut: '' },
      { label: '暗黑模式', shortcut: '' },
      { type: 'separator' },
      { label: '编辑模式', shortcut: '' },
      { label: '预览模式', shortcut: '' },
      { label: '分屏模式', shortcut: '' },
    ],
  },
];

useAppMenu(menus);

// 显示 MD 编辑器
function show(name: string = 'untitled.md', content: string = '') {
  fileName.value = name;
  mdContent.value = content;
  isModified.value = false;
  isSaved.value = true;
}

// 隐藏 MD 编辑器
function close() {
  if (isModified.value) {
    if (confirm('文件已修改，是否保存？')) {
      saveFile();
    }
  }
  emit('close');
}

// 保存文件
function saveFile() {
  // 模拟保存操作
  console.log('Saving file:', fileName.value);
  console.log('Content:', mdContent.value);
  isModified.value = false;
  isSaved.value = true;
  alert('文件已保存');
}

// 新建文件
function newFile() {
  if (isModified.value) {
    if (confirm('文件已修改，是否保存？')) {
      saveFile();
    }
  }
  fileName.value = 'untitled.md';
  mdContent.value =
    '# Markdown 编辑器\n\n这是一个 Markdown 编辑器的示例。\n\n## 特性\n\n- 支持 Markdown 语法\n- 实时预览\n- 暗黑模式\n- 响应式设计\n\n## 用法\n\n在左侧编辑 Markdown 内容，右侧会实时显示预览效果。';
  isModified.value = false;
  isSaved.value = true;
}

// 打开文件
function openFile() {
  // 模拟打开文件操作
  const content = `# 示例 Markdown 文件

Hello, WebOS!

这是一个示例 Markdown 文件，用于测试 Markdown 编辑器的功能。

## 标题级别

### 三级标题

#### 四级标题

## 列表

- 无序列表项 1
- 无序列表项 2
  - 嵌套列表项
  - 嵌套列表项

1. 有序列表项 1
2. 有序列表项 2
   1. 嵌套有序列表项
   2. 嵌套有序列表项

## 格式化

**粗体文本**

*斜体文本*

***粗斜体文本***

## 链接

[WebOS 官网](https://webos.example.com)

## 图片

![WebOS Logo](https://via.placeholder.com/200)

## 代码

\`\`\`javascript
// 示例代码
function hello() {
  console.log('Hello, WebOS!');
}
\`\`\`

## 引用

> 这是一个引用块
> 可以包含多行文本

## 表格

| 姓名 | 年龄 | 职业 |
|------|------|------|
| 张三 | 25 | 工程师 |
| 李四 | 30 | 设计师 |`;
  fileName.value = 'example.md';
  mdContent.value = content;
  isModified.value = false;
  isSaved.value = true;
}

// 字体大小控制
function increaseFontSize() {
  fontSize.value = Math.min(fontSize.value + 1, 24);
}

function decreaseFontSize() {
  fontSize.value = Math.max(fontSize.value - 1, 10);
}

// 切换行号
function toggleLineNumbers() {
  lineNumbers.value = !lineNumbers.value;
}

// 切换自动换行
function toggleWordWrap() {
  wordWrap.value = !wordWrap.value;
}

// 切换暗黑模式
function toggleDarkMode() {
  darkMode.value = !darkMode.value;
}

// 切换视图模式
function setViewMode(mode: 'edit' | 'preview' | 'split') {
  viewMode.value = mode;
}

// 键盘事件处理
function handleKeydown(e: KeyboardEvent) {
  if (e.ctrlKey || e.metaKey) {
    switch (e.key) {
      case 's':
        e.preventDefault();
        saveFile();
        break;
      case 'n':
        e.preventDefault();
        newFile();
        break;
      case 'o':
        e.preventDefault();
        openFile();
        break;
      case 'w':
        e.preventDefault();
        close();
        break;
    }
  } else if (e.key === 'Escape') {
    close();
  }
}

// 计算行数
const lineCount = ref(1);

watch(mdContent, (newContent) => {
  isModified.value = true;
  isSaved.value = false;
  lineCount.value = newContent.split('\n').length;
});

// 生成行号
const lineNumbersArray = ref<number[]>([1]);

watch(lineCount, (newCount) => {
  lineNumbersArray.value = Array.from({ length: newCount }, (_, i) => i + 1);
});

// 简单的 Markdown 解析（实际应用中应使用专业的 Markdown 解析库）
const parsedMd = computed(() => {
  let html = mdContent.value;

  // 标题
  html = html.replace(/^# (.*$)/gim, '<h1>$1</h1>');
  html = html.replace(/^## (.*$)/gim, '<h2>$1</h2>');
  html = html.replace(/^### (.*$)/gim, '<h3>$1</h3>');
  html = html.replace(/^#### (.*$)/gim, '<h4>$1</h4>');

  // 粗体和斜体
  html = html.replace(/\*\*(.*?)\*\*/gim, '<strong>$1</strong>');
  html = html.replace(/\*(.*?)\*/gim, '<em>$1</em>');

  // 链接
  html = html.replace(/\[(.*?)\]\((.*?)\)/gim, '<a href="$2" target="_blank">$1</a>');

  // 图片
  html = html.replace(/!\[(.*?)\]\((.*?)\)/gim, '<img src="$2" alt="$1" style="max-width: 100%;">');

  // 代码块
  html = html.replace(/```([\s\S]*?)```/gim, '<pre><code>$1</code></pre>');

  // 引用
  html = html.replace(/^> (.*$)/gim, '<blockquote>$1</blockquote>');

  // 无序列表
  html = html.replace(/^- (.*$)/gim, '<li>$1</li>');
  html = html.replace(/(<li>.*<\/li>)/s, '<ul>$1</ul>');

  // 有序列表
  html = html.replace(/^\d+\. (.*$)/gim, '<li>$1</li>');
  html = html.replace(/(<li>.*<\/li>)/s, '<ol>$1</ol>');

  // 表格（简单实现）
  html = html.replace(/\|(.*)\|\n\|(.*)\|\n((?:\|.*\|\n)*)/gim, (match, headers, separator, rows) => {
    const headerCells = headers
      .split('|')
      .map((cell: string) => cell.trim())
      .filter(Boolean);
    const rowCells = rows
      .split('\n')
      .map((row: string) =>
        row
          .split('|')
          .map((cell: string) => cell.trim())
          .filter(Boolean)
      )
      .filter((row: string[]) => row.length > 0);

    let tableHtml = '<table><thead><tr>';
    headerCells.forEach((cell: string) => (tableHtml += `<th>${cell}</th>`));
    tableHtml += '</tr></thead><tbody>';
    rowCells.forEach((row: string[]) => {
      tableHtml += '<tr>';
      row.forEach((cell: string) => (tableHtml += `<td>${cell}</td>`));
      tableHtml += '</tr>';
    });
    tableHtml += '</tbody></table>';
    return tableHtml;
  });

  // 换行
  html = html.replace(/\n/g, '<br>');

  return html;
});

onMounted(() => {
  window.addEventListener('keydown', handleKeydown);
});

onUnmounted(() => {
  window.removeEventListener('keydown', handleKeydown);
});
</script>

<template>
  <div class="md-editor" :class="{ 'dark-mode': darkMode }">
    <!-- 编辑区域 -->
    <div class="editor-content">
      <!-- 编辑模式 -->
      <div v-if="viewMode === 'edit'" class="edit-mode">
        <!-- 行号 -->
        <div v-if="lineNumbers" class="line-numbers">
          <div v-for="num in lineNumbersArray" :key="num" class="line-number">
            {{ num }}
          </div>
        </div>

        <!-- 文本编辑区 -->
        <textarea
          v-model="mdContent"
          class="text-area"
          :style="{
            fontSize: `${fontSize}px`,
            wordWrap: wordWrap ? 'break-word' : 'normal',
            resize: 'none',
          }"
          placeholder="在此输入 Markdown 内容..."
        ></textarea>
      </div>

      <!-- 预览模式 -->
      <div v-if="viewMode === 'preview'" class="preview-mode">
        <div class="preview-content" v-html="parsedMd"></div>
      </div>

      <!-- 分屏模式 -->
      <div v-if="viewMode === 'split'" class="split-mode">
        <!-- 编辑区 -->
        <div class="split-edit">
          <!-- 行号 -->
          <div v-if="lineNumbers" class="line-numbers">
            <div v-for="num in lineNumbersArray" :key="num" class="line-number">
              {{ num }}
            </div>
          </div>

          <!-- 文本编辑区 -->
          <textarea
            v-model="mdContent"
            class="text-area"
            :style="{
              fontSize: `${fontSize}px`,
              wordWrap: wordWrap ? 'break-word' : 'normal',
              resize: 'none',
            }"
            placeholder="在此输入 Markdown 内容..."
          ></textarea>
        </div>

        <!-- 分隔线 -->
        <div class="split-resizer"></div>

        <!-- 预览区 -->
        <div class="split-preview">
          <div class="preview-content" v-html="parsedMd"></div>
        </div>
      </div>
    </div>

    <!-- 状态栏 -->
    <div class="editor-statusbar">
      <div class="status-item">
        <span>行 {{ lineCount }}, 列 1</span>
      </div>
      <div class="status-item">
        <span>字体大小: {{ fontSize }}px</span>
      </div>
      <div class="status-item">
        <span>{{ isSaved ? '已保存' : '未保存' }}</span>
      </div>
      <div class="status-item">
        <span>{{ viewMode === 'edit' ? '编辑模式' : viewMode === 'preview' ? '预览模式' : '分屏模式' }}</span>
      </div>
    </div>
  </div>
</template>

<style scoped>
.md-editor {
  width: 100%;
  height: 100%;
  background: white;
  border-radius: 0;
  box-shadow: none;
  border: none;
  overflow: hidden;
  animation: none;
  display: flex;
  flex-direction: column;
}

.md-editor.dark-mode {
  background: #1a1a1a;
  border-color: rgba(255, 255, 255, 0.1);
}

.editor-menu {
  display: flex;
  gap: 16px;
  padding: 4px 16px;
  background: #f9f9f9;
  border-bottom: 1px solid #e0e0e0;
}

.md-editor.dark-mode .editor-menu {
  background: #333;
  border-bottom-color: #404040;
}

.menu-item {
  position: relative;
  cursor: pointer;
}

.menu-label {
  font-size: 13px;
  color: #333;
  padding: 4px 8px;
  border-radius: 4px;
  transition: background 0.2s ease;
}

.md-editor.dark-mode .menu-label {
  color: #e0e0e0;
}

.menu-item:hover .menu-label {
  background: rgba(0, 0, 0, 0.05);
}

.md-editor.dark-mode .menu-item:hover .menu-label {
  background: rgba(255, 255, 255, 0.1);
}

.menu-dropdown {
  position: absolute;
  top: 100%;
  left: 0;
  background: white;
  border: 1px solid #e0e0e0;
  border-radius: 8px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
  padding: 4px 0;
  min-width: 160px;
  z-index: 100;
  display: none;
}

.md-editor.dark-mode .menu-dropdown {
  background: #333;
  border-color: #404040;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.3);
}

.menu-item:hover .menu-dropdown {
  display: block;
}

.menu-option {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 6px 16px;
  font-size: 13px;
  color: #333;
  cursor: pointer;
  transition: background 0.2s ease;
}

.md-editor.dark-mode .menu-option {
  color: #e0e0e0;
}

.menu-option:hover {
  background: #f0f0f0;
}

.md-editor.dark-mode .menu-option:hover {
  background: rgba(255, 255, 255, 0.1);
}

.menu-option .checked::before {
  content: '✓';
  margin-right: 8px;
  color: #0071e3;
}

.menu-shortcut {
  font-size: 11px;
  color: #666;
  margin-left: 16px;
}

.md-editor.dark-mode .menu-shortcut {
  color: #999;
}

.menu-separator {
  height: 1px;
  background: #e0e0e0;
  margin: 4px 0;
}

.md-editor.dark-mode .menu-separator {
  background: #404040;
}

.view-toolbar {
  display: flex;
  gap: 4px;
  padding: 4px 16px;
  background: #f5f5f5;
  border-bottom: 1px solid #e0e0e0;
}

.md-editor.dark-mode .view-toolbar {
  background: #2d2d2d;
  border-bottom-color: #404040;
}

.view-button {
  padding: 6px 12px;
  border: 1px solid #e0e0e0;
  border-radius: 6px;
  background: white;
  color: #333;
  font-size: 13px;
  cursor: pointer;
  transition: all 0.2s ease;
}

.md-editor.dark-mode .view-button {
  background: #333;
  border-color: #404040;
  color: #e0e0e0;
}

.view-button:hover {
  background: #f0f0f0;
}

.md-editor.dark-mode .view-button:hover {
  background: rgba(255, 255, 255, 0.1);
}

.view-button.active {
  background: #0071e3;
  color: white;
  border-color: #0071e3;
}

.editor-content {
  flex: 1;
  display: flex;
  overflow: hidden;
}

.edit-mode {
  flex: 1;
  display: flex;
  overflow: hidden;
}

.preview-mode {
  flex: 1;
  overflow: auto;
}

.split-mode {
  flex: 1;
  display: flex;
  overflow: hidden;
}

.split-edit {
  flex: 1;
  display: flex;
  overflow: hidden;
  border-right: 1px solid #e0e0e0;
}

.md-editor.dark-mode .split-edit {
  border-right-color: #404040;
}

.split-resizer {
  width: 4px;
  background: #e0e0e0;
  cursor: col-resize;
  transition: background 0.2s ease;
}

.md-editor.dark-mode .split-resizer {
  background: #404040;
}

.split-resizer:hover {
  background: #0071e3;
}

.split-preview {
  flex: 1;
  overflow: auto;
}

.line-numbers {
  width: 50px;
  background: #f5f5f5;
  border-right: 1px solid #e0e0e0;
  padding: 8px 0;
  text-align: right;
  overflow-y: auto;
}

.md-editor.dark-mode .line-numbers {
  background: #2d2d2d;
  border-right-color: #404040;
}

.line-number {
  font-size: 13px;
  color: #999;
  padding: 0 8px;
  line-height: 1.5;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, monospace;
}

.md-editor.dark-mode .line-number {
  color: #666;
}

.text-area {
  flex: 1;
  border: none;
  outline: none;
  padding: 8px 12px;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, monospace;
  line-height: 1.5;
  color: #333;
  background: white;
  overflow-y: auto;
}

.md-editor.dark-mode .text-area {
  color: #e0e0e0;
  background: #1a1a1a;
}

.preview-content {
  padding: 24px;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, sans-serif;
  line-height: 1.6;
  color: #333;
}

.md-editor.dark-mode .preview-content {
  color: #e0e0e0;
}

.preview-content h1 {
  font-size: 24px;
  margin-bottom: 16px;
  color: #111;
}

.md-editor.dark-mode .preview-content h1 {
  color: #fff;
}

.preview-content h2 {
  font-size: 20px;
  margin-bottom: 12px;
  color: #222;
}

.md-editor.dark-mode .preview-content h2 {
  color: #e0e0e0;
}

.preview-content h3 {
  font-size: 18px;
  margin-bottom: 10px;
  color: #333;
}

.md-editor.dark-mode .preview-content h3 {
  color: #d0d0d0;
}

.preview-content h4 {
  font-size: 16px;
  margin-bottom: 8px;
  color: #444;
}

.md-editor.dark-mode .preview-content h4 {
  color: #c0c0c0;
}

.preview-content p {
  margin-bottom: 12px;
}

.preview-content ul,
.preview-content ol {
  margin-bottom: 12px;
  padding-left: 24px;
}

.preview-content li {
  margin-bottom: 4px;
}

.preview-content a {
  color: #0071e3;
  text-decoration: none;
}

.preview-content a:hover {
  text-decoration: underline;
}

.preview-content img {
  margin: 16px 0;
  border-radius: 8px;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.1);
}

.md-editor.dark-mode .preview-content img {
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.3);
}

.preview-content pre {
  background: #f5f5f5;
  padding: 16px;
  border-radius: 8px;
  overflow-x: auto;
  margin-bottom: 12px;
}

.md-editor.dark-mode .preview-content pre {
  background: #2d2d2d;
}

.preview-content code {
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, monospace;
  font-size: 13px;
  background: #f0f0f0;
  padding: 2px 4px;
  border-radius: 4px;
}

.md-editor.dark-mode .preview-content code {
  background: #3d3d3d;
  color: #e0e0e0;
}

.preview-content blockquote {
  border-left: 4px solid #0071e3;
  padding-left: 16px;
  margin-bottom: 12px;
  font-style: italic;
  color: #666;
}

.md-editor.dark-mode .preview-content blockquote {
  color: #999;
}

.preview-content table {
  width: 100%;
  border-collapse: collapse;
  margin-bottom: 12px;
}

.preview-content th,
.preview-content td {
  padding: 8px 12px;
  border: 1px solid #e0e0e0;
  text-align: left;
}

.md-editor.dark-mode .preview-content th,
.md-editor.dark-mode .preview-content td {
  border-color: #404040;
}

.preview-content th {
  background: #f5f5f5;
  font-weight: 600;
}

.md-editor.dark-mode .preview-content th {
  background: #2d2d2d;
}

.editor-statusbar {
  display: flex;
  justify-content: space-between;
  padding: 4px 16px;
  background: #f5f5f5;
  border-top: 1px solid #e0e0e0;
}

.md-editor.dark-mode .editor-statusbar {
  background: #2d2d2d;
  border-top-color: #404040;
}

.status-item {
  font-size: 11px;
  color: #666;
}

.md-editor.dark-mode .status-item {
  color: #999;
}

/* 滚动条样式 */
.line-numbers::-webkit-scrollbar,
.text-area::-webkit-scrollbar,
.preview-mode::-webkit-scrollbar,
.split-preview::-webkit-scrollbar {
  width: 6px;
}

.line-numbers::-webkit-scrollbar-track,
.text-area::-webkit-scrollbar-track,
.preview-mode::-webkit-scrollbar-track,
.split-preview::-webkit-scrollbar-track {
  background: rgba(0, 0, 0, 0.05);
  border-radius: 3px;
}

.md-editor.dark-mode .line-numbers::-webkit-scrollbar-track,
.md-editor.dark-mode .text-area::-webkit-scrollbar-track,
.md-editor.dark-mode .preview-mode::-webkit-scrollbar-track,
.md-editor.dark-mode .split-preview::-webkit-scrollbar-track {
  background: rgba(255, 255, 255, 0.05);
}

.line-numbers::-webkit-scrollbar-thumb,
.text-area::-webkit-scrollbar-thumb,
.preview-mode::-webkit-scrollbar-thumb,
.split-preview::-webkit-scrollbar-thumb {
  background: rgba(0, 0, 0, 0.2);
  border-radius: 3px;
}

.md-editor.dark-mode .line-numbers::-webkit-scrollbar-thumb,
.md-editor.dark-mode .text-area::-webkit-scrollbar-thumb,
.md-editor.dark-mode .preview-mode::-webkit-scrollbar-thumb,
.md-editor.dark-mode .split-preview::-webkit-scrollbar-thumb {
  background: rgba(255, 255, 255, 0.2);
}

/* 响应式设计 */
@media (max-width: 768px) {
  .md-editor {
    width: 95vw;
    height: 95vh;
  }

  .editor-menu {
    gap: 8px;
    padding: 4px 8px;
  }

  .menu-label {
    font-size: 12px;
    padding: 4px 6px;
  }

  .view-toolbar {
    padding: 4px 8px;
  }

  .view-button {
    padding: 4px 8px;
    font-size: 12px;
  }

  .line-numbers {
    width: 40px;
  }

  .line-number {
    font-size: 12px;
    padding: 0 6px;
  }

  .text-area {
    padding: 8px 10px;
  }

  .preview-content {
    padding: 16px;
  }
}
</style>
