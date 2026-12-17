<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted, watch } from 'vue';
import { useAppMenu } from '/@/composables/useAppMenu';

const emit = defineEmits(['close', 'update:content']);

const props = withDefaults(defineProps<{
  fileName?: string;
  content?: string;
  mode?: 'text' | 'script';
}>(), {
  fileName: 'untitled.txt',
  content: '',
  mode: 'text',
});

const fileName = ref(props.fileName);
const fileContent = ref(props.content);
const isModified = ref(false);
const isSaved = ref(true);

const fontSize = ref(14);
const lineNumbers = ref(true);
const wordWrap = ref(true);
const darkMode = ref(true);

const scriptMode = ref(props.mode === 'script');
const scriptLanguage = ref<'csharp' | 'javascript'>('javascript');
const validationError = ref('');
const validationSuccess = ref(false);

const menus = [
  {
    id: 'texteditor',
    label: scriptMode.value ? '脚本编辑器' : '文本编辑器',
    items: [{ label: '关于编辑器', shortcut: '' }, { type: 'separator' }, { label: '退出', shortcut: '⌘Q' }],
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
    ],
  },
  {
    id: 'script',
    label: '脚本',
    items: [
      { label: '格式化代码', shortcut: '⇧⌘F' },
      { label: '语法校验', shortcut: '⇧⌘V' },
      { type: 'separator' },
      { label: 'JavaScript', shortcut: '' },
      { label: 'C#', shortcut: '' },
    ],
    visible: scriptMode.value,
  },
];

useAppMenu(menus);

const placeholder = computed(() => {
  if (!scriptMode.value) {
    return '在此输入文本...';
  }
  if (scriptLanguage.value === 'csharp') {
    return '// C# 脚本示例\n// 可用变量: context, data\n// 例如: return data["value"] * 2;';
  }
  return '// JavaScript 脚本示例\n// 可用变量: context, data\n// 例如: return data.value * 2;';
});

const lineCount = ref(1);
const columnCount = ref(1);

watch(fileContent, (newContent) => {
  isModified.value = true;
  isSaved.value = false;
  lineCount.value = newContent.split('\n').length;
  validationError.value = '';
  validationSuccess.value = false;
  emit('update:content', newContent);
});

watch(lineCount, (newCount) => {
  lineNumbersArray.value = Array.from({ length: newCount }, (_, i) => i + 1);
});

const lineNumbersArray = ref<number[]>([1]);

function saveFile() {
  console.log('Saving file:', fileName.value);
  console.log('Content:', fileContent.value);
  isModified.value = false;
  isSaved.value = true;
  alert('文件已保存');
}

function newFile() {
  if (isModified.value) {
    if (confirm('文件已修改，是否保存？')) {
      saveFile();
    }
  }
  fileName.value = 'untitled.txt';
  fileContent.value = '';
  isModified.value = false;
  isSaved.value = true;
}

function openFile() {
  const content = '这是一个示例文本文件\n\nHello, WebOS!\n\n这是一个多行文本示例。';
  fileName.value = 'example.txt';
  fileContent.value = content;
  isModified.value = false;
  isSaved.value = true;
}

function increaseFontSize() {
  fontSize.value = Math.min(fontSize.value + 1, 24);
}

function decreaseFontSize() {
  fontSize.value = Math.max(fontSize.value - 1, 10);
}

function toggleLineNumbers() {
  lineNumbers.value = !lineNumbers.value;
}

function toggleWordWrap() {
  wordWrap.value = !wordWrap.value;
}

function toggleDarkMode() {
  darkMode.value = !darkMode.value;
}

function undo() {
  alert('撤销操作');
}

function redo() {
  alert('重做操作');
}

function cut() {
  const textarea = document.querySelector('.text-area') as HTMLTextAreaElement;
  if (textarea) {
    document.execCommand('cut');
  }
}

function copy() {
  const textarea = document.querySelector('.text-area') as HTMLTextAreaElement;
  if (textarea) {
    document.execCommand('copy');
  }
}

function paste() {
  const textarea = document.querySelector('.text-area') as HTMLTextAreaElement;
  if (textarea) {
    document.execCommand('paste');
  }
}

function selectAll() {
  const textarea = document.querySelector('.text-area') as HTMLTextAreaElement;
  if (textarea) {
    textarea.select();
  }
}

function close() {
  if (isModified.value) {
    if (confirm('文件已修改，是否保存？')) {
      saveFile();
    }
  }
  emit('close');
}

function updateCursorPosition() {
  const textarea = document.querySelector('.text-area') as HTMLTextAreaElement;
  if (textarea) {
    const start = textarea.selectionStart;
    const text = textarea.value;
    const lines = text.substring(0, start).split('\n');
    lineCount.value = lines.length;
    columnCount.value = lines[lines.length - 1].length + 1;
  }
}

function handleInput() {
  if (!scriptMode.value) return;
  
  const textarea = document.querySelector('.text-area') as HTMLTextAreaElement;
  if (!textarea) return;
  
  const value = fileContent.value;
  const cursorPos = textarea.selectionStart;
  
  if (value[cursorPos - 1] === '\n') {
    const lines = value.substring(0, cursorPos).split('\n');
    const prevLine = lines[lines.length - 2] || '';
    const match = prevLine.match(/^(\s*)/);
    const indent = match ? match[1] : '';
    
    if (prevLine.trim().endsWith('{')) {
      fileContent.value = value.substring(0, cursorPos) + '  ' + value.substring(cursorPos);
      setTimeout(() => {
        textarea.selectionStart = textarea.selectionEnd = cursorPos + 2;
      }, 0);
    } else if (prevLine.trim().endsWith('}')) {
      fileContent.value = value.substring(0, cursorPos) + indent + value.substring(cursorPos);
      setTimeout(() => {
        textarea.selectionStart = textarea.selectionEnd = cursorPos + indent.length;
      }, 0);
    }
  }
}

function formatCode() {
  if (!scriptMode.value) return;
  
  let formatted = fileContent.value;
  formatted = formatted.replace(/\n\s*\n/g, '\n\n');
  
  let indentLevel = 0;
  const lines = formatted.split('\n');
  formatted = lines.map(line => {
    const trimmed = line.trim();
    if (trimmed === '') return '';
    
    if (trimmed.startsWith('}') || trimmed === '}') {
      indentLevel = Math.max(0, indentLevel - 1);
    }
    
    const indented = '  '.repeat(indentLevel) + trimmed;
    
    if (trimmed.endsWith('{') && !trimmed.startsWith('}')) {
      indentLevel++;
    }
    
    return indented;
  }).join('\n');
  
  fileContent.value = formatted;
}

function validateCode() {
  if (!scriptMode.value) return;
  
  validationError.value = '';
  validationSuccess.value = false;
  
  const codeValue = fileContent.value.trim();
  
  if (!codeValue) {
    validationError.value = '脚本内容不能为空';
    return;
  }
  
  if (scriptLanguage.value === 'javascript') {
    try {
      new Function(codeValue);
      validationSuccess.value = true;
    } catch (e: any) {
      validationError.value = 'JavaScript语法错误: ' + e.message;
    }
  } else {
    const errors: string[] = [];
    
    let braceCount = 0;
    for (const char of codeValue) {
      if (char === '{') braceCount++;
      if (char === '}') braceCount--;
    }
    if (braceCount !== 0) {
      errors.push('花括号不匹配');
    }
    
    let inString = false;
    let stringChar = '';
    for (let i = 0; i < codeValue.length; i++) {
      const char = codeValue[i];
      if (char === '\\' && inString) {
        i++;
        continue;
      }
      if ((char === '"' || char === "'") && !inString) {
        inString = true;
        stringChar = char;
      } else if (char === stringChar && inString) {
        inString = false;
        stringChar = '';
      }
    }
    if (inString) {
      errors.push('字符串未闭合');
    }
    
    if (errors.length > 0) {
      validationError.value = 'C#语法检查: ' + errors.join(', ');
    } else {
      validationSuccess.value = true;
    }
  }
}

function setScriptLanguage(lang: 'csharp' | 'javascript') {
  scriptLanguage.value = lang;
}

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
      case 'f':
        if (e.shiftKey) {
          e.preventDefault();
          formatCode();
        }
        break;
      case 'v':
        if (e.shiftKey) {
          e.preventDefault();
          validateCode();
        }
        break;
    }
  } else if (e.key === 'Escape') {
    close();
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
  <div class="text-editor" :class="{ 'dark-mode': darkMode, 'script-mode': scriptMode }">
    <div v-if="scriptMode" class="editor-header">
      <div class="language-select">
        <label>语言：</label>
        <select v-model="scriptLanguage" class="language-dropdown" @change="validationError = ''; validationSuccess = false">
          <option value="javascript">JavaScript</option>
          <option value="csharp">C#</option>
        </select>
      </div>
      <div class="editor-actions">
        <button class="action-btn" @click="formatCode" title="格式化代码 (Shift+Cmd+F)">格式化</button>
        <button class="action-btn" @click="validateCode" title="语法校验 (Shift+Cmd+V)">校验</button>
      </div>
    </div>

    <div class="editor-content">
      <div v-if="lineNumbers" class="line-numbers">
        <div v-for="num in lineNumbersArray" :key="num" class="line-number">
          {{ num }}
        </div>
      </div>

      <textarea
        v-model="fileContent"
        class="text-area"
        :class="{ 'script-textarea': scriptMode }"
        :style="{
          fontSize: `${fontSize}px`,
          wordWrap: wordWrap ? 'break-word' : 'normal',
          resize: 'none',
        }"
        :placeholder="placeholder"
        @input="updateCursorPosition(); handleInput()"
        @click="updateCursorPosition"
        @keyup="updateCursorPosition"
        spellcheck="false"
      ></textarea>
    </div>

    <div v-if="scriptMode && (validationError || validationSuccess)" class="validation-bar">
      <div v-if="validationError" class="validation-error">
        <span class="error-icon">⚠</span>
        <span>{{ validationError }}</span>
      </div>
      <div v-else class="validation-success">
        <span class="success-icon">✓</span>
        <span>代码校验通过</span>
      </div>
    </div>

    <div class="editor-statusbar">
      <div class="status-item">
        <span>行 {{ lineCount }}, 列 {{ columnCount }}</span>
      </div>
      <div v-if="scriptMode" class="status-item">
        <span>语言: {{ scriptLanguage === 'csharp' ? 'C#' : 'JavaScript' }}</span>
      </div>
      <div class="status-item">
        <span>字体大小: {{ fontSize }}px</span>
      </div>
      <div class="status-item">
        <span>{{ isSaved ? '已保存' : '未保存' }}</span>
      </div>
    </div>
  </div>
</template>

<style scoped>
.text-editor {
  width: 100%;
  height: 100%;
  background: #1a1a1a;
  border-radius: 0;
  box-shadow: none;
  border: none;
  overflow: hidden;
  animation: none;
  display: flex;
  flex-direction: column;
}

.text-editor.dark-mode {
  background: #1a1a1a;
  border-color: rgba(255, 255, 255, 0.1);
}

.text-editor.script-mode {
  font-family: 'Consolas', 'Monaco', 'Courier New', monospace;
}

.editor-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 8px 12px;
  background: #252526;
  border-bottom: 1px solid #3c3c3c;
}

.language-select {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #ccc;
  font-size: 14px;
}

.language-dropdown {
  background: #3c3c3c;
  border: 1px solid #4c4c4c;
  border-radius: 4px;
  color: #ccc;
  padding: 4px 8px;
  font-size: 14px;
  cursor: pointer;
}

.editor-actions {
  display: flex;
  gap: 8px;
}

.action-btn {
  background: #007acc;
  border: none;
  border-radius: 4px;
  color: white;
  padding: 4px 12px;
  font-size: 12px;
  cursor: pointer;
  transition: background 0.2s;
}

.action-btn:hover {
  background: #1a8ad6;
}

.editor-content {
  flex: 1;
  display: flex;
  overflow: hidden;
}

.line-numbers {
  width: 50px;
  background: #2d2d2d;
  border-right: 1px solid #404040;
  padding: 8px 0;
  text-align: right;
  overflow-y: auto;
}

.text-editor.dark-mode .line-numbers {
  background: #2d2d2d;
  border-right-color: #404040;
}

.line-number {
  font-size: 13px;
  color: #666;
  padding: 0 8px;
  line-height: 1.5;
  font-family: 'Consolas', 'Monaco', 'Courier New', monospace;
}

.text-editor.dark-mode .line-number {
  color: #666;
}

.text-area {
  flex: 1;
  border: none;
  outline: none;
  padding: 8px 12px;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, monospace;
  line-height: 1.5;
  color: #e0e0e0;
  background: #1a1a1a;
  overflow-y: auto;
  tab-size: 2;
}

.text-area.script-textarea {
  font-family: 'Consolas', 'Monaco', 'Courier New', monospace;
  padding-left: 12px;
}

.text-editor.dark-mode .text-area {
  color: #e0e0e0;
  background: #1a1a1a;
}

.validation-bar {
  padding: 8px 12px;
}

.validation-error {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 8px 12px;
  background: #f85149;
  color: white;
  font-size: 13px;
  border-radius: 4px;
}

.validation-success {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 8px 12px;
  background: #3fb950;
  color: white;
  font-size: 13px;
  border-radius: 4px;
}

.error-icon, .success-icon {
  font-size: 16px;
}

.editor-statusbar {
  display: flex;
  justify-content: space-between;
  padding: 4px 16px;
  background: #2d2d2d;
  border-top: 1px solid #404040;
}

.text-editor.dark-mode .editor-statusbar {
  background: #2d2d2d;
  border-top-color: #404040;
}

.status-item {
  font-size: 11px;
  color: #999;
}

.text-editor.dark-mode .status-item {
  color: #999;
}

.line-numbers::-webkit-scrollbar,
.text-area::-webkit-scrollbar {
  width: 6px;
}

.line-numbers::-webkit-scrollbar-track,
.text-area::-webkit-scrollbar-track {
  background: rgba(255, 255, 255, 0.05);
  border-radius: 3px;
}

.text-editor.dark-mode .line-numbers::-webkit-scrollbar-track,
.text-editor.dark-mode .text-area::-webkit-scrollbar-track {
  background: rgba(255, 255, 255, 0.05);
}

.line-numbers::-webkit-scrollbar-thumb,
.text-area::-webkit-scrollbar-thumb {
  background: rgba(255, 255, 255, 0.2);
  border-radius: 3px;
}

.text-editor.dark-mode .line-numbers::-webkit-scrollbar-thumb,
.text-editor.dark-mode .text-area::-webkit-scrollbar-thumb {
  background: rgba(255, 255, 255, 0.2);
}

@media (max-width: 768px) {
  .text-editor {
    width: 95vw;
    height: 95vh;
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
}
</style>
