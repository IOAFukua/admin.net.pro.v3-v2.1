import { ref, watch, onMounted, computed } from 'vue';
import { useOsToast } from '/@/composables/useOsToast';
import type { DataModuleConfig, UseDataTableOptions } from '/@/types';
import { ApiService } from '../services/apiService';
import { SysPrintApi } from '../api-services';
import { getAPI } from '../utils/axios-utils';
import { hiprint } from 'vue-plugin-hiprint';
import { openPrintPreviewWindow, openWorkflowApproveWindow } from '../utils/windowHelper';

export function useDataTable(options: UseDataTableOptions) {
  const { moduleConfig, autoLoad = true } = options;
  const toast = useOsToast();

  // 状态
  const loading = ref(false);
  const tableData = ref<any[]>([]);
  const total = ref(0);
  const currentPage = ref(1);
  const pageSize = ref(10);
  const searchForm = ref<Record<string, string>>({});
  const filterValues = ref<Record<string, any>>({});

  // 对话框状态
  const dialogVisible = ref(false);
  const dialogType = ref<'add' | 'edit' | 'approve' | 'view'>('add');
  const dialogData = ref<any>(null);

  // 安全访问配置
  const safeConfig = computed(() => moduleConfig || {});
  const safeName = computed(() => safeConfig.value.name || '');
  const safeTitle = computed(() => safeConfig.value.title || '');

  // 初始化筛选值
  const initFilterValues = () => {
    const filters: Record<string, any> = {};
    if (safeConfig.value.filters) {
      safeConfig.value.filters.forEach((filter) => {
        if (filter?.key) {
          filters[filter.key] = filter.defaultValue !== undefined ? filter.defaultValue : undefined;
        }
      });
    }
    filterValues.value = filters;
  };

  // 初始化搜索表单
  const initSearchForm = () => {
    const form: Record<string, string> = {};
    if (safeConfig.value.searchFields) {
      safeConfig.value.searchFields.forEach((field) => {
        if (field?.key) {
          form[field.key] = '';
        }
      });
    }
    searchForm.value = form;
  };

  // 处理筛选变化
  const handleFilterChange = (key: string, value: any) => {
    filterValues.value[key] = value;
    currentPage.value = 1;
    loadData();
  };

  // 加载数据
  const loadData = async () => {
    if (!safeConfig.value.api || !safeName.value) {
      loading.value = false;
      return;
    }

    loading.value = true;
    try {
      const apiMethod = `api${safeName.value}PageGet`;
      const apiMethodPost = `api${safeName.value}PagePost`;

      const params = {
        page: currentPage.value,
        pageSize: pageSize.value,
        ...searchForm.value,
        ...filterValues.value,
      } as any;

      let response;
      if (safeConfig.value.api[apiMethodPost]) {
        response = await ApiService.callApi(safeConfig.value.api, apiMethodPost, params);
      } else if (safeConfig.value.api[apiMethod]) {
        response = await ApiService.callApi(safeConfig.value.api, apiMethod, params);
      } else {
        throw new Error(`API method for ${safeTitle.value} not found`);
      }
      const result = ApiService.processResponse(response);

      tableData.value = result?.data || [];
      total.value = result?.total || 0;
    } catch (error) {
      console.error(`加载${safeTitle.value}失败:`, error);
      throw error;
    } finally {
      loading.value = false;
    }
  };

  // 搜索
  const search = () => {
    currentPage.value = 1;
    loadData();
  };

  // 重置
  const reset = () => {
    initSearchForm();
    initFilterValues();
    search();
  };

  // 分页变化
  const handlePageChange = (page: number) => {
    currentPage.value = page;
    loadData();
  };

  const handlePageSizeChange = (size: number) => {
    pageSize.value = size;
    currentPage.value = 1;
    loadData();
  };

  // 导出数据
  const exportData = async () => {
    if (!safeConfig.value.api || !safeName.value) {
      toast.warning('配置不完整，无法导出');
      return;
    }

    try {
      // 加载所有数据（不分页）
      const params = {
        page: 1,
        pageSize: 10000,
        ...searchForm.value,
        ...filterValues.value,
      } as any;

      const apiMethod = `api${safeName.value}PageGet`;
      const apiMethodPost = `api${safeName.value}PagePost`;

      let response;
      if (safeConfig.value.api[apiMethodPost]) {
        response = await ApiService.callApi(safeConfig.value.api, apiMethodPost, params);
      } else if (safeConfig.value.api[apiMethod]) {
        response = await ApiService.callApi(safeConfig.value.api, apiMethod, params);
      } else {
        throw new Error(`API method for ${safeTitle.value} not found`);
      }
      const result = ApiService.processResponse(response);
      const allData = result?.data || [];

      if (!allData.length) {
        toast.warning('没有可导出的数据');
        return;
      }

      // 确定导出字段
      let exportFields: any[] = [];
      if (safeConfig.value.exportConfig?.exportFields) {
        exportFields = safeConfig.value.exportConfig.exportFields;
      } else if (safeConfig.value.tableColumns) {
        exportFields = safeConfig.value.tableColumns.map((col) => ({
          key: col.key,
          label: col.label,
        }));
      } else {
        exportFields = [];
      }

      if (!exportFields.length) {
        toast.warning('没有配置导出字段');
        return;
      }

      // 生成 CSV 内容
      const headers = exportFields.map((field) => field.label);
      const rows = allData.map((item: any) => {
        return exportFields.map((field) => {
          let value = field.render ? field.render(item[field.key], item) : item[field.key];
          if (value === null || value === undefined) {
            return '';
          }
          // 处理可能包含逗号的内容，用引号包裹
          if (typeof value === 'string' && value.includes(',')) {
            value = `"${value.replace(/"/g, '""')}"`;
          }
          return value;
        });
      });

      // 组合 CSV
      const csvContent = [headers.join(','), ...rows.map((row: any[]) => row.join(','))].join('\n');

      // 创建 Blob 和下载链接
      const blob = new Blob(['\ufeff' + csvContent], { type: 'text/csv;charset=utf-8;' });
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.setAttribute('href', url);

      const fileName =
        safeConfig.value.exportConfig?.fileName || `${safeTitle.value}_${new Date().toISOString().slice(0, 10)}.csv`;
      link.setAttribute('download', fileName);

      link.style.visibility = 'hidden';
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);

      toast.success('导出成功');
    } catch (error) {
      console.error('导出失败:', error);
      toast.error('导出失败');
    }
  };

  // 日期格式化函数
  const formatDate = (value: any): string => {
    if (!value) return '-';

    let date: Date;
    if (typeof value === 'string' || typeof value === 'number') {
      date = new Date(value);
    } else if (value instanceof Date) {
      date = value;
    } else {
      return '-';
    }

    if (isNaN(date.getTime())) {
      return '-';
    }

    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  };

  // 获取显示值
  const getDisplayValue = (item: any, column: any) => {
    if (!item || !column || !column.key) {
      return '-';
    }

    if (column.render) {
      try {
        return column.render(item[column.key], item);
      } catch (e) {
        return '-';
      }
    }
    const value = item[column.key];
    if (value === null || value === undefined) {
      return '-';
    }
    if (column.isArray && Array.isArray(value)) {
      return value.join(', ');
    }
    if (column.isTag) {
      return value === 1 ? '正常' : '禁用';
    }
    if (column.isDate) {
      return formatDate(value);
    }
    return value;
  };

  // 新增
  const handleAdd = () => {
    dialogType.value = 'add';
    dialogData.value = {};
    if (safeConfig.value.formFields) {
      safeConfig.value.formFields.forEach((field) => {
        if (field.type === 'select' && field.options?.[0]) {
          dialogData.value[field.key] = field.options[0].value;
        } else if (field.type === 'number') {
          dialogData.value[field.key] = 0;
        } else {
          dialogData.value[field.key] = '';
        }
      });
    }
    dialogVisible.value = true;
  };

  // 编辑
  const handleEdit = (item: any) => {
    //console.log(item);
    dialogType.value = 'edit';
    dialogData.value = { ...item };
    dialogVisible.value = true;
  };

  // 查看
  const handleView = (item: any) => {
    //console.log(item);
    dialogType.value = 'view';
    dialogData.value = { ...item };
    dialogVisible.value = true;
  };

  // 打印
  const handlePrint = async (title: string, printData: any) => {
    var response = await getAPI(SysPrintApi).apiSysPrintPrintNameGet(title);
    if (response.data.result) {
      var printTemplate = response.data.result;
      try {
        const template = JSON.parse(printTemplate.template);
        const width = template.panels[0].width;
        const hiprintTemplate = new hiprint.PrintTemplate({ template: template });

        openPrintPreviewWindow(printTemplate.id, {
          appId: printTemplate.id!.toString(),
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
    }
  };

  // 审批
  const handleApprove = (item: any) => {
    openWorkflowApproveWindow(item.approveInstanceId);
  };

  // 删除
  const handleDelete = async (item: any) => {
    if (!safeConfig.value.api || !safeName.value) {
      return;
    }

    const apiMethod = `api${safeName.value}DeletePost`;
    if (safeConfig.value.api[apiMethod]) {
      await ApiService.callApi(safeConfig.value.api, apiMethod, { id: item.id } as any);
      loadData();
    }
  };

  // 保存（新增/编辑）
  const handleSubmit = async (data: any) => {
    if (!safeConfig.value.api || !safeName.value) {
      return;
    }

    if (dialogType.value === 'approve') {
      const apiMethod = `api${safeName.value}ApprovePost`;
      if (safeConfig.value.api[apiMethod]) {
        await ApiService.callApi(safeConfig.value.api, apiMethod, { id: data.id } as any);
        loadData();
      }
    } else if (dialogType.value === 'view') {
      return;
    } else {
      const apiMethod = dialogType.value === 'add' ? `api${safeName.value}AddPost` : `api${safeName.value}UpdatePost`;

      const input = dialogType.value === 'edit' ? { id: data.id, ...data } : data;
      await ApiService.callApi(safeConfig.value.api, apiMethod, input as any);
      loadData();
    }
  };

  const handleDialogClose = () => {
    dialogVisible.value = false;
    dialogData.value = null;
  };

  // 监听配置变化
  watch(
    () => options.moduleConfig,
    (newConfig, oldConfig) => {
      if (newConfig && oldConfig && newConfig.id !== oldConfig.id) {
        // 重置搜索表单
        if (searchForm.value) {
          Object.keys(searchForm.value).forEach((key) => {
            searchForm.value[key] = '';
          });
        }
        // 重置过滤器
        filterValues.value = {};
        currentPage.value = 1;
        if (autoLoad) {
          loadData();
        }
      } else if (newConfig && !oldConfig) {
        if (autoLoad) {
          loadData();
        }
      }
    },
    { immediate: true, deep: true }
  );

  return {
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
    initSearchForm,
    initFilterValues,
    loadData,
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
  };
}
