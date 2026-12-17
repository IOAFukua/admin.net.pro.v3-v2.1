<script setup lang="ts">
import { ref, computed, onMounted, watch, nextTick } from 'vue';
import OsPagination from '/@/components/common/OsPagination.vue';
import { useOsAuthStore } from '/@/stores/os.auth';
import { useOsAppsStore } from '/@/stores/os.apps';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { useAppMenu } from '/@/composables/useAppMenu';
import { useTable } from '/@/composables/useTable';
import type { AppConfig, MenuItem } from '/@/types';
import DynamicAddApp from './DynamicAddApp.vue';
import DynamicEditApp from './DynamicEditApp.vue';
import DynamicPrintApp from './DynamicPrintApp.vue';
import DynamicDetailApp from './DynamicDetailApp.vue';

// 导入i18n实例
import i18n from '/@/i18n';

// 使用i18n实例进行国际化
const t = (key: string) => {
  return i18n.global.t(key, { fallback: key });
};

const authStore = useOsAuthStore();
const appsStore = useOsAppsStore();
const windowsStore = useOsWindowsStore();

const props = defineProps<{
  appId: string;
  appName: string;
}>();

const tableRef = ref<any>(null);
const addAppRef = ref<any>(null);
const editAppRef = ref<any>(null);
const printAppRef = ref<any>(null);
const detailAppRef = ref<any>(null);

// 获取当前App配置
const config = computed<AppConfig | undefined>(() => appsStore.getAppConfig(props.appId));

// 动态菜单
const menus = computed(() => {
  const fileItems: MenuItem[] = [{ type: '', label: '刷新', shortcut: '⌘R', action: 'refresh' }];

  // 添加工具栏按钮到文件菜单
  if (config.value?.toolbar?.add !== false) {
    fileItems.push({
      label: '新增',
      action: 'add',
      shortcut: '',
    });
  }

  if (config.value?.toolbar?.delete !== false) {
    fileItems.push({
      label: '批量删除',
      action: 'delete',
      shortcut: '',
    });
  }

  if (config.value?.toolbar?.export) {
    fileItems.push({
      label: '导出',
      action: 'export',
      shortcut: '',
    });
  }

  fileItems.push({ type: 'separator' });
  fileItems.push({
    label: '关闭窗口',
    shortcut: '⌘W',
    action: 'close-window',
  });

  return [
    {
      id: config.value?.id || 'app',
      label: config.value?.name || '应用',
      items: [
        { label: `关于${config.value?.name || ''}`, shortcut: '' },
        { type: 'separator' },
        { label: '退出', shortcut: '⌘Q', action: 'close-window' },
      ],
    },
    {
      id: 'file',
      label: '文件',
      items: fileItems,
    },
    {
      id: 'edit',
      label: '编辑',
      items: [
        { label: '撤销', shortcut: '⌘Z' },
        { label: '重做', shortcut: '⇧⌘Z' },
      ],
    },
    { id: 'window', label: '窗口', items: [{ label: '最小化', shortcut: '⌘M' }] },
  ];
});

useAppMenu(menus);

// 使用表格处理 composable
const {
  loading,
  error: tableError,
  tableData,
  total,
  currentPage,
  pageSize,
  dynamicColumns,
  searchForm,
  fetchData,
  handleSearch,
  handleReset,
  handlePageChange,
  handlePageSizeChange,
} = useTable(props.appId, props.appName, config);

const editVisible = ref(false);

// 处理新增
const handleAdd = () => {
  addAppRef.value?.initAddForm(dynamicColumns.value);
};

// 处理编辑
const handleEdit = (row: any) => {
  editAppRef.value?.initEditForm(row);
};

// 处理删除
const handleDelete = (row: any) => {
  // 这里可以添加删除确认和处理逻辑
  console.log('删除', row);
};

// 处理打印
const handlePrint = (row: any) => {
  // 这里可以添加打印处理逻辑
  console.log('打印', row);
};

// 处理详情
const handleDetail = (row: any) => {
  detailAppRef.value?.initDetailDialog(row);
};

// 自动调整窗口大小
function autoResizeWindow() {
  nextTick(() => {
    if (!tableRef.value || !config.value?.columns) return;

    const totalWidth = config.value.columns.reduce((sum, col) => sum + (col.width || 150), 0);
    const idealWidth = Math.min(Math.max(totalWidth + 100, 800), 1400);

    const activeWin = windowsStore.windows.find((w) => w.id === windowsStore.activeWindowId);
    if (activeWin && activeWin.appId === props.appId) {
      windowsStore.updateWindow(activeWin.id, { width: idealWidth });
    }
  });
}

// 监听配置变化
watch(
  () => props.appId,
  () => {
    fetchData();
    autoResizeWindow();
  },
  { immediate: true }
);

onMounted(() => {
  // 设置初始窗口大小
  const activeWin = windowsStore.windows.find((w) => w.id === windowsStore.activeWindowId);
  if (activeWin && activeWin.appId === props.appId) {
    windowsStore.updateWindow(activeWin.id, {
      width: 1000,
      height: 700,
    });
  }

  autoResizeWindow();
});
</script>

<template>
  <div class="dynamic-app">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>{{ config?.name || '动态应用' }}</h2>
        <p class="section-description">{{ config?.description || '管理数据' }}</p>
      </div>
      <div class="header-actions">
        <div class="search-box" v-if="config?.searchFields?.length">
          <input
            type="text"
            class="search-input"
            :placeholder="`搜索${config?.name || '数据'}`"
            v-model="searchForm[config.searchFields[0].prop]"
            @keyup.enter="handleSearch"
          />
        </div>
        <button v-if="config?.toolbar?.add !== false" class="btn-primary" @click="handleAdd">新增</button>
        <button v-if="config?.toolbar?.refresh !== false" class="btn-secondary" @click="fetchData" :disabled="loading">
          刷新
        </button>
      </div>
    </div>

    <!-- 搜索区域 -->
    <div v-if="config?.searchFields?.length && !editVisible" class="search-area">
      <div class="search-form">
        <template v-for="field in config.searchFields" :key="field.prop">
          <div class="search-item">
            <label>{{ field.label }}</label>
            <input
              v-if="field.type === 'input'"
              v-model="searchForm[field.prop]"
              :placeholder="field.placeholder || `请输入${field.label}`"
              class="form-input"
            />
            <select v-else-if="field.type === 'select'" v-model="searchForm[field.prop]" class="form-select">
              <option value="">全部</option>
              <option v-for="opt in field.options" :key="opt.value" :value="opt.value">{{ opt.label }}</option>
            </select>
            <input v-else-if="field.type === 'date'" v-model="searchForm[field.prop]" type="date" class="form-input" />
          </div>
        </template>
      </div>
      <div class="search-actions">
        <button class="btn-secondary" @click="() => handleReset(() => {})">重置</button>
        <button class="btn-primary" @click="handleSearch">搜索</button>
      </div>
    </div>

    <!-- 错误提示 -->
    <div v-if="tableError" class="error-message">
      {{ tableError }}
      <button class="btn-link" @click="fetchData">重试</button>
    </div>

    <!-- 数据列表 -->
    <div class="table-container" v-if="!editVisible">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!tableData.length" class="empty">
        <p>暂无数据</p>
      </div>
      <div v-else class="table-wrapper">
        <table class="os-table" ref="tableRef">
          <colgroup>
            <col width="50" />
            <col width="60" />
            <col
              v-for="col in dynamicColumns.length > 0 ? dynamicColumns : config?.columns"
              :key="col.prop"
              :width="col.width"
            />
            <col width="180" class="actions-col" />
          </colgroup>
          <thead>
            <tr>
              <th>序号</th>
              <th
                v-for="col in dynamicColumns.length > 0 ? dynamicColumns : config?.columns"
                :key="col.prop"
                :style="{ textAlign: col.align || 'left' }"
              >
                {{ col.label }}
              </th>
              <th class="actions-header">操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="(row, index) in tableData" :key="index" class="hover-row">
              <td>{{ (currentPage - 1) * pageSize + index + 1 }}</td>
              <td
                v-for="col in dynamicColumns.length > 0 ? dynamicColumns : config?.columns"
                :key="col.prop"
                :style="{ textAlign: col.align || 'left' }"
              >
                {{ row[col.prop] }}
              </td>
              <td class="actions-cell">
                <button class="btn-icon" @click="handleEdit(row)">编辑</button>
                <button class="btn-icon btn-danger" @click="handleDelete(row)">删除</button>
                <button class="btn-icon" @click="handlePrint(row)">打印</button>
                <button class="btn-icon" @click="handleDetail(row)">详情</button>
              </td>
            </tr>
          </tbody>
        </table>
        <!-- 分页 -->
        <OsPagination
          :total="total"
          :pageSize="pageSize"
          :currentPage="currentPage"
          @update:currentPage="handlePageChange"
        />
      </div>
    </div>

    <!-- 其他组件 -->
    <DynamicAddApp ref="addAppRef" :appId="appId" :appName="appName" @submit-success="fetchData" />
    <DynamicEditApp ref="editAppRef" :appId="appId" :appName="appName" @submit-success="fetchData" />
    <DynamicPrintApp ref="printAppRef" :appId="appId" :appName="appName" />
    <DynamicDetailApp ref="detailAppRef" :appId="appId" :appName="appName" />
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
@import '/@/styles/dynamic.css';
</style>
