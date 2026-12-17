/**
 * 表格数据处理 Composable
 * 用于处理表格数据的获取、分页、搜索等功能
 */
import { ref, type Ref, type ComputedRef } from 'vue';
import type { AppConfig } from '/@/types';
import { ApiService } from '/@/services/apiService';
import { ErrorService, MessageService } from '/@/services/commonService';

/**
 * 表格数据处理 Composable
 * @param {string} appId 应用 ID
 * @param {string} appName 应用名称
 * @param {ComputedRef<AppConfig | undefined>} config 应用配置
 * @returns {Object} 表格数据处理相关的状态和方法
 */
export function useTable(appId: string, appName: string, config: ComputedRef<AppConfig | undefined>) {
  // 数据状态
  const loading = ref(false);
  const tableData = ref<any[]>([]);
  const total = ref(0);
  const currentPage = ref(1);
  const pageSize = ref(10);
  const error = ref<string | null>(null);
  const retryCount = ref(0);
  const maxRetries = 3;

  // 动态列配置
  const dynamicColumns = ref<any[]>([]);

  // 搜索表单
  const searchForm = ref<Record<string, any>>({});

  /**
   * 请求数据
   * @returns {Promise<void>}
   */
  async function fetchData() {
    // 重置错误状态
    error.value = null;

    // 确定使用哪个API方法：优先使用page，其次使用list
    const apiMethod = config.value?.api?.page || config.value?.api?.list;
    if (!apiMethod) {
      // 没有配置 API，显示空数据
      tableData.value = [];
      total.value = 0;
      return;
    }

    loading.value = true;
    try {
      // 获取 API 实例
      const apiInstance = ApiService.getApiInstance(appId, appName);
      if (!apiInstance) {
        throw new Error('未找到对应的 API 实例');
      }

      // 构建请求参数
      const params = {
        page: currentPage.value,
        pageSize: pageSize.value,
        ...searchForm.value,
      };

      // 调用列表接口
      const response = await ApiService.callApi(apiInstance, apiMethod, params);

      // 处理响应数据
      const result = ApiService.processResponse(response);

      tableData.value = result.data;
      total.value = result.total;

      // 动态生成列配置
      if (tableData.value.length > 0) {
        generateDynamicColumns(tableData.value[0]);
      }

      // 重置重试计数
      retryCount.value = 0;
    } catch (e) {
      console.error('Failed to fetch data:', e);
      // 处理错误
      error.value = ErrorService.handleApiError(e);
      MessageService.error(error.value);

      // 尝试重试
      if (retryCount.value < maxRetries) {
        retryCount.value++;
        setTimeout(() => {
          fetchData();
        }, 1000 * retryCount.value);
      } else {
        // 重试失败，显示空数据
        tableData.value = [];
        total.value = 0;
      }
    } finally {
      loading.value = false;
    }
  }

  /**
   * 生成动态列配置
   * @param {any} firstRow 第一行数据
   */
  function generateDynamicColumns(firstRow: any) {
    const columns = [];

    // 定义不需要显示的字段列表
    const hiddenFields = [
      'id',
      'createTime',
      'updateTime',
      'deleteTime',
      'deleted',
      'isDeleted',
      'isActive',
      'createdBy',
      'updatedBy',
      'deletedBy',
      'version',
      'tenantId',
      'orgId',
      'isSystem',
      'sort',
      'status',
      'remark',
      'is_deleted',
      'is_active',
      'create_time',
      'update_time',
      'delete_time',
      'created_by',
      'updated_by',
      'deleted_by',
    ];

    // 遍历第一条数据的所有字段，生成列配置
    for (const key in firstRow) {
      if (firstRow.hasOwnProperty(key)) {
        // 跳过不需要显示的字段
        if (hiddenFields.includes(key)) {
          continue;
        }

        // 跳过空值字段
        const value = firstRow[key];
        if (value === null || value === undefined || value === '' || (Array.isArray(value) && value.length === 0)) {
          continue;
        }

        // 生成列配置，支持国际化
        columns.push({
          prop: key,
          label: key,
          width: 150,
        });
      }
    }

    // 确保重要字段在前面
    const importantColumns = [
      { prop: 'id', label: 'ID', width: 80 },
      { prop: 'name', label: '名称', width: 150 },
      { prop: 'createTime', label: '创建时间', width: 180 },
    ].filter(
      (col) =>
        !hiddenFields.includes(col.prop) &&
        firstRow[col.prop] !== null &&
        firstRow[col.prop] !== undefined &&
        firstRow[col.prop] !== '' &&
        !(Array.isArray(firstRow[col.prop]) && firstRow[col.prop].length === 0)
    );

    // 移除动态字段中与重要字段重复的列
    const uniqueColumns = columns.filter(
      (col) => !importantColumns.some((importantCol) => importantCol.prop === col.prop)
    );

    // 合并重要字段和动态字段
    dynamicColumns.value = [...importantColumns, ...uniqueColumns];
  }

  /**
   * 搜索
   */
  function handleSearch() {
    currentPage.value = 1;
    fetchData();
  }

  /**
   * 重置搜索
   * @param {Function} initSearchForm 初始化搜索表单的函数
   */
  function handleReset(initSearchForm: () => void) {
    initSearchForm();
    handleSearch();
  }

  /**
   * 分页
   * @param {number} page 页码
   */
  function handlePageChange(page: number) {
    currentPage.value = page;
    fetchData();
  }

  /**
   * 分页大小变化
   * @param {number} size 每页大小
   */
  function handlePageSizeChange(size: number) {
    pageSize.value = size;
    currentPage.value = 1;
    fetchData();
  }

  /**
   * 表格数据处理返回值
   * @returns {Object} 包含状态和方法的对象
   */
  return {
    loading,
    error,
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
  };
}
