<template>
  <div class="recycle-container">
    <!-- 工具栏 -->
    <el-card shadow="hover" class="toolbar-card">
      <div class="toolbar">
        <div class="toolbar-left">
          <el-button type="success" icon="ele-RefreshLeft" :disabled="selectedDocuments.length === 0" @click="handleBatchRestore">批量恢复</el-button>
          <el-button type="danger" icon="ele-Delete" :disabled="selectedDocuments.length === 0" @click="handleBatchDeletePermanently">批量彻底删除</el-button>
        </div>
        <div class="toolbar-right">
          <el-input v-model="state.searchKeyword" placeholder="搜索文档" clearable style="width: 300px" @keyup.enter="handleSearch" @clear="handleSearch">
            <template #prefix>
              <el-icon><ele-Search /></el-icon>
            </template>
          </el-input>
          <el-button icon="ele-Search" @click="handleSearch">搜索</el-button>
        </div>
      </div>
    </el-card>

    <!-- 内容区域 -->
    <el-card shadow="hover" class="content-card">
      <el-alert type="warning" :closable="false" style="margin-bottom: 15px">
        <template #title>
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Bell /> </el-icon>
          <span>回收站中的文档已被删除，您可以选择恢复或彻底删除。彻底删除后将无法恢复。</span>
        </template>
      </el-alert>

      <!-- 列表视图 -->
      <el-table :data="state.documentList" :loading="state.loading" @selection-change="handleSelectionChange" style="width: 100%" row-key="id">
        <el-table-column type="selection" width="55" />
        <el-table-column type="index" label="序号" width="60" align="center" />
        <el-table-column prop="name" label="名称" min-width="150">
          <template #default="{ row }">
            <div class="file-item">
              <!-- <img :src="getFileIcon(row)" class="file-icon" alt="" /> -->
              <FileIcons :name="row.name" :width="30" :height="30" />
              <span class="file-name">{{ row.name }}</span>
            </div>
          </template>
        </el-table-column>
        <el-table-column prop="documentNo" label="编号" />
        <el-table-column prop="sizeInfo" label="大小" />
        <el-table-column prop="categoryName" label="分类" />
        <el-table-column prop="createUserName" label="创建人" />
        <el-table-column prop="deleteTime" label="删除时间" min-width="180">
          <template #default="{ row }">
            {{ formatDate(row.deleteTime || row.createTime) }}
          </template>
        </el-table-column>
        <el-table-column label="操作" width="300" align="center" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" icon="ele-View" @click="handlePreview(row)">预览</el-button>
            <el-button link type="primary" icon="ele-Download" @click="handleDownload(row)">下载</el-button>
            <el-button link type="success" icon="ele-Refresh" @click="handleRestore(row)">恢复</el-button>
            <el-button link type="danger" icon="ele-CircleCloseFilled" @click="handleDeletePermanently(row)">彻底删除</el-button>
          </template>
        </el-table-column>
      </el-table>

      <!-- 分页 -->
      <el-pagination
        v-model:current-page="state.page"
        v-model:page-size="state.pageSize"
        :page-sizes="[20, 50, 100, 200]"
        :total="state.total"
        layout="total, sizes, prev, pager, next, jumper"
        @size-change="handleQuery"
        @current-change="handleQuery"
        style="margin-top: 20px; justify-content: flex-end"
      />
    </el-card>

    <!-- 预览对话框 -->
    <DocumentPreviewDialog ref="previewDialogRef" />
  </div>
</template>

<script lang="ts" setup name="documentRecycle">
  import { onMounted, reactive, ref } from 'vue'
  import { ElMessage, ElMessageBox } from 'element-plus'
  import DocumentPreviewDialog from '../components/DocumentPreviewDialog.vue'
  import { downloadStreamFile } from '@/utils/download'
  import FileIconsModule from 'file-icons-vue'
  const FileIcons = FileIconsModule.default || FileIconsModule

  import { DocumentApiInstance } from '@/api-services/document/apis/document-api'

  const state = reactive({
    searchKeyword: '',
    documentList: [] as any[],
    loading: false,
    page: 1,
    pageSize: 20,
    total: 0
  })

  const selectedDocuments = ref<number[]>([])
  const previewDialogRef = ref()

  // 页面初始化
  onMounted(() => {
    handleQuery()
  })

  // 查询回收站文档列表
  const handleQuery = async () => {
    state.loading = true
    try {
      const res = await DocumentApiInstance.apiDocumentRecyclePagePost({
        page: state.page,
        pageSize: state.pageSize,
        keyword: state.searchKeyword || undefined
      })
      if (res.data?.result) {
        state.documentList = res.data.result.items || []
        state.total = res.data.result.total || 0
      } else {
        state.documentList = []
        state.total = 0
      }
    } catch (error: any) {
      ElMessage.error(error?.response?.data?.message || '查询失败')
      state.documentList = []
      state.total = 0
    } finally {
      state.loading = false
    }
  }

  // 搜索
  const handleSearch = () => {
    state.page = 1
    handleQuery()
  }

  // 选择文档
  const handleSelectionChange = (selection: any[]) => {
    selectedDocuments.value = selection.map((item) => item.id)
  }

  const formatDate = (date: string | Date) => {
    if (!date) return ''
    const d = new Date(date)
    return d.toLocaleString('zh-CN')
  }

  // 预览
  const handlePreview = (document: any) => {
    previewDialogRef.value?.open({
      ...document,
      skipPreviewLookup: true
    })
  }

  // 下载（回收站中的文档也可以下载）
  const handleDownload = async (document: any) => {
    try {
      const res = await DocumentApiInstance.apiDocumentDownloadPost({ id: document.id })
      downloadStreamFile(res, document.name)
      ElMessage.success('下载成功')
    } catch (error: any) {
      ElMessage.error(error?.response?.data?.message || '下载失败')
    }
  }

  // 恢复文档
  const handleRestore = async (document: any) => {
    try {
      await ElMessageBox.confirm(`确定要恢复文档"${document.name}"吗？`, '提示', {
        type: 'warning'
      })
      await DocumentApiInstance.apiDocumentRecycleRestorePost({ id: document.id })
      ElMessage.success('恢复成功')
      handleQuery()
      // 清除选中项
      selectedDocuments.value = selectedDocuments.value.filter((id) => id !== document.id)
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error(error?.response?.data?.message || '恢复失败')
      }
    }
  }

  // 彻底删除文档
  const handleDeletePermanently = async (document: any) => {
    try {
      await ElMessageBox.confirm(`确定要彻底删除文档"${document.name}"吗？此操作不可恢复！`, '危险操作', {
        type: 'error',
        confirmButtonText: '彻底删除',
        cancelButtonText: '取消'
      })
      await DocumentApiInstance.apiDocumentRecycleDeletePost({ id: document.id })
      ElMessage.success('彻底删除成功')
      handleQuery()
      // 清除选中项
      selectedDocuments.value = selectedDocuments.value.filter((id) => id !== document.id)
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error(error?.response?.data?.message || '彻底删除失败')
      }
    }
  }

  // 批量恢复
  const handleBatchRestore = async () => {
    if (selectedDocuments.value.length === 0) {
      ElMessage.warning('请选择要恢复的文档')
      return
    }
    try {
      await ElMessageBox.confirm(`确定要恢复选中的 ${selectedDocuments.value.length} 个文档吗？`, '提示', {
        type: 'warning'
      })
      const restorePromises = selectedDocuments.value.map((id) => DocumentApiInstance.apiDocumentRecycleRestorePost({ id }))
      await Promise.all(restorePromises)
      ElMessage.success('批量恢复成功')
      handleQuery()
      selectedDocuments.value = []
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error(error?.response?.data?.message || '批量恢复失败')
      }
    }
  }

  // 批量彻底删除
  const handleBatchDeletePermanently = async () => {
    if (selectedDocuments.value.length === 0) {
      ElMessage.warning('请选择要彻底删除的文档')
      return
    }
    try {
      await ElMessageBox.confirm(`确定要彻底删除选中的 ${selectedDocuments.value.length} 个文档吗？此操作不可恢复！`, '危险操作', {
        type: 'error',
        confirmButtonText: '彻底删除',
        cancelButtonText: '取消'
      })
      const deletePromises = selectedDocuments.value.map((id) => DocumentApiInstance.apiDocumentRecycleDeletePost({ id }))
      await Promise.all(deletePromises)
      ElMessage.success('批量彻底删除成功')
      handleQuery()
      selectedDocuments.value = []
    } catch (error: any) {
      if (error !== 'cancel') {
        ElMessage.error(error?.response?.data?.message || '批量彻底删除失败')
      }
    }
  }
</script>

<style lang="scss" scoped>
  .recycle-container {
    // padding: 10px;
    height: calc(100vh - 50px);
    display: flex;
    flex-direction: column;

    .toolbar-card {
      margin-bottom: 5px;

      .toolbar {
        display: flex;
        justify-content: space-between;
        align-items: center;

        .toolbar-left {
          display: flex;
          gap: 5px;
        }

        .toolbar-right {
          display: flex;
          align-items: center;
          gap: 10px;
        }
      }
    }

    .content-card {
      flex: 1;
      display: flex;
      flex-direction: column;
      overflow: hidden;

      :deep(.el-card__body) {
        flex: 1;
        display: flex;
        flex-direction: column;
        overflow: hidden;
      }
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
