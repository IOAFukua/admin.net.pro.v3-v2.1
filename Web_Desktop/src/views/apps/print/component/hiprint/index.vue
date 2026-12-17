<template>
  <div class="print-design">
    <div class="design-header">
      <div class="design-header-left">
        <select v-model="mode" @change="changeMode">
          <option v-for="(opt, idx) in state.modeList" :key="idx" :value="idx">
            {{ opt.name }}
          </option>
        </select>
      </div>
      <div class="design-header-right">
        <select v-model="state.curPaper.type" @change="setPaper">
          <option v-for="item in state.paperTypes" :key="item.type" :value="item.type">
            {{ item.type }}
          </option>
        </select>
        <div class="design-header-buttons">
          <button @click="otherPaper" class="btn-icon">自定义宽高</button>
          <button @click="rotatePaper" class="btn-icon">旋转</button>
          <button @click="preView" class="btn-icon">预览</button>
          <button @click="clearPaper" class="btn-icon">清空</button>
          <button @click="print" class="btn-icon">打印</button>
          <button @click="viewJson" class="btn-icon">JSON</button>
        </div>
      </div>
    </div>

    <div class="design-body">
      <div class="design-sidebar">
        <div id="hiprintEpContainer" class="hiprintEpContainer"></div>
      </div>
      <div class="design-main">
        <div id="hiprint-printTemplate" class="hiprint-printTemplate"></div>
      </div>
      <div class="design-properties">
        <el-tabs type="border-card" style="height: 100%">
          <el-tab-pane class="properties-tab" label="属性" style="height: 100%">
            <el-card shadow="never" :body-style="{ padding: '0px' }">
              <el-row class="properties-content">
                <div id="PrintElementOptionSetting"></div>
              </el-row>
            </el-card>
          </el-tab-pane>
          <el-tab-pane class="properties-tab" label="测试数据" style="height: 100%">
            <el-button @click="formatPrintDataDemo()" style="margin-bottom: 10px; width: 100%">格式化字符串</el-button>
            <el-input
              v-model="printDataDemo"
              type="textarea"
              style="width: 100%"
              :rows="30"
              placeholder="对整个文档的完整测试数据"
            ></el-input>
          </el-tab-pane>
        </el-tabs>
      </div>
    </div>

    <!-- 模板 JSON 预览 -->
    <div v-if="state.templateDialogVisible" class="template-dialog">
      <div class="dialog-content">
        <div class="dialog-header">
          <h3>打印模板</h3>
          <button @click="state.templateDialogVisible = false" class="close-button">×</button>
        </div>
        <div class="dialog-body">
          <vue-json-pretty :data="state.templateContent" showLength showIcon showLineNumber showSelectController />
        </div>
        <div class="dialog-footer">
          <button @click="state.templateDialogVisible = false" class="primary-button">关闭</button>
        </div>
      </div>
    </div>

    <!-- 自定义纸张弹窗 -->
    <div v-if="state.paperPopVisible" class="paper-dialog">
      <div class="dialog-content">
        <div class="dialog-header">
          <h3>自定义纸张</h3>
          <button @click="state.paperPopVisible = false" class="close-button">×</button>
        </div>
        <div class="dialog-body">
          <div class="form-group">
            <label>宽度 (mm)</label>
            <input type="number" v-model.number="state.paperWidth" placeholder="宽度" min="1" />
          </div>
          <div class="form-group">
            <label>高度 (mm)</label>
            <input type="number" v-model.number="state.paperHeight" placeholder="高度" min="1" />
          </div>
        </div>
        <div class="dialog-footer">
          <button @click="state.paperPopVisible = false" class="search-button">取消</button>
          <button @click="confirmPaper" class="primary-button">确定</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ElMessage, ElMessageBox } from 'element-plus';
import { computed, onMounted, reactive, ref } from 'vue';
import VueJsonPretty from 'vue-json-pretty';
import 'vue-json-pretty/lib/styles.css';

import { hiprint } from 'vue-plugin-hiprint';
import printDataDefault from './print-data';
import providers from './providers';

interface IPaperType {
  type: string;
  width: number;
  height: number;
}

var props = defineProps({
  modeIndex: {
    type: Number,
    default: 0,
  },
});

let hiprintTemplate = ref();
let mode = ref(0); // 模板选择

const printDataDemo = ref('');
const state = reactive({
  modeList: [] as any,
  // 当前纸张
  curPaper: {
    type: 'A4',
    width: 220,
    height: 296.6,
  } as IPaperType,
  // 纸张类型
  paperTypes: [
    {
      type: 'A3',
      width: 420,
      height: 296.6,
    },
    {
      type: 'A4',
      width: 210,
      height: 296.6,
    },
    {
      type: 'A5',
      width: 210,
      height: 147.6,
    },
    {
      type: 'B3',
      width: 500,
      height: 352.6,
    },
    {
      type: 'B4',
      width: 250,
      height: 352.6,
    },
    {
      type: 'B5',
      width: 250,
      height: 175.6,
    },
    {
      type: '4R',
      width: 152,
      height: 102,
    },
    {
      type: '6R',
      width: 203,
      height: 152,
    },
  ] as IPaperType[],
  scaleValue: 1,
  scaleMax: 5,
  scaleMin: 0.5,
  // 自定义纸张
  paperPopVisible: false,
  paperWidth: 220,
  paperHeight: 80,

  templateDialogVisible: false,
  templateContent: '',
});

// 计算当前纸张类型
const curPaperType = computed(() => {
  let { width, height } = state.curPaper;
  let type = 'other';
  let types: any = state.paperTypes;
  for (const key in types) {
    let item = types[key];
    if (item.width === width && item.height === height) {
      type = key;
      break;
    }
  }
  return type;
});

// 选择模板
const changeMode = () => {
  let provider = providers[mode.value];
  hiprint.init({
    providers: [provider.f],
  });
  // 渲染自定义选项
  const hiprintEpContainerEl = document.getElementById('hiprintEpContainer');
  if (hiprintEpContainerEl) {
    hiprintEpContainerEl.innerHTML = '';
  }
  hiprint.PrintElementTypeManager.build('.hiprintEpContainer', provider.value);

  // 渲染绘画模板
  const hiprintPrintTemplate = document.getElementById('hiprint-printTemplate');
  if (hiprintPrintTemplate) {
    hiprintPrintTemplate.innerHTML = '';
  }
  // 初始化打印模板设计器
  let template = {};
  hiprintTemplate.value = new hiprint.PrintTemplate({
    template: template,
    settingContainer: '#PrintElementOptionSetting',
    paginationContainer: '.hiprint-printPagination',
    fontList: [
      { title: '微软雅黑', value: 'Microsoft YaHei' },
      { title: '黑体', value: 'STHeitiSC-Light' },
      { title: 'Arial', value: 'Arial' },
      { title: '宋体', value: 'SimSun' },
      { title: '华为楷体', value: 'STKaiti' },
      { title: 'cursive', value: 'cursive' },
      { title: 'Vector', value: 'Vector' },
    ],
  });
  hiprintTemplate.value.design('#hiprint-printTemplate');
  // 获取当前放大比例, 当zoom时传true才会有
  state.scaleValue = hiprintTemplate.value.editingPanel?.scale ?? 1;
};

/**
 * 设置纸张大小
 * @param type [A3, A4, A5, B3, B4, B5, other]
 * @param value {width,height} mm
 */
const setPaper = (type: string, value?: { width: number; height: number }) => {
  try {
    const paperType = state.paperTypes.find((x) => x.type == type);
    if (paperType) {
      state.curPaper = { type: type, width: paperType.width || 0, height: paperType.height || 0 };
      hiprintTemplate.value.setPaper(paperType.width, paperType.height);
    } else {
      state.curPaper = { type: 'other', width: value?.width || 0, height: value?.height || 0 };
      hiprintTemplate.value.setPaper(value?.width, value?.height);
    }
  } catch (error) {
    ElMessage.error(`操作失败: ${error}`);
  }
};

// 改变缩放比例
const changeScale = (currentValue: number, oldValue: number) => {
  let big = false;
  currentValue <= oldValue ? (big = false) : (big = true);

  let scaleVal = currentValue;
  if (big) {
    if (scaleVal > state.scaleMax) scaleVal = 5;
  } else {
    if (scaleVal < state.scaleMin) scaleVal = 0.5;
  }
  if (hiprintTemplate.value) {
    // scaleVal: 放大缩小值, false: 不保存(不传也一样), 如果传 true, 打印时也会放大
    hiprintTemplate.value.zoom(scaleVal);
    state.scaleValue = scaleVal;
  }
};

// 旋转模板
const rotatePaper = () => {
  if (hiprintTemplate.value) {
    hiprintTemplate.value.rotatePaper();
  }
};

// 对齐模板
const setElsAlign = (e: any) => {
  hiprintTemplate.value.setElsAlign(e);
};

// 清空模板
const clearPaper = () => {
  ElMessageBox.confirm('是否确认清空模板信息?', '警告', {
    confirmButtonText: '确定',
    cancelButtonText: '取消',
    type: 'warning',
  })
    .then(() => {
      try {
        hiprintTemplate.value.clear();
      } catch (error) {
        ElMessage.error(`操作失败: ${error}`);
      }
    })
    .catch((err) => {
      console.log(err);
    });
};

// 自定义纸张
const otherPaper = () => {
  let value = {
    width: 0,
    height: 0,
  };
  value.width = state.paperWidth;
  value.height = state.paperHeight;
  state.paperPopVisible = false;
  setPaper('other', value);
};

// 确认自定义纸张
const confirmPaper = () => {
  otherPaper();
};

// 预览
const preView = () => {
  let { width } = state.curPaper;
  let printData = null;
  try {
    printData = JSON.parse(printDataDemo.value);
  } catch (e) {
    console.log('出错：' + e);
  }
  if (printData == null) {
    printData = printDataDefault;
  }

  // 打开独立应用窗口
  window.open('/print/preview', '_blank', 'width=800,height=600');
};

// 直接打印
const print = () => {
  preView();
};

// 查看模板JSON
const viewJson = () => {
  try {
    if (hiprintTemplate.value && hiprintTemplate.value.getJson) {
      var templateJson = JSON.stringify(hiprintTemplate.value.getJson() || {});
      state.templateContent = JSON.parse(templateJson);
      state.templateDialogVisible = true;
    }
  } catch (error) {
    console.error('查看模板 JSON 失败:', error);
    ElMessage.error(`操作失败: ${error.message || error}`);
  }
};

onMounted(() => {
  state.modeList = providers.map((e) => {
    return { type: e.type, name: e.name, value: e.value };
  });
  mode.value = props.modeIndex;
  changeMode();
  // otherPaper(); // 默认纸张
});

// 初始化纸张大小
const initPaper = () => {
  try {
    if (hiprintTemplate.value && hiprintTemplate.value.getJson && hiprintTemplate.value.setPaper) {
      var template = hiprintTemplate.value.getJson();
      if (template && template.panels && template.panels[0]) {
        var width = template.panels[0].width;
        var height = template.panels[0].height;
        const paperType = state.paperTypes.find((x) => x.width == width && x.height == height);
        state.curPaper = { type: paperType?.type || '', width: width, height: height }; // 计算纸张类型和状态
        hiprintTemplate.value.setPaper(width, height); // 设置纸张大小
      }
    }
  } catch (error) {
    console.error('初始化纸张大小失败:', error);
    ElMessage.error(`操作失败: ${error.message || error}`);
  }
};

// 设置预览测试数据
const setPrintDataDemo = (strData: string | null | undefined) => {
  printDataDemo.value = strData as string;
};

// 格式化打印测试数据
const formatPrintDataDemo = () => {
  // 检查输入是否为空
  if (!printDataDemo.value || printDataDemo.value.trim() === '') {
    ElMessage.warning('测试数据为空，请先输入有效的 JSON 数据');
    return;
  }

  try {
    const obj = JSON.parse(printDataDemo.value);
    printDataDemo.value = JSON.stringify(obj, null, 2);
    ElMessage.success('格式化成功');
  } catch (e: any) {
    ElMessage.error(`JSON 格式错误: ${e.message || e}`);
  }
};

// 导出对象
defineExpose({ hiprintTemplate, printDataDemo, setPrintDataDemo, initPaper, mode });
</script>

<style scoped>
.print-design {
  height: 100%;
  display: flex;
  flex-direction: column;
  background-color: var(--os-bg-main);
  font-family:
    -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, 'Open Sans', 'Helvetica Neue',
    sans-serif;
}

.design-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 10px 20px;
  border-bottom: 1px solid var(--os-border);
  background-color: var(--os-bg-secondary);
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.1);
}

.design-header-left,
.design-header-right {
  display: flex;
  align-items: center;
  gap: 10px;
}

.design-header select {
  padding: 6px 12px;
  border: 1px solid var(--os-border);
  border-radius: 4px;
  background-color: var(--os-bg-main);
  color: var(--os-text-primary);
  font-size: 14px;
}

.design-header-buttons {
  display: flex;
  gap: 5px;
}

.btn-icon {
  padding: 6px 12px;
  border: 1px solid var(--os-border);
  border-radius: 4px;
  background-color: var(--os-bg-main);
  color: var(--os-text-primary);
  font-size: 14px;
  cursor: pointer;
  transition: all 0.2s ease;
}

.btn-icon:hover {
  background-color: var(--os-bg-hover);
  border-color: var(--os-primary);
}

.design-body {
  flex: 1;
  display: flex;
  overflow: hidden;
  background: var(--os-glass-bg);
}

.design-sidebar {
  width: 160px;
  background: var(--os-glass-bg);
  border-right: 1px solid var(--os-glass-border-light);
  padding: 10px 6px;
  overflow-y: auto;
}

/* 滚动条样式 */
.design-sidebar ::-webkit-scrollbar {
  width: 4px;
  height: 4px;
}

.design-sidebar ::-webkit-scrollbar-track {
  background: var(--os-glass-bg);
  border-radius: 2px;
}

.design-sidebar ::-webkit-scrollbar-thumb {
  background: var(--os-glass-border);
  border-radius: 2px;
  transition: all var(--os-transition-fast);
}

.design-sidebar ::-webkit-scrollbar-thumb:hover {
  background: var(--os-text-tertiary);
}

/* hiprint 元素类型样式 */
:deep(.hiprintEpContainer) {
  min-height: 400px;
  padding: 4px;
}

:deep(.rect-printElement-types) {
  padding: 0;
}

:deep(.hiprint-printElement-type) {
  margin-bottom: 12px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-md);
  padding: 8px;
  transition: all var(--os-transition-fast);
}

:deep(.hiprint-printElement-type > h3) {
  margin: 0 0 6px 0;
  padding: 4px 8px;
  background: var(--os-glass-bg-hover);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-sm);
  font-size: 12px;
  font-weight: 600;
  color: var(--os-text-primary);
}

:deep(.hiprint-printElement-type > ul) {
  list-style: none;
  padding: 0;
  margin: 0;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-md);
  overflow: hidden;
}

:deep(.hiprint-printElement-type > ul > li) {
  margin-bottom: 0;
  border-bottom: 1px solid var(--os-glass-border-light);
}

:deep(.hiprint-printElement-type > ul > li:last-child) {
  border-bottom: none;
}

:deep(.hiprint-printElement-type > ul > li > a) {
  display: block;
  padding: 6px 8px;
  background: var(--os-glass-bg);
  color: var(--os-text-secondary);
  font-size: 11px;
  text-decoration: none;
  transition: all var(--os-transition-fast);
  cursor: pointer;
  border: none;
  border-radius: 0;
}

:deep(.hiprint-printElement-type > ul > li > a:hover) {
  background: var(--os-glass-bg-hover);
  border-color: var(--os-accent-blue);
  color: var(--os-text-primary);
}

:deep(.hiprint-printElement-type > ul > li > a:active) {
  background: var(--os-accent-blue);
  border-color: var(--os-accent-blue);
  color: white;
}

/* 响应式设计 */
@media (max-width: 1200px) {
  .design-sidebar {
    width: 140px;
    padding: 8px 4px;
  }
}

@media (max-width: 992px) {
  .design-sidebar {
    width: 100%;
    height: 180px;
    border-right: none;
    border-bottom: 1px solid var(--os-glass-border-light);
  }

  :deep(.hiprintEpContainer) {
    min-height: 140px;
  }
}

.design-main {
  flex: 1;
  padding: 16px;
  overflow: auto;
  background-color: var(--os-glass-bg);
  position: relative;
}

.design-properties {
  width: 240px;
  border-left: 1px solid var(--os-glass-border-light);
  display: flex;
  flex-direction: column;
  background: var(--os-glass-bg);
}

/* 标签页样式 */
:deep(.el-tabs) {
  flex: 1;
  display: flex;
  flex-direction: column;
  background: var(--os-glass-bg);
}

:deep(.el-tabs__header) {
  border-bottom: 1px solid var(--os-glass-border-light);
  margin: 0;
  padding: 0 10px;
  background: var(--os-glass-bg);
}

:deep(.el-tabs__nav) {
  height: 40px;
  display: flex;
  align-items: center;
  gap: 4px;
}

:deep(.el-tabs__item) {
  padding: 0 12px;
  height: 32px;
  line-height: 32px;
  font-size: 12px;
  color: var(--os-text-secondary);
  transition: all var(--os-transition-fast);
  border-bottom: 2px solid transparent;
  border-radius: var(--os-radius-sm) var(--os-radius-sm) 0 0;
}

:deep(.el-tabs__item:hover) {
  background: var(--os-glass-bg-hover);
  color: var(--os-text-primary);
}

:deep(.el-tabs__item.is-active) {
  background: var(--os-accent-blue);
  color: white;
  border-bottom-color: var(--os-accent-blue);
  font-weight: 500;
}

:deep(.el-tabs__content) {
  flex: 1;
  padding: 12px;
  overflow-y: auto;
  background: var(--os-glass-bg);
}

/* 内容区域样式 */
.properties-content {
  height: 100%;
  overflow-y: auto;
}

/* 测试数据区域样式 */
:deep(.el-input__wrapper) {
  background: var(--os-glass-bg);
  border-color: var(--os-glass-border);
  border-radius: var(--os-radius-sm);
  transition: all var(--os-transition-fast);
}

:deep(.el-input__wrapper:hover) {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 2px rgba(10, 132, 255, 0.1);
}

:deep(.el-input__wrapper.is-focus) {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 2px rgba(10, 132, 255, 0.2);
}

:deep(.el-textarea__inner) {
  background: var(--os-glass-bg);
  color: var(--os-text-primary);
  border: none;
  border-radius: var(--os-radius-sm);
  font-size: 12px;
  line-height: 1.4;
  min-height: 200px;
  resize: none;
}

:deep(.el-textarea__inner:focus) {
  outline: none;
  box-shadow: none;
}

/* 按钮样式 */
:deep(.el-button--primary) {
  background: var(--os-accent-blue);
  border-color: var(--os-accent-blue);
  color: white;
  transition: all var(--os-transition-fast);
  font-size: 12px;
  padding: 6px 12px;
  border-radius: var(--os-radius-sm);
}

:deep(.el-button--primary:hover) {
  background: var(--os-accent-blue);
  border-color: var(--os-accent-blue);
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1);
}

:deep(.el-button--default) {
  background: var(--os-glass-bg);
  border-color: var(--os-glass-border);
  color: var(--os-text-primary);
  transition: all var(--os-transition-fast);
  font-size: 12px;
  padding: 6px 12px;
  border-radius: var(--os-radius-sm);
}

:deep(.el-button--default:hover) {
  background: var(--os-glass-bg-hover);
  border-color: var(--os-accent-blue);
  color: var(--os-text-primary);
}

/* 滚动条样式 */
.design-properties ::-webkit-scrollbar {
  width: 4px;
  height: 4px;
}

.design-properties ::-webkit-scrollbar-track {
  background: var(--os-glass-bg);
  border-radius: 2px;
}

.design-properties ::-webkit-scrollbar-thumb {
  background: var(--os-glass-border);
  border-radius: 2px;
  transition: all var(--os-transition-fast);
}

.design-properties ::-webkit-scrollbar-thumb:hover {
  background: var(--os-text-tertiary);
}

/* 响应式设计 */
@media (max-width: 1200px) {
  .design-properties {
    width: 200px;
  }

  .design-main {
    padding: 12px;
  }

  :deep(.el-tabs__content) {
    padding: 10px;
  }
}

@media (max-width: 992px) {
  .design-properties {
    width: 100%;
    height: 280px;
    border-left: none;
    border-top: 1px solid var(--os-glass-border-light);
  }

  :deep(.el-tabs__content) {
    padding: 10px;
  }

  :deep(.el-textarea__inner) {
    min-height: 180px;
  }
}

.design-footer {
  padding: 10px 12px;
  border-top: 1px solid var(--os-glass-border-light);
  display: flex;
  justify-content: space-between;
  align-items: center;
  background: var(--os-glass-bg);
  gap: 8px;
}

.scale-control {
  display: flex;
  align-items: center;
  gap: 6px;
  color: var(--os-text-secondary);
  font-size: 12px;
}

.scale-control input {
  width: 60px;
  padding: 4px 8px;
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-sm);
  background: var(--os-glass-bg);
  color: var(--os-text-primary);
  font-size: 12px;
  text-align: center;
  transition: all var(--os-transition-fast);
}

.scale-control input:hover {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 2px rgba(10, 132, 255, 0.1);
}

.scale-control input:focus {
  outline: none;
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 2px rgba(10, 132, 255, 0.2);
}

.hiprint-printTemplate {
  min-height: 500px;
}

.hiprintEpContainer {
  min-height: 400px;
}

/* 自定义纸张弹窗 */
.paper-dialog {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background-color: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
  animation: fadeIn 0.3s ease;
}

.dialog-content {
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border-light);
  border-radius: var(--os-radius-md);
  width: 400px;
  max-width: 90%;
  box-shadow: 0 8px 32px rgba(0, 0, 0, 0.2);
  animation: slideIn 0.3s ease;
  backdrop-filter: blur(10px);
}

.dialog-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 12px 16px;
  border-bottom: 1px solid var(--os-glass-border-light);
  background: var(--os-glass-bg);
}

.dialog-header h3 {
  margin: 0;
  color: var(--os-text-primary);
  font-size: 14px;
  font-weight: 600;
}

.close-button {
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  font-size: 16px;
  cursor: pointer;
  color: var(--os-text-secondary);
  padding: 0;
  width: 28px;
  height: 28px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: var(--os-radius-sm);
  transition: all var(--os-transition-fast);
}

.close-button:hover {
  background: var(--os-glass-bg-hover);
  border-color: var(--os-accent-blue);
  color: var(--os-text-primary);
}

.dialog-body {
  padding: 16px;
}

.dialog-footer {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
  padding: 12px 16px;
  border-top: 1px solid var(--os-glass-border-light);
  background: var(--os-glass-bg);
}

/* 表单样式 */
.form-group {
  margin-bottom: 16px;
}

.form-group label {
  display: block;
  margin-bottom: 6px;
  color: var(--os-text-primary);
  font-size: 14px;
  font-weight: 500;
}

.form-group input {
  width: 100%;
  padding: 8px 12px;
  border: 1px solid var(--os-border);
  border-radius: 4px;
  background-color: var(--os-bg-main);
  color: var(--os-text-primary);
  font-size: 14px;
  transition: all 0.2s ease;
}

.form-group input:focus {
  outline: none;
  border-color: var(--os-primary);
  box-shadow: 0 0 0 2px rgba(0, 122, 255, 0.2);
}

/* 按钮样式 */
.primary-button {
  background-color: var(--os-primary);
  color: white;
  border: none;
  padding: 8px 16px;
  border-radius: 4px;
  cursor: pointer;
  font-size: 14px;
  font-weight: 500;
  transition: all 0.2s ease;
}

.primary-button:hover {
  background-color: var(--os-primary-hover);
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1);
}

.primary-button.small {
  padding: 4px 8px;
  font-size: 12px;
}

.search-button {
  background-color: var(--os-bg-secondary);
  color: var(--os-text-primary);
  border: 1px solid var(--os-border);
  padding: 8px 16px;
  border-radius: 4px;
  cursor: pointer;
  font-size: 14px;
  font-weight: 500;
  transition: all 0.2s ease;
}

.search-button:hover {
  background-color: var(--os-bg-hover);
  border-color: var(--os-primary);
}

/* 动画效果 */
@keyframes fadeIn {
  from {
    opacity: 0;
  }
  to {
    opacity: 1;
  }
}

@keyframes slideIn {
  from {
    opacity: 0;
    transform: translateY(-20px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

/* 响应式设计 */
@media (max-width: 1200px) {
  .design-sidebar {
    width: 180px;
  }

  .design-properties {
    width: 250px;
  }
}

@media (max-width: 992px) {
  .design-body {
    flex-direction: column;
  }

  .design-sidebar {
    width: 100%;
    height: 200px;
    border-right: none;
    border-bottom: 1px solid var(--os-border);
  }

  .design-properties {
    width: 100%;
    height: 300px;
    border-left: none;
    border-top: 1px solid var(--os-border);
  }
}

@media (max-width: 768px) {
  .design-header {
    flex-direction: column;
    align-items: flex-start;
    gap: 10px;
    padding: 10px 16px;
  }

  .design-header-left,
  .design-header-right {
    width: 100%;
    justify-content: space-between;
  }

  .design-header-buttons {
    flex-wrap: wrap;
  }

  .design-main {
    padding: 10px;
  }

  .design-footer {
    padding: 10px 16px;
  }

  .dialog-content {
    width: 95%;
  }

  .dialog-header,
  .dialog-body,
  .dialog-footer {
    padding: 12px 16px;
  }
}
</style>
