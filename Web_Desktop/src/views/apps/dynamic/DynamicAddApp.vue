<script setup lang="ts">
import { ref, computed } from 'vue';
import { useOsAppsStore } from '/@/stores/os.apps';
import { useForm } from '/@/composables/useForm';
import type { AppConfig } from '/@/types';

// 导入i18n实例
import i18n from '/@/i18n';

// 使用i18n实例进行国际化
const t = (key: string) => {
  return i18n.global.t(key, { fallback: key });
};

const appsStore = useOsAppsStore();

const props = defineProps<{
  appId: string;
  appName: string;
}>();

const emit = defineEmits(['submit-success']);

// 获取当前App配置
const config = computed<AppConfig | undefined>(() => appsStore.getAppConfig(props.appId));

// 使用表单处理 composable
const {
  formVisible,
  formMode,
  formData,
  loading: formLoading,
  error: formError,
  submitForm,
} = useForm(props.appId, props.appName, config);

// 初始化表单数据
const initAddForm = (columns: any[] = []) => {
  formMode.value = 'add';
  formData.value = {};
  if (config.value?.formFields && config.value.formFields.length > 0) {
    config.value.formFields.forEach((field) => {
      formData.value[field.prop] = field.defaultValue ?? '';
    });
  } else if (columns.length > 0) {
    // 如果没有配置表单字段，根据动态列配置生成表单字段
    columns.forEach((column) => {
      formData.value[column.prop] = '';
    });
  }
  formVisible.value = true;
};

// 提交表单
const handleSubmit = async () => {
  const tableData = ref<any[]>([]);
  const success = await submitForm(tableData);
  if (success) {
    emit('submit-success');
  }
};

defineExpose({
  initAddForm,
});
</script>

<template>
  <div class="dynamic-add-app">
    <div v-if="!config" class="no-config">
      <p>未找到应用配置</p>
    </div>

    <template v-else>
      <!-- 新增表单 -->
      <div v-if="formVisible" class="modal-overlay" @click="formVisible = false">
        <div class="modal modal-lg" @click.stop>
          <div class="modal-header">
            <h3>新增</h3>
            <button class="modal-close" @click="formVisible = false">×</button>
          </div>
          <div class="modal-body">
            <!-- 显示配置的表单字段 -->
            <template v-if="config.formFields && config.formFields.length > 0">
              <template v-for="field in config.formFields" :key="field.prop">
                <div class="form-item">
                  <label>
                    {{ field.label }}
                    <span v-if="field.required" class="required">*</span>
                  </label>
                  <input
                    v-if="field.type === 'input'"
                    v-model="formData[field.prop]"
                    :placeholder="field.placeholder"
                    class="form-input"
                  />
                  <input
                    v-else-if="field.type === 'number'"
                    v-model.number="formData[field.prop]"
                    type="number"
                    class="form-input"
                  />
                  <textarea
                    v-else-if="field.type === 'textarea'"
                    v-model="formData[field.prop]"
                    :placeholder="field.placeholder"
                    class="form-input"
                    rows="3"
                  />
                  <select v-else-if="field.type === 'select'" v-model="formData[field.prop]" class="form-input">
                    <option v-for="opt in field.options" :key="opt.value" :value="opt.value">{{ opt.label }}</option>
                  </select>
                  <input
                    v-else-if="field.type === 'date'"
                    v-model="formData[field.prop]"
                    type="date"
                    class="form-input"
                  />
                  <label v-else-if="field.type === 'switch'" class="switch-label">
                    <input type="checkbox" v-model="formData[field.prop]" />
                    <span class="switch-text">{{ formData[field.prop] ? '是' : '否' }}</span>
                  </label>
                </div>
              </template>
            </template>

            <!-- 如果没有配置表单字段，显示自动生成的表单字段 -->
            <template v-else-if="Object.keys(formData).length > 0">
              <template v-for="(value, key) in formData" :key="key">
                <div class="form-item">
                  <label>{{ t(`form.${key}`) || key }}</label>
                  <input
                    v-model="formData[key]"
                    :placeholder="t(`form.${key}.placeholder`) || `请输入${key}`"
                    class="form-input"
                  />
                </div>
              </template>
            </template>

            <!-- 如果没有表单字段 -->
            <template v-else>
              <div class="no-form-fields">
                <p>没有可编辑的字段</p>
              </div>
            </template>
          </div>
          <div class="modal-footer">
            <button class="btn-secondary" @click="formVisible = false" :disabled="formLoading">取消</button>
            <button class="btn-primary" @click="handleSubmit" :disabled="formLoading">
              <span v-if="formLoading" class="loading-text">处理中...</span>
              <span v-else>确定</span>
            </button>
          </div>
        </div>
      </div>
    </template>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
</style>
