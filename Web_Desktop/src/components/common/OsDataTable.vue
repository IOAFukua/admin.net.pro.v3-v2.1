<script setup lang="ts">
import { ref, computed, reactive, onMounted, watch } from 'vue';
import OsPagination from './OsPagination.vue';
import OsDataDialog from './OsDataDialog.vue';
import { useDataTable } from '/@/composables/useDataTable';
import type { DataModuleConfig, FilterConfig } from '/@/types';
import { usePermission } from '/@/composables/usePermission';

interface Props {
  moduleConfig: DataModuleConfig;
}

const props = defineProps<Props>();

const { hasPermission } = usePermission();

// 搜索区域折叠状态
const searchCollapsed = ref(true);

// 动态 filter options
const filterOptions = reactive<Record<string, { label: string; value: any }[]>>({});
const filterLoading = reactive<Record<string, boolean>>({});

// 动态 search options
const searchOptions = reactive<Record<string, { label: string; value: any }[]>>({});
const searchLoading = reactive<Record<string, boolean>>({});

async function loadFilterOptions(filter: FilterConfig) {
  if (!filter.optionsLoader) return;
  if (filterOptions[filter.key]) return;

  filterLoading[filter.key] = true;
  try {
    const options = await filter.optionsLoader();
    filterOptions[filter.key] = options;
  } catch (e) {
    console.error('Failed to load options for filter', filter.key, e);
  } finally {
    filterLoading[filter.key] = false;
  }
}

async function loadSearchOptions(field: any) {
  if (!field.optionsLoader) return;
  if (searchOptions[field.key]) return;

  searchLoading[field.key] = true;
  try {
    const options = await field.optionsLoader();
    searchOptions[field.key] = options;
  } catch (e) {
    console.error('Failed to load options for search field', field.key, e);
  } finally {
    searchLoading[field.key] = false;
  }
}

function getFilterOptions(filter: FilterConfig) {
  if (filter.options) return filter.options;
  return filterOptions[filter.key] || [];
}

function getSearchOptions(field: any) {
  if (field.options) return field.options;
  return searchOptions[field.key] || [];
}

// 安全的配置访问
const safeConfig = computed(() => props.moduleConfig || {});
const safeTitle = computed(() => safeConfig.value.title || '');
const safeTableColumns = computed(() => safeConfig.value.tableColumns || []);
const safeSearchFields = computed(() => safeConfig.value.searchFields || []);
const safeFilters = computed(() => safeConfig.value.filters || []);
const safeOperations = computed(() => {
  const ops = safeConfig.value.operations || {};
  const perm = safeConfig.value.perm;

  return {
    view: ops.view && (!perm || hasPermission(`${perm}/detail`)),
    add: ops.add && (!perm || hasPermission(`${perm}/add`)),
    edit: ops.edit && (!perm || hasPermission(`${perm}/update`)),
    delete: ops.delete && (!perm || hasPermission(`${perm}/delete`)),
    approve: ops.approve && (!perm || hasPermission(`${perm}/approve`)),
    print: ops.print && (!perm || hasPermission(`${perm}/print`)),
    custom: ops.custom,
  };
});
const safeFormFields = computed(() => safeConfig.value.formFields || []);
const safeDetailTables = computed(() => safeConfig.value.detailTables || []);

const operationColumnWidth = computed(() => {
  const ops = safeOperations.value;
  let count = 0;
  if (ops.print) count++;
  if (ops.view) count++;
  if (ops.edit) count++;
  if (ops.approve) count++;
  if (ops.delete) count++;
  if (ops.custom && ops.custom.length > 0) count += ops.custom.length;

  if (count === 0) return 0;
  const baseWidth = 52;
  const minWidth = 120;
  const maxWidth = 400;
  const calculatedWidth = count * baseWidth;

  return Math.min(Math.max(calculatedWidth, minWidth), maxWidth);
});

// 加载 filter options 和 search options
onMounted(() => {
  safeFilters.value.forEach((filter) => {
    if (filter.optionsLoader) {
      loadFilterOptions(filter);
    }
  });

  safeSearchFields.value.forEach((field) => {
    if (field.optionsLoader) {
      loadSearchOptions(field);
    }
  });
});

watch(
  safeFilters,
  (newFilters) => {
    newFilters.forEach((filter) => {
      if (filter.optionsLoader && !filterOptions[filter.key]) {
        loadFilterOptions(filter);
      }
    });
  },
  { immediate: true }
);

watch(
  safeSearchFields,
  (newFields) => {
    newFields.forEach((field) => {
      if (field.optionsLoader && !searchOptions[field.key]) {
        loadSearchOptions(field);
      }
    });
  },
  { immediate: true }
);

const {
  loading,
  tableData,
  total,
  currentPage,
  pageSize,
  searchForm,
  filterValues,
  dialogVisible,
  dialogType,
  dialogData,
  search,
  reset,
  exportData,
  handlePageChange,
  handlePageSizeChange,
  handleFilterChange,
  getDisplayValue,
  handleAdd,
  handleEdit,
  handleView,
  handlePrint,
  handleApprove,
  handleDelete,
  handleSubmit,
  handleDialogClose,
} = useDataTable({ moduleConfig: props.moduleConfig });

const showOperationColumn = computed(() => {
  const ops = safeOperations.value;
  return ops.view || ops.edit || ops.delete || ops.approve || ops.custom;
});

// 获取标签颜色类
const getTagClass = (isTagConfig: any, value: any, row: any): string => {
  // 如果是函数，调用它获取颜色或布尔值
  if (typeof isTagConfig === 'function') {
    try {
      const result = isTagConfig(value, row);
      if (typeof result === 'string') {
        return `tag-${result}`;
      } else if (result) {
        return value === 1 || value === 'Normal' ? 'tag-success' : 'tag-warning';
      }
    } catch (e) {
      return '';
    }
  }

  // 如果是布尔值，用默认颜色
  if (isTagConfig) {
    return value === 1 || value === 'Normal' ? 'tag-success' : 'tag-warning';
  }

  return '';
};
</script>

<template>
  <div class="os-data-table">
    <div class="component-header" v-if="!dialogVisible">
      <div class="header-top">
        <div class="header-left">
          <h2>{{ safeTitle }}</h2>
          <button v-if="safeSearchFields.length > 0" class="btn-collapse" @click="searchCollapsed = !searchCollapsed">
            {{ searchCollapsed ? '展开搜索' : '收起搜索' }}
            <span :class="{ collapsed: searchCollapsed }">▼</span>
          </button>
        </div>
        <div class="header-actions">
          <button v-if="safeConfig.exportConfig?.enabled" class="btn-icon btn-secondary" @click="exportData">
            导出
          </button>
          <button v-if="safeOperations.add" class="btn-icon btn-primary" @click="handleAdd">新增{{ safeTitle }}</button>
        </div>
      </div>
      <transition name="search-collapse">
        <div v-if="!searchCollapsed && safeSearchFields.length > 0" class="header-search">
          <div class="search-inputs">
            <div v-for="(field, index) in safeSearchFields" :key="field?.key || `field-${index}`" class="search-item">
              <label>{{ field?.label }}</label>
              <input
                v-if="field?.key && (!field.type || field.type === 'input')"
                v-model="searchForm[field.key]"
                :placeholder="`请输入${field?.label}`"
              />
              <select
                v-else-if="field?.key && field.type === 'select'"
                class="filter-select"
                v-model="searchForm[field.key]"
              >
                <option :value="''">请选择{{ field?.label }}</option>
                <option
                  v-for="(option, optIndex) in getSearchOptions(field)"
                  :key="option?.value || `opt-${optIndex}`"
                  :value="option?.value"
                >
                  {{ option?.label }}
                </option>
              </select>
            </div>
          </div>
          <div class="search-buttons">
            <button class="btn-icon btn-primary" @click="search">搜索</button>
            <button class="btn-icon btn-secondary" @click="reset">重置</button>
          </div>
        </div>
      </transition>
    </div>

    <div v-if="safeFilters.length > 0 && !dialogVisible" class="filter-bar">
      <div v-for="(filter, index) in safeFilters" :key="filter?.key || `filter-${index}`" class="filter-section">
        <label>{{ filter?.label }}</label>
        <div v-if="filter?.type === 'button-group'" class="filter-buttons">
          <button
            v-for="(option, optIndex) in getFilterOptions(filter)"
            :key="option?.value || `option-${optIndex}`"
            class="filter-button"
            :class="{ active: filterValues[filter.key] === option.value }"
            @click="handleFilterChange(filter.key, option.value)"
          >
            {{ option?.label }}
          </button>
        </div>
        <select
          v-else-if="filter?.type === 'select'"
          class="filter-select"
          :value="filterValues[filter.key]"
          @change="(e: any) => handleFilterChange(filter.key, e.target.value)"
        >
          <option
            v-for="(option, optIndex) in getFilterOptions(filter)"
            :key="option?.value || `option-${optIndex}`"
            :value="option?.value"
          >
            {{ option?.label }}
          </option>
        </select>
      </div>
    </div>
    <div class="table-container">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!tableData.length" class="empty">
        <p>暂无{{ safeTitle }}数据</p>
      </div>
      <div v-else class="table-wrapper" v-if="!dialogVisible">
        <table class="os-table fixed-header">
          <thead>
            <tr>
              <th
                v-for="(column, index) in safeTableColumns"
                :key="column?.key || `col-${index}`"
                :style="column?.width ? { width: `${column.width}px`, minWidth: `${column.width}px` } : {}"
              >
                {{ column?.label }}
              </th>
              <th v-if="showOperationColumn" :style="{ width: `${operationColumnWidth}px` }">操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="(item, index) in tableData" :key="item?.id || `row-${index}`" class="table-row">
              <td
                v-for="(column, colIndex) in safeTableColumns"
                :key="column?.key || `col-${colIndex}`"
                :style="column?.width ? { width: `${column.width}px`, minWidth: `${column.width}px` } : {}"
              >
                <span v-if="column?.isTag" class="tag" :class="getTagClass(column.isTag, item?.[column.key], item)">
                  {{ getDisplayValue(item, column) }}
                </span>
                <span v-else>
                  {{ getDisplayValue(item, column) }}
                </span>
              </td>
              <td v-if="showOperationColumn" :style="{ width: `${operationColumnWidth}px` }">
                <div class="table-actions">
                  <button
                    v-if="safeOperations.print"
                    class="btn-icon btn-secondary"
                    @click="handlePrint(safeTitle, item)"
                  >
                    打印
                  </button>
                  <button v-if="safeOperations.view" class="btn-icon btn-secondary" @click="handleView(item)">
                    查看
                  </button>
                  <button v-if="safeOperations.edit" class="btn-icon btn-primary" @click="handleEdit(item)">
                    编辑
                  </button>
                  <button
                    v-if="safeOperations.custom"
                    v-for="(customOp, opIndex) in safeOperations.custom || []"
                    :key="customOp?.key || `op-${opIndex}`"
                    class="btn-icon btn-secondary"
                    @click="customOp?.action?.(item)"
                  >
                    {{ customOp?.label }}
                  </button>
                  <button v-if="safeOperations.delete" class="btn-icon btn-danger" @click="handleDelete(item)">
                    删除
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
        <OsPagination
          :total="total"
          :pageSize="pageSize"
          :currentPage="currentPage"
          @update:currentPage="handlePageChange"
        />
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
@import '/@/styles/table.css';

.component-header {
  display: flex;
  flex-direction: column;
  gap: 16px;
  margin-bottom: 12px;
  padding: 16px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border-light);
  border-radius: 12px;
}

.component-header .header-top {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 16px;
}

.component-header .header-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.component-header .header-top h2 {
  margin: 0;
  font-size: 16px;
  font-weight: 600;
  color: var(--os-text-primary);
}

.btn-collapse {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 4px 10px;
  font-size: 13px;
  border: none;
  background: transparent;
  color: var(--os-text-secondary);
  cursor: pointer;
  border-radius: 6px;
  transition: all var(--os-transition-fast);
}

.btn-collapse:hover {
  background: rgba(255, 255, 255, 0.1);
  color: var(--os-text-primary);
}

.btn-collapse span {
  font-size: 10px;
  transition: transform var(--os-transition-fast);
}

.btn-collapse span.collapsed {
  transform: rotate(-90deg);
}

.component-header .header-actions {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
  align-items: center;
}

.component-header .header-search {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 16px;
  flex-wrap: wrap;
}

.component-header .search-inputs {
  display: flex;
  gap: 16px;
  flex-wrap: wrap;
}

.component-header .search-item {
  display: flex;
  align-items: center;
  gap: 8px;
}

.component-header .search-item label {
  font-size: var(--os-font-size-xs-plus);
  color: var(--os-text-secondary);
  white-space: nowrap;
  font-family: var(--os-font-sans);
}

.component-header .search-item input {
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

.component-header .search-item input:focus {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 3px rgba(26, 125, 255, 0.1);
}

.component-header .search-buttons {
  display: flex;
  gap: 8px;
}

/* 搜索区域折叠过渡 */
.search-collapse-enter-active,
.search-collapse-leave-active {
  transition: all 0.3s ease;
  overflow: hidden;
}

.search-collapse-enter-from,
.search-collapse-leave-to {
  opacity: 0;
  transform: translateY(-10px);
  max-height: 0;
}

.search-collapse-enter-to,
.search-collapse-leave-from {
  opacity: 1;
  transform: translateY(0);
  max-height: 200px;
}

.search-bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 12px;
  padding: 16px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border-light);
  border-radius: 12px;
}

.search-inputs {
  display: flex;
  gap: 16px;
  flex-wrap: wrap;
}

.search-item {
  display: flex;
  align-items: center;
  gap: 8px;
}

.search-item label {
  font-size: var(--os-font-size-xs-plus);
  color: var(--os-text-secondary);
  white-space: nowrap;
  font-family: var(--os-font-sans);
}

.search-item input {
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

.search-item input:focus {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 3px rgba(26, 125, 255, 0.1);
}

.search-buttons {
  display: flex;
  gap: 8px;
}

.filter-bar {
  display: flex;
  gap: 24px;
  margin-bottom: 20px;
  padding: 16px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border-light);
  border-radius: 12px;
  flex-wrap: wrap;
}

.filter-section {
  display: flex;
  align-items: center;
  gap: 12px;
}

.filter-section label {
  font-size: var(--os-font-size-xs-plus);
  color: var(--os-text-secondary);
  white-space: nowrap;
  font-family: var(--os-font-sans);
}

.filter-buttons {
  display: flex;
  gap: 8px;
}

.filter-button {
  padding: 6px 16px;
  border: 1px solid var(--os-glass-border-light);
  border-radius: 6px;
  background: var(--os-glass-bg);
  color: var(--os-text-secondary);
  cursor: pointer;
  font-size: var(--os-font-size-xs-plus);
  transition: all var(--os-transition-fast);
  font-family: var(--os-font-sans);
}

.filter-button:hover {
  background: rgba(255, 255, 255, 0.1);
  color: var(--os-text-primary);
}

.filter-button.active {
  background: var(--os-accent-blue);
  color: white;
  border-color: var(--os-accent-blue);
}

.filter-select {
  padding: 8px 12px;
  border: 1px solid var(--os-glass-border-light);
  border-radius: 6px;
  background: var(--os-glass-bg);
  color: var(--os-text-primary);
  font-size: var(--os-font-size-xs-plus);
  outline: none;
  transition: all var(--os-transition-fast);
  font-family: var(--os-font-sans);
}

.filter-select:focus {
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 3px rgba(26, 125, 255, 0.1);
}

.loading {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  height: 200px;
  color: var(--os-text-secondary);
  font-size: 14px;
  gap: 12px;
}

.loading-spinner {
  width: 32px;
  height: 32px;
  border: 3px solid var(--os-glass-border-light);
  border-top-color: var(--os-accent-blue);
  border-radius: 50%;
  animation: spin 1s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

/* 审批对话框样式 */
.approval-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  justify-content: center;
  align-items: center;
  z-index: 1000;
  animation: fadeIn 0.2s ease;
}

@keyframes fadeIn {
  from {
    opacity: 0;
  }
  to {
    opacity: 1;
  }
}

.approval-dialog {
  background: var(--os-bg);
  border-radius: var(--os-radius-lg);
  box-shadow: var(--os-shadow-lg);
  width: 90%;
  max-width: 500px;
  max-height: 80vh;
  overflow: hidden;
  animation: slideUp 0.3s ease;
}

@keyframes slideUp {
  from {
    opacity: 0;
    transform: translateY(20px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}
</style>
