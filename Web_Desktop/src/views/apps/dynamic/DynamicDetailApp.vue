<script setup lang="ts">
import { ref, computed } from 'vue';
import { useOsAppsStore } from '/@/stores/os.apps';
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
  rowData?: any;
}>();

// 获取当前App配置
const config = computed<AppConfig | undefined>(() => appsStore.getAppConfig(props.appId));

// 详情对话框可见性
const dialogVisible = ref(false);
// 详情数据
const detailData = ref<any>({});

// 初始化详情对话框
const initDetailDialog = (rowData: any) => {
  detailData.value = rowData;
  dialogVisible.value = true;
};

// 关闭对话框
const closeDialog = () => {
  dialogVisible.value = false;
};

defineExpose({
  initDetailDialog,
});
</script>

<template>
  <div class="dynamic-detail-app">
    <div v-if="!config" class="no-config">
      <p>未找到应用配置</p>
    </div>

    <template v-else>
      <!-- 详情对话框 -->
      <div v-if="dialogVisible" class="modal-overlay" @click="closeDialog">
        <div class="modal modal-lg" @click.stop>
          <div class="modal-header">
            <h3>详情</h3>
            <button class="modal-close" @click="closeDialog">×</button>
          </div>
          <div class="modal-body">
            <!-- 显示配置的表单字段 -->
            <template v-if="config.formFields && config.formFields.length > 0">
              <template v-for="field in config.formFields" :key="field.prop">
                <div class="form-item">
                  <label>{{ field.label }}</label>
                  <div class="form-value">
                    {{ detailData[field.prop] || '-' }}
                  </div>
                </div>
              </template>
            </template>

            <!-- 如果没有配置表单字段，显示自动生成的字段 -->
            <template v-else-if="Object.keys(detailData).length > 0">
              <template v-for="(value, key) in detailData" :key="key">
                <div class="form-item">
                  <label>{{ t(`form.${key}`) || key }}</label>
                  <div class="form-value">
                    {{ value || '-' }}
                  </div>
                </div>
              </template>
            </template>

            <!-- 如果没有数据 -->
            <template v-else>
              <div class="no-data">
                <p>没有详细数据</p>
              </div>
            </template>
          </div>
          <div class="modal-footer">
            <button class="btn-secondary" @click="closeDialog">关闭</button>
          </div>
        </div>
      </div>
    </template>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

.no-data {
  text-align: center;
  padding: 40px 20px;
  color: var(--os-text-secondary);
}
</style>
