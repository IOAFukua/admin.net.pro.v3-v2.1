<template>
  <div class="document-permission-container" v-loading="state.loading">
    <el-card shadow="hover">
      <template #header>
        <div class="card-header">
          <span>
            <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Unlock /> </el-icon>文档权限管理
          </span>
          <el-button type="primary" icon="ele-Refresh" @click="handleQuery">刷新</el-button>
        </div>
      </template>

      <!-- 查询条件 -->
      <el-form :model="state.queryParams" :inline="true">
        <el-form-item label="文档名称">
          <el-input v-model="state.queryParams.keyword" placeholder="请输入文档名称或编号" clearable @keyup.enter="handleQuery" />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="ele-Search" @click="handleQuery">查询</el-button>
          <el-button icon="ele-Refresh" @click="resetQuery">重置</el-button>
        </el-form-item>
      </el-form>

      <!-- 文档列表 -->
      <el-table :data="state.tableData" border style="width: 100%">
        <el-table-column type="index" label="序号" width="60" align="center" />
        <el-table-column prop="name" label="文档名称" min-width="200" show-overflow-tooltip>
          <template #default="{ row }">
            <div class="file-item">
              <FileIcons :name="row.name" :width="30" :height="30" />
              <span class="file-name">{{ row.name }}</span>
            </div>
          </template>
        </el-table-column>
        <el-table-column prop="documentNo" label="文档编号" min-width="150" />
        <el-table-column prop="categoryName" label="分类" />
        <el-table-column prop="createUserName" label="创建人" />
        <el-table-column prop="createTime" label="创建时间">
          <template #default="{ row }">
            {{ formatDateTime(row.createTime) }}
          </template>
        </el-table-column>
        <el-table-column label="操作" width="120" align="center">
          <template #default="{ row }">
            <el-button link type="primary" icon="ele-Unlock" @click="handleSetPermission(row)">设置权限</el-button>
          </template>
        </el-table-column>
      </el-table>

      <!-- 分页 -->
      <el-pagination
        v-model:current-page="state.tableParams.page"
        v-model:page-size="state.tableParams.pageSize"
        :page-sizes="[20, 50, 100, 200]"
        :total="state.tableParams.total"
        layout="total, sizes, prev, pager, next, jumper"
        @size-change="handleQuery"
        @current-change="handleQuery"
        style="margin-top: 20px; justify-content: flex-end"
      />
    </el-card>

    <!-- 权限设置对话框 -->
    <DocumentPermissionDialog ref="permissionDialogRef" @success="handleQuery" />
  </div>
</template>

<script lang="ts" setup>
  import { reactive, ref, onMounted } from 'vue'
  import { ElMessage } from 'element-plus'
  import { formatDate } from '@/utils/formatTime'
  import FileIconsModule from 'file-icons-vue'
  const FileIcons = FileIconsModule.default || FileIconsModule

  import DocumentPermissionDialog from '../components/DocumentPermissionDialog.vue'
  import { DocumentPermissionApiInstance } from '@/api-services/document/apis/permission-api'

  function formatDateTime(value: string | Date, format: string = 'YYYY-mm-dd HH:MM:SS'): string {
    if (!value) return '-'
    return formatDate(value instanceof Date ? value : new Date(value), format)
  }

  const state = reactive({
    loading: false,
    queryParams: {
      keyword: ''
    },
    tableData: [] as any[],
    tableParams: {
      page: 1,
      pageSize: 20,
      total: 0
    }
  })

  const permissionDialogRef = ref()

  const handleQuery = async () => {
    state.loading = true
    try {
      const res = await DocumentPermissionApiInstance.apiDocumentPermissionPagePost({
        page: state.tableParams.page,
        pageSize: state.tableParams.pageSize,
        keyword: state.queryParams.keyword
      })

      // 处理响应格式：可能是 res.data 或 res.data.result
      const responseData = res.data?.result || res.data
      state.tableData = responseData?.items || []
      state.tableParams.total = responseData?.total || 0
    } catch (error: any) {
      console.error('查询文档列表失败:', error)
      ElMessage.error(error?.response?.data?.message || '查询文档列表失败')
    } finally {
      state.loading = false
    }
  }

  const resetQuery = () => {
    state.queryParams.keyword = ''
    state.tableParams.page = 1
    handleQuery()
  }

  const handleSetPermission = (row: any) => {
    permissionDialogRef.value?.open(row.id)
  }

  onMounted(() => {
    handleQuery()
  })
</script>

<style lang="scss" scoped>
  .document-permission-container {
    :deep(.el-card__header) {
      padding: 14px 20px;
    }

    :deep(.el-card__body) {
      padding: 16px 20px 20px;
    }

    .card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      // font-weight: bold;
    }

    .file-item {
      display: flex;
      align-items: center;
      gap: 8px;

      .file-icon {
        flex-shrink: 0;
        width: 20px;
        height: 20px;
        object-fit: contain;
      }

      .file-name {
        flex: 1;
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }
    }
  }
</style>
