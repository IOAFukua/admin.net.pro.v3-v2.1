<template>
  <div class="dynamic-print-app">
    <div class="preview-dialog" v-show="state.dialogVisible">
      <div class="modal-overlay" @click="hideDialog">
        <div class="modal modal-lg" @click.stop>
          <div class="modal-header">
            <h3>{{ props.title }}</h3>
            <button class="modal-close" @click="hideDialog">×</button>
          </div>
          <div id="preview_content" ref="previewContentRef"></div>
          <div class="modal-footer">
            <button @click="print" class="primary-button">直接打印</button>
            <button @click="toPdf" class="primary-button">导出PDF</button>
            <button @click="hideDialog" class="search-button">关闭</button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { nextTick, reactive, ref } from 'vue';

// 父级传递来的参数
var props = defineProps({
  title: {
    type: String,
    default: '打印预览',
  },
});

const state = reactive({
  dialogVisible: false,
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

const showDialog = (
  hiprintTemplate: any,
  printData = {},
  width = 210,
  printType = 1,
  printParam = { printer: '', title: '', color: false, copies: 1 }
) => {
  state.dialogVisible = true;
  state.width = width;
  state.hiprintTemplate = hiprintTemplate;
  state.printData = printData;
  state.printParam = printParam;
  state.printType = printType;
  nextTick(() => {
    while (previewContentRef.value?.firstChild) {
      previewContentRef.value.removeChild(previewContentRef.value.firstChild);
    }
    const newHtml = hiprintTemplate.getHtml(printData);
    previewContentRef.value.appendChild(newHtml[0]);
  });
};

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

const toPdf = () => {
  state.hiprintTemplate.toPdf(state.printData, 'PDF文件');
};

const hideDialog = () => {
  state.dialogVisible = false;
};

defineExpose({ showDialog });
</script>

<style scoped>
.preview-dialog {
  .modal {
    display: flex;
    flex-direction: column;
    width: auto;

    .modal-body {
      background-color: var(--os-bg-main);
    }
  }

  .hiprint-printTemplate .hiprint-printPanel {
    display: grid;
    grid-template-columns: 1fr;
    gap: 24px;

    .hiprint-printPaper {
      margin: auto;
      background-color: #fff;
      box-shadow: 5px 5px 10px 0px rgb(78, 78, 78);
    }
  }
}
</style>
