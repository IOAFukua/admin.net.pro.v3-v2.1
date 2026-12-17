<template>
  <div class="preview-app">
    <div class="app-body">
      <div id="preview_content" ref="previewContentRef"></div>
    </div>
    <div class="app-footer">
      <button :loading="state.waitShowPrinter" @click="print" class="primary-button">直接打印</button>
      <button @click="toPdf" class="primary-button">导出PDF</button>
      <button @click="closeWindow" class="search-button">关闭</button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { nextTick, reactive, ref, onMounted } from 'vue';
import { useOsWindowsStore } from '/@/stores/os.windows';

const windowsStore = useOsWindowsStore();

const state = reactive({
  waitShowPrinter: false,
  width: 0, // 纸张宽 mm
  printData: {}, // 打印数据
  printType: 1, // 默认浏览器打印
  printParam: {
    printer: '', // 打印机名称
    title: '', // 打印任务名称
    color: false, // 是否打印颜色 默认 true
    copies: 1, // 打印份数 默认 1
  },
  // 打印参数
  hiprintTemplate: {} as any,
});

const previewContentRef = ref();

// 关闭窗口
const closeWindow = () => {
  const currentWindow = windowsStore.getWindowForAppName('print-preview');
  if (currentWindow) {
    if (currentWindow) {
      windowsStore.closeWindow(currentWindow.id);
    }
  }
};

// 打印功能
const print = () => {
  state.waitShowPrinter = true;
  // 判断是否已成功连接
  if (state.printType == 2) {
    // 注意：连接是异步的
    // 已连接
    // 获取打印机列表
    const printerList = state.hiprintTemplate.getPrinterList();

    let sfcz = printerList.some((item: any) => {
      return item.name == state.printParam.printer;
    });
    if (!sfcz) {
      alert('打印机不存在');
    } else {
      // 直接打印 将使用系统设置的 默认打印机
      state.hiprintTemplate.print2(state.printData, state.printParam);

      // 发送任务到打印机成功
      state.hiprintTemplate.on('printSuccess', function (e: any) {
        state.waitShowPrinter = false;
      });
      // 发送任务到打印机失败
      state.hiprintTemplate.on('printError', function (e: any) {
        state.waitShowPrinter = false;
        alert('打印失败：' + e);
      });
    }
  } else {
    state.hiprintTemplate.print(
      state.printData,
      {},
      {
        callback: () => {
          state.waitShowPrinter = false;
        },
      }
    );
  }
};

// 导出PDF功能
const toPdf = () => {
  state.hiprintTemplate.toPdf(state.printData, 'PDF文件');
};

// 初始化预览
const initPreview = () => {
  // 从窗口参数中获取数据
  const currentWindow = windowsStore.getWindowForAppName('print-preview');
  if (currentWindow && currentWindow.windowParams) {
    console.log('windowParams', currentWindow.windowParams);
    const { hiprintTemplate, printData, width } = currentWindow.windowParams;
    state.width = width;
    state.hiprintTemplate = hiprintTemplate;
    state.printData = printData;
    // 渲染预览内容
    nextTick(() => {
      while (previewContentRef.value?.firstChild) {
        previewContentRef.value.removeChild(previewContentRef.value.firstChild);
      }
      if (hiprintTemplate && hiprintTemplate.getHtml) {
        const newHtml = hiprintTemplate.getHtml(printData);
        previewContentRef.value.appendChild(newHtml[0]);
      }
    });
  }
};

// 页面加载时初始化预览
onMounted(() => {
  initPreview();
});
</script>

<style scoped>
.preview-app {
  height: 100%;
  display: flex;
  flex-direction: column;
  background-color: var(--os-bg-main);
  font-family:
    -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Oxygen, Ubuntu, Cantarell, 'Open Sans', 'Helvetica Neue',
    sans-serif;
}

.app-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 12px 24px;
  border-bottom: 1px solid var(--os-border);
  background-color: var(--os-bg-secondary);
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.1);
}

.app-header h3 {
  margin: 0;
  color: var(--os-text-primary);
  font-size: 16px;
  font-weight: 600;
}

.close-button {
  background: none;
  border: none;
  font-size: 20px;
  cursor: pointer;
  color: var(--os-text-secondary);
  padding: 0;
  width: 32px;
  height: 32px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 4px;
  transition: all 0.2s ease;
}

.close-button:hover {
  background-color: var(--os-bg-hover);
  color: var(--os-text-primary);
}

.app-body {
  flex: 1;
  padding: 24px;
  overflow: auto;
  background-color: var(--os-bg-main);
  display: flex;
  align-items: center;
  justify-content: center;
}

.app-footer {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
  padding: 12px 24px;
  border-top: 1px solid var(--os-border);
  background-color: var(--os-bg-secondary);
  box-shadow: 0 -1px 3px rgba(0, 0, 0, 0.1);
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

.primary-button:disabled {
  background-color: var(--os-bg-secondary);
  color: var(--os-text-secondary);
  cursor: not-allowed;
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

/* 预览内容样式 */
.hiprint-printTemplate {
  width: 100%;
  max-width: 800px;
}

.hiprint-printPaper {
  margin: 0 auto;
  background-color: #fff;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
  border-radius: 4px;
  overflow: hidden;
  transition: all 0.3s ease;
}

.hiprint-printPaper:hover {
  box-shadow: 0 6px 16px rgba(0, 0, 0, 0.2);
}

/* 响应式设计 */
@media (max-width: 768px) {
  .app-header,
  .app-footer {
    padding: 10px 16px;
  }

  .app-body {
    padding: 16px;
  }

  .app-footer {
    flex-direction: column;
    align-items: flex-end;
  }

  .app-footer button {
    width: 100%;
    margin-bottom: 8px;
  }

  .app-footer button:last-child {
    margin-bottom: 0;
  }
}
</style>
