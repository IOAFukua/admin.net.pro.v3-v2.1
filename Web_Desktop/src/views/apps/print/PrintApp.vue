<script setup lang="ts">
import { ref, onMounted } from 'vue';
import OsPagination from '/@/components/common/OsPagination.vue';
import OsSearchBar from '/@/components/common/OsSearchBar.vue';
import { useOsToast } from '/@/composables/useOsToast';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { openPrintEditWindow, openPrintPreviewWindow } from '/@/utils/windowHelper';
import { getAPI } from '/@/utils/axios-utils';
import { SysPrintApi } from '/@/api-services/_system/api';
import { SysPrint } from '/@/api-services/_system/models';
import { hiprint } from 'vue-plugin-hiprint';

const toast = useOsToast();
const printApi = getAPI(SysPrintApi);
const windowsStore = useOsWindowsStore();

// 打印模板列表数据
const printTemplates = ref<SysPrint[]>([]);
const loading = ref(false);

// 搜索关键词
const searchKeyword = ref('');

// 分页信息
const currentPage = ref(1);
const pageSize = ref(10);
const total = ref(0);

// 加载打印模板列表
const loadPrintTemplates = async () => {
  loading.value = true;
  try {
    const response = await printApi.apiSysPrintPagePost({
      page: currentPage.value,
      pageSize: pageSize.value,
      name: searchKeyword.value,
    });
    printTemplates.value = response.data.result?.items || [];
    total.value = response.data.result?.total || 0;
  } catch (error) {
    console.error('加载打印模板列表失败:', error);
    toast.error('加载打印模板列表失败');
  } finally {
    loading.value = false;
  }
};

// 新增打印模板
const addPrintTemplate = () => {
  openPrintEditWindow();
};

// 编辑打印模板
const editPrintTemplate = async (row: SysPrint) => {
  try {
    openPrintEditWindow(row.id, {
      appId: row.id!.toString(),
      windowParams: {
        templateName: row.name,
      },
    });
  } catch (error) {
    console.error('获取打印模板详情失败:', error);
    toast.error('获取打印模板详情失败');
  }
};

// 预览打印模板
const previewPrintTemplate = async (row: SysPrint) => {
  try {
    if (!row.template) {
      toast.error('打印模板为空');
      return;
    }
    if (!row.printDataDemo) {
      toast.error('打印示例数据为空');
      return;
    }

    const template = JSON.parse(row.template);
    const printData = JSON.parse(row.printDataDemo);

    if (!template?.panels?.[0]?.width) {
      toast.error('打印模板格式不正确');
      return;
    }

    const width = template.panels[0].width;
    const hiprintTemplate = new hiprint.PrintTemplate({ template: template });

    openPrintPreviewWindow(row.id, {
      appId: row.id!.toString(),
      windowParams: {
        hiprintTemplate,
        printData,
        width,
      },
    });
  } catch (error) {
    console.error('预览打印模板失败:', error);
    toast.error('预览打印模板失败');
  }
};

// 删除打印模板
const deletePrintTemplate = async (id: number | undefined) => {
  try {
    await printApi.apiSysPrintDeletePost({ id: id || 0 });
    toast.success('删除打印模板成功');
    loadPrintTemplates();
  } catch (error) {
    console.error('删除打印模板失败:', error);
    toast.error('删除打印模板失败');
  }
};

// 搜索打印模板
const searchPrintTemplates = () => {
  currentPage.value = 1;
  loadPrintTemplates();
};

// 分页变化
const handlePageChange = (page: number) => {
  currentPage.value = page;
  loadPrintTemplates();
};

// 设置初始窗口大小
onMounted(() => {
  windowsStore.updateWindowForAppId('print-app', 1000, 700);
  loadPrintTemplates();
});
</script>

<template>
  <div class="print-section">
    <div class="section-header">
      <div class="section-header-info">
        <h2>打印模板管理</h2>
        <p class="section-description">管理系统打印模板</p>
      </div>
      <div class="header-actions">
        <OsSearchBar
          v-model="searchKeyword"
          placeholder="搜索模板名称..."
          searchText="搜索"
          @search="searchPrintTemplates"
        />
        <button @click="addPrintTemplate" class="primary-button">新增模板</button>
      </div>
    </div>

    <!-- 打印模板列表 -->
    <div class="table-container">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!printTemplates.length" class="empty">
        <p>暂无打印模板数据</p>
      </div>
      <div v-else class="table-wrapper">
        <table class="os-table fixed-header">
          <thead>
            <tr>
              <th>序号</th>
              <th>模板名称</th>
              <th>修改时间</th>
              <th>备注</th>
              <th>排序</th>
              <th>状态</th>
              <th>操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="(template, index) in printTemplates" :key="template.id">
              <td>{{ index + 1 }}</td>
              <td>{{ template.name }}</td>
              <td>{{ template.createTime }}</td>
              <td>{{ template.remark || '-' }}</td>
              <td>{{ template.orderNo || 0 }}</td>
              <td>
                <span class="status-badge" :class="template.status === 1 ? 'normal' : 'error'">
                  {{ template.status === 1 ? '启用' : '禁用' }}
                </span>
              </td>
              <td>
                <div class="table-actions">
                  <button @click="previewPrintTemplate(template)" class="btn-icon">👁️</button>
                  <button @click="editPrintTemplate(template)" class="btn-icon">✏️</button>
                  <button @click="deletePrintTemplate(template.id)" class="btn-icon btn-danger">🗑️</button>
                </div>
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
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
@import '/@/styles/table.css';

.print-section {
  height: 100%;
  padding: 20px;
  display: flex;
  flex-direction: column;
  gap: var(--os-space-lg);
}

.table-container {
  flex: 1;
  display: flex;
  flex-direction: column;
  min-height: 0;
}

.table-wrapper {
  flex: 1;
  display: flex;
  flex-direction: column;
  min-height: 0;
  height: 100%;
}

.table-wrapper table {
  flex: 1;
  min-height: 0;
}

.os-table.fixed-header th:nth-last-child(2),
.os-table.fixed-header td:nth-last-child(2) {
  width: 80px;
}

.os-table.fixed-header th:last-child,
.os-table.fixed-header td:last-child {
  width: 150px;
}
</style>
