<script setup lang="ts">
import { computed, watch, ref, reactive } from 'vue';
import { useForm } from '/@/composables/useForm';
import OsSelect from './OsSelect.vue';
import OsDatePicker from './OsDatePicker.vue';
import type { FormFieldConfig, DetailTableConfig } from '/@/types';

interface Props {
  visible: boolean;
  title: string;
  type: 'add' | 'edit' | 'approve' | 'view';
  formFields?: FormFieldConfig[];
  detailTables?: DetailTableConfig[];
  initialData?: any;
}

const props = withDefaults(defineProps<Props>(), {
  formFields: () => [],
  detailTables: () => [],
});
const emit = defineEmits(['close', 'submit']);

const fieldOptions = reactive<Record<string, { label: string; value: any }[]>>({});
const fieldLoading = reactive<Record<string, boolean>>({});

async function loadFieldOptions(field: FormFieldConfig) {
  if (!field.optionsLoader) return;
  if (fieldOptions[field.key]) return;

  fieldLoading[field.key] = true;
  try {
    const options = await field.optionsLoader();
    fieldOptions[field.key] = options;
  } catch (e) {
    console.error('Failed to load options for', field.key, e);
  } finally {
    fieldLoading[field.key] = false;
  }
}

function getFieldOptions(field: FormFieldConfig) {
  if (field.options) return field.options;
  return fieldOptions[field.key] || [];
}

function getDisplayValue(item: any, key: string) {
  const value = item[key];
  if (value === null || value === undefined) return '-';
  return value;
}

const {
  formData,
  errors,
  loading,
  detailTableData,
  validate,
  validateDetailItem,
  reset,
  initFormData,
  addDetailItem,
  editDetailItem,
  deleteDetailItem,
  saveDetailItem,
} = useForm({
  fields: props.formFields,
  detailTables: props.detailTables,
  initialData: props.initialData,
});

const dialogTitle = computed(() => {
  let prefix = '';
  switch (props.type) {
    case 'add':
      prefix = '新增';
      break;
    case 'edit':
      prefix = '编辑';
      break;
    case 'approve':
      prefix = '审批';
      break;
    case 'view':
      prefix = '查看';
      break;
    case 'print':
      prefix = '打印预览';
      break;
  }
  return prefix ? `${prefix} - ${props.title}` : props.title;
});

const isViewMode = computed(() => props.type === 'view' || props.type === 'print');

const currentDetailTable = ref<DetailTableConfig | null>(null);
const currentDetailTableKey = ref<string>('');

function openAddDetailDialog(table: DetailTableConfig) {
  currentDetailTable.value = table;
  currentDetailTableKey.value = table.key;
  addDetailItem(table.key);
}

function openEditDetailDialog(table: DetailTableConfig, index: number) {
  currentDetailTable.value = table;
  currentDetailTableKey.value = table.key;
  editDetailItem(table.key, index);
}

function handleSaveDetailItem() {
  const result = saveDetailItem(currentDetailTableKey.value);
  if (result) {
    currentDetailTable.value = null;
  }
}

function handleCloseDetailDialog() {
  const tableData = detailTableData[currentDetailTableKey.value];
  if (tableData) {
    tableData.dialogVisible = false;
  }
  currentDetailTable.value = null;
  currentDetailTableKey.value = '';
}

function handleSubmit() {
  if (!isViewMode.value && props.type !== 'approve' && !validate()) {
    return;
  }

  const submitData: any = { ...formData };
  props.detailTables?.forEach((table) => {
    submitData[table.key] = detailTableData[table.key]?.items || [];
  });

  emit('submit', submitData);
  handleClose();
}

function handleClose() {
  emit('close');
  currentDetailTable.value = null;
  currentDetailTableKey.value = '';
}

watch(
  () => props.initialData,
  async (newVal) => {
    if (props.visible && newVal) {
      initFormData(newVal);
    }
  },
  { deep: true }
);

watch(
  () => props.visible,
  async (newVal) => {
    if (newVal) {
      initFormData(props.initialData);
      const allFields = [...props.formFields];
      props.detailTables?.forEach((table) => allFields.push(...table.formFields));
      for (const field of allFields) {
        if (field.optionsLoader) await loadFieldOptions(field);
      }
    }
  }
);
</script>

<template>
  <div v-if="visible" class="modal-overlay" @click.self="handleClose">
    <div class="modal-content">
      <div class="modal-header">
        <div class="modal-title">{{ dialogTitle }}</div>
        <div class="modal-close" @click="handleClose">×</div>
      </div>
      <div class="modal-body">
        <div v-if="type === 'approve'" class="approve-content">
          <p>请确认审批此记录？</p>
          <div v-if="initialData" class="approve-data">
            <div v-for="(value, key) in initialData" :key="key" class="data-item">
              <span class="data-key">{{ key }}:</span>
              <span class="data-value">{{ value }}</span>
            </div>
          </div>
        </div>
        <div v-else>
          <!-- 主表表单 -->
          <div v-if="formFields.length" class="form-content">
            <div v-for="field in formFields" :key="field.key" class="form-field">
              <label class="form-label">
                {{ field.label }}
                <span v-if="!isViewMode && field.required" class="required">*</span>
              </label>

              <!-- 视图模式 -->
              <div v-if="isViewMode" class="form-value">
                {{ formData[field.key] }}
              </div>

              <!-- 编辑模式 -->
              <template v-else>
                <!-- Input -->
                <input
                  v-if="field.type === 'input'"
                  v-model="formData[field.key]"
                  :placeholder="field.placeholder || `请输入${field.label}`"
                  :disabled="field.disabled"
                  class="form-input"
                  :class="{ 'has-error': errors[field.key] }"
                />

                <!-- Textarea -->
                <textarea
                  v-else-if="field.type === 'textarea'"
                  v-model="formData[field.key]"
                  :placeholder="field.placeholder || `请输入${field.label}`"
                  :disabled="field.disabled"
                  class="form-textarea"
                  :class="{ 'has-error': errors[field.key] }"
                  rows="4"
                />

                <!-- Select (OsSelect) -->
                <OsSelect
                  v-else-if="field.type === 'select'"
                  v-model="formData[field.key]"
                  :options="getFieldOptions(field)"
                  :placeholder="field.placeholder || `请选择${field.label}`"
                  :disabled="field.disabled"
                  :loading="fieldLoading[field.key]"
                  :class="{ 'has-error': errors[field.key] }"
                />

                <!-- Number -->
                <input
                  v-else-if="field.type === 'number'"
                  v-model.number="formData[field.key]"
                  type="number"
                  :placeholder="field.placeholder || `请输入${field.label}`"
                  :disabled="field.disabled"
                  class="form-input"
                  :class="{ 'has-error': errors[field.key] }"
                />

                <!-- Date (OsDatePicker) -->
                <OsDatePicker
                  v-else-if="field.type === 'date'"
                  v-model="formData[field.key]"
                  :disabled="field.disabled"
                  :class="{ 'has-error': errors[field.key] }"
                />

                <!-- Error message -->
                <span v-if="errors[field.key]" class="error-message">
                  {{ errors[field.key] }}
                </span>
              </template>
            </div>
          </div>

          <!-- 子表区域 -->
          <div v-for="table in detailTables" :key="table.key" class="detail-table-section">
            <div class="detail-table-header">
              <h4>{{ table.title }}</h4>
              <div v-if="!isViewMode" class="action-btn btn-icon btn-primary" @click="openAddDetailDialog(table)">
                新增
              </div>
            </div>

            <div v-if="!detailTableData[table.key]?.items?.length" class="detail-table-empty">暂无数据</div>

            <div v-else class="detail-table-wrapper">
              <table class="detail-table">
                <thead>
                  <tr>
                    <th v-for="col in table.tableColumns" :key="col.key">{{ col.label }}</th>
                    <th v-if="!isViewMode" width="120">操作</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="(item, index) in detailTableData[table.key].items" :key="index">
                    <td v-for="col in table.tableColumns" :key="col.key">
                      {{ getDisplayValue(item, col.key) }}
                    </td>
                    <td v-if="!isViewMode">
                      <div class="detail-table-actions">
                        <div class="btn-icon btn-secondary" @click="openEditDetailDialog(table, index)">编辑</div>
                        <div class="btn-icon btn-danger" @click="deleteDetailItem(table.key, index)">删除</div>
                      </div>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
        </div>
      </div>
      <div class="modal-footer">
        <div class="btn-icon btn-secondary" @click="handleClose">
          {{ isViewMode ? '关闭' : '取消' }}
        </div>
        <div v-if="!isViewMode" class="btn-icon btn-primary" @click="handleSubmit" :class="{ disabled: loading }">
          {{ loading ? '提交中...' : type === 'approve' ? '确认审批' : '确认' }}
        </div>
      </div>
    </div>

    <!-- 子表项编辑对话框 -->
    <div v-if="currentDetailTable" class="modal-overlay" @click.self="handleCloseDetailDialog">
      <div class="modal-content detail-dialog">
        <div class="modal-header">
          <div class="modal-title">{{ currentDetailTable.title }}</div>
          <div class="modal-close" @click="handleCloseDetailDialog">×</div>
        </div>
        <div class="modal-body">
          <div class="form-content">
            <div
              v-for="field in currentDetailTable.formFields"
              :key="field.key"
              :class="['form-field', { 'full-width': field.type === 'textarea' }]"
            >
              <label class="form-label">
                {{ field.label }}
                <span v-if="field.required" class="required">*</span>
              </label>

              <!-- Input -->
              <input
                v-if="field.type === 'input'"
                v-model="detailTableData[currentDetailTableKey.value].currentItem[field.key]"
                :placeholder="field.placeholder || `请输入${field.label}`"
                :disabled="field.disabled"
                class="form-input"
                :class="{ 'has-error': detailTableData[currentDetailTableKey.value].errors[field.key] }"
              />

              <!-- Textarea -->
              <textarea
                v-else-if="field.type === 'textarea'"
                v-model="detailTableData[currentDetailTableKey.value].currentItem[field.key]"
                :placeholder="field.placeholder || `请输入${field.label}`"
                :disabled="field.disabled"
                class="form-textarea"
                :class="{ 'has-error': detailTableData[currentDetailTableKey.value].errors[field.key] }"
                rows="4"
              />

              <!-- Select -->
              <OsSelect
                v-else-if="field.type === 'select'"
                v-model="detailTableData[currentDetailTableKey.value].currentItem[field.key]"
                :options="getFieldOptions(field)"
                :placeholder="field.placeholder || `请选择${field.label}`"
                :disabled="field.disabled"
                :loading="fieldLoading[field.key]"
                :class="{ 'has-error': detailTableData[currentDetailTableKey.value].errors[field.key] }"
              />

              <!-- Number -->
              <input
                v-else-if="field.type === 'number'"
                v-model.number="detailTableData[currentDetailTableKey.value].currentItem[field.key]"
                type="number"
                :placeholder="field.placeholder || `请输入${field.label}`"
                :disabled="field.disabled"
                class="form-input"
                :class="{ 'has-error': detailTableData[currentDetailTableKey.value].errors[field.key] }"
              />

              <!-- Date -->
              <OsDatePicker
                v-else-if="field.type === 'date'"
                v-model="detailTableData[currentDetailTableKey.value].currentItem[field.key]"
                :disabled="field.disabled"
                :class="{ 'has-error': detailTableData[currentDetailTableKey.value].errors[field.key] }"
              />

              <!-- Error message -->
              <span v-if="detailTableData[currentDetailTableKey.value].errors[field.key]" class="error-message">
                {{ detailTableData[currentDetailTableKey.value].errors[field.key] }}
              </span>
            </div>
          </div>
        </div>
        <div class="modal-footer">
          <div class="btn-icon" @click="handleCloseDetailDialog">取消</div>
          <div class="btn-icon btn-primary" @click="handleSaveDetailItem">确认</div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/app.css';

.modal-overlay {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.3);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 999;
  backdrop-filter: blur(8px);
}

.modal-content {
  background: var(--os-glass-bg);
  width: 100%;
  max-width: 100%;
  height: 100%;
  max-height: 100%;
  border-radius: 0;
  padding: var(--os-space-lg);
  display: flex;
  flex-direction: column;
  box-shadow: none;
  border: none;
}

.detail-dialog {
  max-width: 450px;
}

.modal-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 16px;
  border-bottom: 1px solid var(--os-glass-border-light);
}

.modal-title {
  font-size: 16px;
  font-weight: 600;
  color: var(--os-text-primary);
}

.modal-close {
  background: none;
  border: none;
  font-size: 20px;
  color: var(--os-text-secondary);
  cursor: pointer;
  padding: 0;
  width: 28px;
  height: 28px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 6px;
  transition: all var(--os-transition-fast);
}

.modal-close:hover {
  background: rgba(255, 255, 255, 0.1);
  color: var(--os-text-primary);
}

.modal-body {
  padding: 16px;
  overflow-y: auto;
  flex: 1;
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 8px;
  padding: 16px;
  border-top: 1px solid var(--os-glass-border-light);
}

.approve-content {
  text-align: center;
}

.approve-content p {
  color: var(--os-text-secondary);
  margin-bottom: 20px;
}

.approve-data {
  background: rgba(255, 255, 255, 0.05);
  border-radius: 8px;
  padding: 16px;
  text-align: left;
}

.data-item {
  display: flex;
  gap: 8px;
  padding: 4px 0;
}

.data-key {
  color: var(--os-text-secondary);
  min-width: 100px;
}

.data-value {
  color: var(--os-text-primary);
  flex: 1;
}

.form-content {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.form-field {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.form-label {
  font-size: var(--os-font-size-xs-plus);
  color: var(--os-text-secondary);
  display: flex;
  align-items: center;
  gap: 4px;
  font-family: var(--os-font-sans);
}

.required {
  color: var(--os-danger);
}

.form-input,
.form-textarea {
  padding: 8px 12px;
  border: 1px solid var(--os-glass-border-light);
  border-radius: 8px;
  background: var(--os-glass-bg);
  color: var(--os-text-primary);
  font-size: var(--os-font-size-xs-plus);
  outline: none;
  transition: all var(--os-transition-fast);
  font-family: var(--os-font-sans);
}

.form-input:focus,
.form-textarea:focus {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 3px rgba(26, 125, 255, 0.1);
}

.form-input.has-error,
.form-textarea.has-error {
  border-color: var(--os-danger);
}

.form-input:disabled,
.form-textarea:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.form-value {
  padding: 8px 12px;
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-md);
  background: rgba(255, 255, 255, 0.05);
  color: var(--os-text-primary);
  font-size: var(--os-font-size-xs-plus);
  min-height: 36px;
  display: flex;
  align-items: center;
}

.error-message {
  color: var(--os-danger);
  font-size: 13px;
}

/* 子表样式 */
.detail-table-section {
  margin-top: 24px;
  padding-top: 24px;
  border-top: 1px solid var(--os-glass-border-light);
}

.detail-table-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 16px;
}

.detail-table-header h4 {
  margin: 0;
  font-size: var(--os-font-size-xs-plus);
  font-weight: 600;
  color: var(--os-text-primary);
  font-family: var(--os-font-sans);
}

.detail-table-empty {
  padding: 32px;
  text-align: center;
  color: var(--os-text-tertiary);
  font-size: var(--os-font-size-xs-plus);
}

.detail-table-wrapper {
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border-light);
  border-radius: 12px;
  overflow: hidden;
}

.detail-table {
  width: 100%;
  border-collapse: collapse;
  font-size: var(--os-font-size-xs-plus);
  font-family: var(--os-font-sans);
}

.detail-table th {
  padding: var(--os-space-sm) var(--os-space-md);
  text-align: left;
  font-weight: 500;
  color: var(--os-text-primary);
  background: rgba(255, 255, 255, 0.05);
  border-bottom: 1px solid var(--os-glass-border);
  font-family: var(--os-font-sans);
  font-size: var(--os-font-size-xs-plus);
}

.detail-table td {
  padding: var(--os-space-sm) var(--os-space-md);
  color: var(--os-text-secondary);
  border-bottom: 1px solid var(--os-glass-border-light);
  font-family: var(--os-font-sans);
  font-size: 11px;
}

.detail-table-actions {
  display: flex;
  gap: 8px;
}

/* 按钮样式 */
.btn-icon {
  padding: 4px 8px;
  border: 1px solid var(--os-glass-border);
  border-radius: 6px;
  background: var(--os-glass-bg);
  color: var(--os-text-primary);
  cursor: pointer;
  font-size: 13px;
  transition: all 0.2s ease;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 4px;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.05);
  font-family: var(--os-font-sans);
}

.btn-icon:hover {
  background: rgba(255, 255, 255, 0.1);
  color: var(--os-text-primary);
}

.btn-icon.btn-primary {
  background: var(--os-accent-blue);
  color: white;
  border-color: var(--os-accent-blue);
}

.btn-icon.btn-primary:hover {
  background: #1a7dff;
  border-color: #1a7dff;
}

.btn-icon.btn-secondary {
  background: transparent;
  color: var(--os-text-secondary);
  border-color: var(--os-glass-border-light);
}

.btn-icon.btn-secondary:hover {
  background: rgba(255, 255, 255, 0.1);
  color: var(--os-text-primary);
}

.btn-icon.btn-danger {
  background: var(--os-danger);
  color: white;
  border-color: var(--os-danger);
}

.btn-icon.btn-danger:hover {
  background: #ff4d4f;
  border-color: #ff4d4f;
}

.btn-icon.disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.btn-icon.disabled:hover {
  background: var(--os-glass-bg);
  color: var(--os-text-secondary);
  border-color: var(--os-glass-border-light);
}

@media print {
  body * {
    visibility: hidden;
  }

  .modal-overlay,
  .modal-overlay * {
    visibility: visible;
  }

  .modal-overlay {
    position: fixed;
    top: 0;
    left: 0;
    right: 0;
    bottom: 0;
    background: white;
    display: flex;
    align-items: flex-start;
    justify-content: center;
    padding: 20px;
    z-index: 9999;
  }

  .modal-content {
    background: white;
    color: black;
    border: 1px solid #ccc;
    box-shadow: none;
    max-height: none;
    height: auto;
    width: 100%;
    max-width: 800px;
  }

  .modal-header {
    border-bottom: 1px solid #ccc;
  }

  .modal-title {
    color: black;
  }

  .modal-close {
    display: none;
  }

  .modal-body {
    color: black;
  }

  .form-label {
    color: #333;
  }

  .form-value,
  .form-input,
  .form-textarea {
    color: black;
    border-color: #ccc;
    background: white;
  }

  .detail-table th,
  .detail-table td {
    color: black;
    border-color: #ccc;
  }

  .modal-footer {
    display: none;
  }

  .detail-table-section {
    border-top-color: #ccc;
  }
}
</style>
