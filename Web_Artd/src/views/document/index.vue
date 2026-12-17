<template>
  <div class="document-container">
    <!-- 工具栏 -->
    <el-card shadow="hover" class="toolbar-card">
      <div class="toolbar">
        <div class="toolbar-left">
          <el-button type="primary" icon="ele-Upload" @click="handleUpload" v-auth="'document/upload'">上传</el-button>
          <el-button icon="ele-FolderAdd" @click="handleNewFolder">新建文件夹</el-button>
          <el-button icon="ele-Delete" :disabled="selectedDocuments.length === 0" @click="handleBatchDelete">批量删除</el-button>
          <el-button icon="ele-Download" :disabled="selectedDocuments.length === 0" @click="handleBatchDownload">批量下载</el-button>
          <el-button icon="ele-Share" :disabled="selectedDocuments.length === 0" @click="handleBatchShare">批量分享</el-button>
        </div>
        <div class="toolbar-right">
          <el-input v-model="state.searchKeyword" placeholder="搜索文档" clearable style="width: 300px" @keyup.enter="handleSearch" @clear="handleSearch">
            <template #prefix>
              <el-icon><ele-Search /></el-icon>
            </template>
          </el-input>
          <el-button icon="ele-Search" @click="handleSearch">搜索</el-button>
          <el-button-group style="margin-left: 10px">
            <el-button :type="state.viewMode === 'list' ? 'primary' : ''" icon="ele-Menu" @click="state.viewMode = 'list'">列表</el-button>
            <el-button :type="state.viewMode === 'card' ? 'primary' : ''" icon="ele-Grid" @click="state.viewMode = 'card'">卡片</el-button>
          </el-button-group>
        </div>
      </div>
    </el-card>

    <!-- 内容区域 -->
    <el-card shadow="hover" class="content-card">
      <!-- 面包屑导航 -->
      <el-breadcrumb separator="/" class="breadcrumb">
        <el-breadcrumb-item>
          <el-button text @click="handleNavigateToCategory(null)">全部文档</el-button>
        </el-breadcrumb-item>
        <el-breadcrumb-item v-for="item in state.breadcrumbList" :key="item.id">
          <el-button text @click="handleNavigateToCategory(item.id)">{{ item.name }}</el-button>
        </el-breadcrumb-item>
      </el-breadcrumb>

      <!-- 列表视图 -->
      <DocumentList
        v-if="state.viewMode === 'list'"
        :documents="state.documentList"
        :loading="state.loading"
        :selected-documents="selectedDocuments"
        @select="handleSelect"
        @preview="handlePreview"
        @download="handleDownload"
        @delete="handleDelete"
        @share="handleShare"
        @permission="handlePermission"
        @rename="handleRename"
      />

      <!-- 卡片视图 -->
      <DocumentCard
        v-else
        :documents="state.documentList"
        :loading="state.loading"
        :selected-documents="selectedDocuments"
        @select="handleSelect"
        @preview="handlePreview"
        @download="handleDownload"
        @delete="handleDelete"
        @share="handleShare"
        @permission="handlePermission"
      />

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

    <!-- 上传对话框 -->
    <DocumentUploadDialog ref="uploadDialogRef" @success="handleQuery" />

    <!-- 预览对话框 -->
    <DocumentPreviewDialog ref="previewDialogRef" />

    <!-- 权限设置对话框 -->
    <DocumentPermissionDialog ref="permissionDialogRef" />

    <!-- 分享对话框 -->
    <DocumentShareDialog ref="shareDialogRef" />

    <!-- 分类树 -->
    <DocumentCategoryTree ref="categoryTreeRef" @select="handleCategorySelect" />
  </div>
</template>

<script lang="ts" setup name="document">
  import { onMounted, reactive, ref } from 'vue'
  import { ElMessage, ElMessageBox } from 'element-plus'
  import DocumentList from './components/DocumentList.vue'
  import DocumentCard from './components/DocumentCard.vue'
  import DocumentUploadDialog from './components/DocumentUploadDialog.vue'
  import DocumentPreviewDialog from './components/DocumentPreviewDialog.vue'
  import DocumentPermissionDialog from './components/DocumentPermissionDialog.vue'
  import DocumentShareDialog from './components/DocumentShareDialog.vue'
  import DocumentCategoryTree from './components/DocumentCategoryTree.vue'

  // TODO: 导入API服务（需要通过swagger生成）
  // import { DocumentApiInstance } from '@/api-services/document/apis/document-api';

  const state = reactive({
    viewMode: 'list' as 'list' | 'card',
    searchKeyword: '',
    currentCategoryId: null as number | null,
    breadcrumbList: [] as Array<{ id: number; name: string }>,
    documentList: [] as any[],
    loading: false,
    page: 1,
    pageSize: 20,
    total: 0
  })

  const selectedDocuments = ref<number[]>([])
  const uploadDialogRef = ref()
  const previewDialogRef = ref()
  const permissionDialogRef = ref()
  const shareDialogRef = ref()
  const categoryTreeRef = ref()

  // 页面初始化
  onMounted(() => {
    handleQuery()
  })

  // 查询文档列表
  const handleQuery = async () => {
    state.loading = true
    try {
      // TODO: 调用API
      // const res = await DocumentApiInstance.apiDocumentPagePost({
      //   page: state.page,
      //   pageSize: state.pageSize,
      //   keyword: state.searchKeyword,
      //   categoryId: state.currentCategoryId,
      // });
      // state.documentList = res.data.items;
      // state.total = res.data.total;
    } catch (error) {
      ElMessage.error('查询失败')
    } finally {
      state.loading = false
    }
  }

  // 搜索
  const handleSearch = () => {
    state.page = 1
    handleQuery()
  }

  // 上传
  const handleUpload = () => {
    uploadDialogRef.value?.open(state.currentCategoryId)
  }

  // 新建文件夹
  const handleNewFolder = () => {
    ElMessage.info('新建文件夹功能待实现')
  }

  // 批量删除
  const handleBatchDelete = async () => {
    if (selectedDocuments.value.length === 0) {
      ElMessage.warning('请选择要删除的文档')
      return
    }
    try {
      await ElMessageBox.confirm(`确定要删除选中的 ${selectedDocuments.value.length} 个文档吗？`, '提示', {
        type: 'warning'
      })
      // TODO: 调用批量删除API
      ElMessage.success('删除成功')
      handleQuery()
      selectedDocuments.value = []
    } catch {
      // 用户取消
    }
  }

  // 批量下载
  const handleBatchDownload = () => {
    if (selectedDocuments.value.length === 0) {
      ElMessage.warning('请选择要下载的文档')
      return
    }
    // TODO: 实现批量下载
    ElMessage.info('批量下载功能待实现')
  }

  // 批量分享
  const handleBatchShare = () => {
    if (selectedDocuments.value.length === 0) {
      ElMessage.warning('请选择要分享的文档')
      return
    }
    shareDialogRef.value?.open(selectedDocuments.value)
  }

  // 选择文档
  const handleSelect = (ids: number[]) => {
    selectedDocuments.value = ids
  }

  // 预览
  const handlePreview = (document: any) => {
    previewDialogRef.value?.open(document)
  }

  // 下载
  const handleDownload = async (document: any) => {
    try {
      // TODO: 调用下载API
      ElMessage.success('下载成功')
    } catch (error) {
      ElMessage.error('下载失败')
    }
  }

  // 删除
  const handleDelete = async (document: any) => {
    try {
      await ElMessageBox.confirm('确定要删除该文档吗？', '提示', {
        type: 'warning'
      })
      // TODO: 调用删除API
      ElMessage.success('删除成功')
      handleQuery()
    } catch {
      // 用户取消
    }
  }

  // 分享
  const handleShare = (document: any) => {
    shareDialogRef.value?.open([document.id])
  }

  // 权限设置
  const handlePermission = (document: any) => {
    permissionDialogRef.value?.open(document.id)
  }

  // 重命名
  const handleRename = async (document: any) => {
    // TODO: 实现重命名
    ElMessage.info('重命名功能待实现')
  }

  // 导航到分类
  const handleNavigateToCategory = (categoryId: number | null) => {
    state.currentCategoryId = categoryId
    state.page = 1
    handleQuery()
  }

  // 分类选择
  const handleCategorySelect = (categoryId: number | null) => {
    handleNavigateToCategory(categoryId)
  }
</script>

<style lang="scss" scoped>
  .document-container {
    padding: 10px;
    height: calc(100vh - 50px);
    display: flex;
    flex-direction: column;

    .toolbar-card {
      margin-bottom: 10px;

      .toolbar {
        display: flex;
        justify-content: space-between;
        align-items: center;

        .toolbar-left {
          display: flex;
          gap: 10px;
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

      .breadcrumb {
        margin-bottom: 15px;
      }
    }
  }
</style>
