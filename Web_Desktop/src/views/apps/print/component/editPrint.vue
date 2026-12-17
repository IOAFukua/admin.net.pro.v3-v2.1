<template>
  <div class="edit-print-app">
    <div class="app-body">
      <HiprintDesign :mode-index="mode" ref="hiprintDesignRef" />
    </div>
    <div class="app-footer">
      <button @click="cancel" class="search-button">取消</button>
      <button @click="submit" class="primary-button">保存模板</button>
    </div>

    <!-- 模板设置弹窗 -->
    <div v-if="state.showDialog2" class="template-dialog">
      <div class="dialog-content">
        <div class="dialog-body">
          <div class="form-group">
            <label>模板名称</label>
            <input v-model="state.ruleForm.name" placeholder="模板名称" />
          </div>
          <div class="form-row">
            <div class="form-group">
              <label>排序</label>
              <input type="number" v-model="state.ruleForm.orderNo" placeholder="排序" />
            </div>
            <div class="form-group">
              <label>状态</label>
              <div class="radio-group">
                <label>
                  <input type="radio" v-model="state.ruleForm.status" :value="1" />
                  启用
                </label>
                <label>
                  <input type="radio" v-model="state.ruleForm.status" :value="2" />
                  禁用
                </label>
              </div>
            </div>
          </div>
          <div class="form-group">
            <label>打印类型</label>
            <div class="radio-group">
              <label>
                <input type="radio" v-model="state.ruleForm.printType" :value="1" />
                浏览器打印
              </label>
              <label>
                <input type="radio" v-model="state.ruleForm.printType" :value="2" />
                客户端打印
              </label>
            </div>
          </div>
          <div class="form-group">
            <label>客户端服务地址</label>
            <input v-model="state.ruleForm.clientServiceAddress" placeholder="客户端服务地址" />
          </div>
          <div class="form-group">
            <label>打印参数</label>
            <textarea v-model="state.ruleForm.printParam" placeholder="请输入打印参数"></textarea>
          </div>
          <div class="form-group">
            <label>备注</label>
            <textarea v-model="state.ruleForm.remark" placeholder="请输入备注内容"></textarea>
          </div>
        </div>
        <div class="dialog-footer">
          <button @click="templateCancel" class="search-button">取消</button>
          <button @click="templateSubmit" class="primary-button">确定</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { reactive, ref, onMounted } from 'vue';
import { useOsWindowsStore } from '/@/stores/os.windows';
import HiprintDesign from './hiprint/index.vue';
import { SysPrintApi } from '/@/api-services/_system/api';
import { UpdatePrintInput } from '/@/api-services/_system/models';
import { getAPI } from '/@/utils/axios-utils';
import { useOsToast } from '/@/composables/useOsToast';

const hiprintDesignRef = ref<InstanceType<typeof HiprintDesign>>();
const toast = useOsToast();
const printApi = getAPI(SysPrintApi);
const windowsStore = useOsWindowsStore();

const mode = ref(0);

const state = reactive({
  ruleForm: {} as UpdatePrintInput,
  showDialog2: false,
});

// 页面初始化
onMounted(async () => {
  // 从窗口参数中获取模板数据
  const currentWindow = windowsStore.windows.find((w) => w.appName === 'print-edit');
  console.log(currentWindow);
  if (currentWindow && currentWindow.windowParams) {
    const { templateName, template } = currentWindow.windowParams;
    if (templateName) {
      try {
        // 加载模板数据
        const response = await printApi.apiSysPrintPrintNameGet(templateName);
        if (response.data.result) {
          state.ruleForm = response.data.result;
          if (state.ruleForm.template) {
            let templateJson = JSON.parse(state.ruleForm.template);
            mode.value = templateJson.panels[0].index;
          }
          loadTemplate();
        }
      } catch (error) {
        console.error('加载模板失败:', error);
        toast.error('加载模板失败');
      }
    } else if (template) {
      // 如果直接提供了模板数据，使用它
      state.ruleForm = template;
      if (state.ruleForm.template) {
        let templateJson = JSON.parse(state.ruleForm.template);
        mode.value = templateJson.panels[0].index;
      }
      loadTemplate();
    }
  }
});

// 加载模板
const loadTemplate = () => {
  if (hiprintDesignRef.value?.hiprintTemplate) {
    hiprintDesignRef.value.hiprintTemplate.clear();
    hiprintDesignRef.value.setPrintDataDemo(state.ruleForm.printDataDemo ?? '{}');
    if (JSON.stringify(state.ruleForm) !== '{}') {
      hiprintDesignRef.value.hiprintTemplate.update(JSON.parse(state.ruleForm.template));
      hiprintDesignRef.value.initPaper();
    }
  }
};

// 取消
const cancel = () => {
  closeWindow();
};

// 提交
const submit = async () => {
  state.showDialog2 = true;
  if (state.ruleForm.orderNo == undefined) state.ruleForm.orderNo = 100;
  if (state.ruleForm.status == undefined) state.ruleForm.status = 1;
  if (state.ruleForm.printType == undefined) state.ruleForm.printType = 1;
};

// 模板设置取消
const templateCancel = () => {
  state.showDialog2 = false;
};

// 模板设置提交
const templateSubmit = async () => {
  if (hiprintDesignRef.value?.hiprintTemplate) {
    let templateJson = hiprintDesignRef.value.hiprintTemplate.getJson();
    templateJson.panels[0].index = hiprintDesignRef.value.mode;
    state.ruleForm.template = JSON.stringify(templateJson);
    const printDataDemo = hiprintDesignRef.value.printDataDemo;
    state.ruleForm.printDataDemo = printDataDemo ?? '{}';
    if (state.ruleForm.id != undefined && state.ruleForm.id > 0) {
      await printApi.apiSysPrintUpdatePost(state.ruleForm);
    } else {
      await printApi.apiSysPrintAddPost(state.ruleForm);
    }
    toast.success('保存成功');
    cancel();
    templateCancel();
  }
};

// 关闭窗口
const closeWindow = () => {
  // 获取当前编辑窗口并关闭
  try {
    // 查找编辑窗口
    const currentWindow = windowsStore.windows.find((w) => w.appName === 'print-edit');
    if (currentWindow) {
      windowsStore.closeWindow(currentWindow.id);
    } else {
      // 如果找不到编辑窗口，关闭第一个窗口
      if (windowsStore.windows.length > 0) {
        windowsStore.closeWindow(windowsStore.windows[0].id);
      }
    }
  } catch (error) {
    console.error('关闭窗口失败:', error);
  }
};
</script>

<style scoped>
.edit-print-app {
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
  overflow: auto;
  background-color: var(--os-bg-main);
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

/* 模板设置弹窗 */
.template-dialog {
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
  background-color: var(--os-bg-main);
  border-radius: 8px;
  width: 600px;
  max-width: 90%;
  max-height: 80%;
  overflow: auto;
  box-shadow: 0 4px 20px rgba(0, 0, 0, 0.15);
  animation: slideIn 0.3s ease;
}

.dialog-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 16px 20px;
  border-bottom: 1px solid var(--os-border);
  background-color: var(--os-bg-secondary);
}

.dialog-header h3 {
  margin: 0;
  color: var(--os-text-primary);
  font-size: 16px;
  font-weight: 600;
}

.dialog-body {
  padding: 20px;
}

.dialog-footer {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
  padding: 16px 20px;
  border-top: 1px solid var(--os-border);
  background-color: var(--os-bg-secondary);
}

/* 表单样式 */
.form-group {
  margin-bottom: 16px;
}

.form-row {
  display: flex;
  gap: 16px;
  margin-bottom: 16px;
}

.form-row .form-group {
  flex: 1;
  margin-bottom: 0;
}

.form-group label {
  display: block;
  margin-bottom: 6px;
  color: var(--os-text-primary);
  font-size: 14px;
  font-weight: 500;
}

.form-group input,
.form-group textarea {
  width: 100%;
  padding: 8px 12px;
  border: 1px solid var(--os-border);
  border-radius: 4px;
  background-color: var(--os-bg-main);
  color: var(--os-text-primary);
  font-size: 14px;
  transition: all 0.2s ease;
}

.form-group input:focus,
.form-group textarea:focus {
  outline: none;
  border-color: var(--os-primary);
  box-shadow: 0 0 0 2px rgba(0, 122, 255, 0.2);
}

.form-group textarea {
  min-height: 80px;
  resize: vertical;
}

.radio-group {
  display: flex;
  gap: 20px;
}

.radio-group label {
  display: flex;
  align-items: center;
  gap: 6px;
  cursor: pointer;
  font-weight: normal;
}

.radio-group input[type='radio'] {
  width: auto;
  margin: 0;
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
@media (max-width: 768px) {
  .app-header,
  .app-footer {
    padding: 10px 16px;
  }

  .form-row {
    flex-direction: column;
    gap: 16px;
  }

  .form-row .form-group {
    margin-bottom: 16px;
  }

  .dialog-content {
    width: 95%;
    max-height: 90%;
  }

  .dialog-header,
  .dialog-body,
  .dialog-footer {
    padding: 12px 16px;
  }
}
</style>
