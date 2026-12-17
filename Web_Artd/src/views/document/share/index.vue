<template>
  <div class="document-share-manage-container" v-loading="state.loading">
    <el-card shadow="hover">
      <template #header>
        <div class="card-header">
          <span>
            <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-Share /> </el-icon>我的分享管理
          </span>
          <el-button type="primary" icon="ele-Refresh" @click="handleQuery">刷新</el-button>
        </div>
      </template>

      <!-- 查询条件 -->
      <el-form :model="state.queryParams" :inline="true">
        <el-form-item label="分享码">
          <el-input v-model="state.queryParams.shareCode" placeholder="请输入分享码" clearable @keyup.enter="handleQuery" />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="ele-Search" @click="handleQuery">查询</el-button>
          <el-button icon="ele-Refresh" @click="resetQuery">重置</el-button>
        </el-form-item>
      </el-form>

      <!-- 分享列表 -->
      <el-table :data="state.tableData" border style="width: 100%">
        <el-table-column type="index" label="序号" width="60" align="center" />
        <el-table-column prop="documentName" label="文件名称" min-width="180" show-overflow-tooltip>
          <template #default="{ row }">
            <div class="file-item">
              <FileIcons :name="row.documentName" :width="30" :height="30" />
              <span class="file-name">{{ row.documentName }}</span>
            </div>
          </template>
        </el-table-column>
        <el-table-column prop="documentNo" label="文档编号" width="160" show-overflow-tooltip />
        <el-table-column prop="categoryName" label="分类" width="120" show-overflow-tooltip>
          <template #default="{ row }">
            <span>{{ row.categoryName || '未分类' }}</span>
          </template>
        </el-table-column>
        <el-table-column prop="shareUserName" label="分享人" width="100" show-overflow-tooltip />
        <el-table-column prop="shareCode" label="分享码" width="150" />
        <el-table-column prop="shareUrl" label="分享链接" min-width="250">
          <template #default="{ row }">
            <el-input v-model="row.shareUrl" readonly>
              <template #append>
                <el-button @click="handleCopyLink(row.shareUrl)">复制</el-button>
              </template>
            </el-input>
          </template>
        </el-table-column>
        <el-table-column prop="hasPassword" label="是否有密码" width="120" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.hasPassword" type="warning">有密码</el-tag>
            <el-tag v-else type="success">无密码</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="accessCount" label="访问次数" width="100" align="center" />
        <el-table-column prop="expireTime" label="过期时间" width="180" align="center">
          <template #default="{ row }">
            <span v-if="row.expireTime">{{ formatDateTime(row.expireTime) }}</span>
            <span v-else>永久有效</span>
          </template>
        </el-table-column>
        <el-table-column prop="sharePermission" label="分享权限" width="100" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.sharePermission === 1" type="info">仅查看</el-tag>
            <el-tag v-else-if="row.sharePermission === 2" type="success">可下载</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="isEnabled" label="状态" width="100" align="center">
          <template #default="{ row }">
            <el-tag v-if="row.isEnabled" type="success">启用</el-tag>
            <el-tag v-else type="danger">已取消</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="150" align="center" fixed="right">
          <template #default="{ row }">
            <el-button v-if="row.isEnabled" link type="warning" icon="ele-RefreshLeft" @click="handleCancelShare(row)">取消</el-button>
            <el-button v-else link type="info" icon="ele-RefreshLeft" disabled>已取消</el-button>
            <el-button link type="danger" icon="ele-CircleCloseFilled" @click="handleDeleteShare(row)">删除</el-button>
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
  </div>
</template>

<script lang="ts" setup>
  import { reactive, onMounted } from 'vue'
  import { ElMessage, ElMessageBox } from 'element-plus'
  import { formatDate } from '@/utils/formatTime'
  import { resolveShareLink } from '@/utils/documentShareUrl'
  import FileIconsModule from 'file-icons-vue'
  const FileIcons = FileIconsModule.default || FileIconsModule

  import { DocumentShareApiInstance } from '@/api-services/document/apis/share-api'

  function formatDateTime(value: string | Date, format: string = 'YYYY-mm-dd HH:MM:SS'): string {
    if (!value) return '-'
    return formatDate(value instanceof Date ? value : new Date(value), format)
  }

  const state = reactive({
    loading: false,
    queryParams: {
      shareCode: ''
    },
    tableData: [] as any[],
    tableParams: {
      page: 1,
      pageSize: 20,
      total: 0
    }
  })

  const handleQuery = async () => {
    state.loading = true
    try {
      const res = await DocumentShareApiInstance.apiDocumentShareMyPost({
        page: state.tableParams.page,
        pageSize: state.tableParams.pageSize
      })

      // 处理响应格式：可能是 res.data 或 res.data.result
      const responseData = res.data?.result || res.data
      let shares = Array.isArray(responseData?.items) ? responseData.items : Array.isArray(responseData) ? responseData : []

      shares.forEach((share: any) => {
        share.shareUrl = resolveShareLink(share)
      })

      // 如果有分享码筛选条件，进行过滤
      if (state.queryParams.shareCode) {
        shares = shares.filter((s: any) => s.shareCode?.toLowerCase().includes(state.queryParams.shareCode.toLowerCase()))
      }

      state.tableData = shares
      state.tableParams.total = responseData?.total || shares.length
    } catch (error: any) {
      console.error('查询分享列表失败:', error)
      ElMessage.error(error?.response?.data?.message || '查询分享列表失败')
    } finally {
      state.loading = false
    }
  }

  const resetQuery = () => {
    state.queryParams.shareCode = ''
    state.tableParams.page = 1
    handleQuery()
  }

  const handleCopyLink = (url: string) => {
    if (!url) {
      ElMessage.warning('分享链接为空')
      return
    }

    navigator.clipboard
      .writeText(url)
      .then(() => {
        ElMessage.success('链接已复制到剪贴板')
      })
      .catch(() => {
        // 降级方案
        const textarea = document.createElement('textarea')
        textarea.value = url
        document.body.appendChild(textarea)
        textarea.select()
        document.execCommand('copy')
        document.body.removeChild(textarea)
        ElMessage.success('链接已复制到剪贴板')
      })
  }

  const handleCancelShare = async (row: any) => {
    try {
      await ElMessageBox.confirm('确定要取消该分享链接吗？取消后链接将失效，但记录仍会保留。', '提示', {
        type: 'warning'
      })

      await DocumentShareApiInstance.apiDocumentShareCancelPost({ id: row.id })
      ElMessage.success('已取消分享')
      handleQuery()
    } catch (error: any) {
      if (error !== 'cancel') {
        console.error('取消分享失败:', error)
        ElMessage.error(error?.response?.data?.message || '取消分享失败')
      }
    }
  }

  const handleDeleteShare = async (row: any) => {
    try {
      await ElMessageBox.confirm('确定要删除该分享记录吗？删除后无法恢复，且分享链接将永久失效。', '删除提示', {
        type: 'warning',
        confirmButtonText: '确定删除',
        cancelButtonText: '取消'
      })

      await DocumentShareApiInstance.apiDocumentShareDeletePost({ id: row.id })
      ElMessage.success('删除成功')
      handleQuery()
    } catch (error: any) {
      if (error !== 'cancel') {
        console.error('删除分享失败:', error)
        ElMessage.error(error?.response?.data?.message || '删除分享失败')
      }
    }
  }

  onMounted(() => {
    handleQuery()
  })
</script>

<style lang="scss" scoped>
  .document-share-manage-container {
    // min-height: calc(100vh - 50px);
    // box-sizing: border-box;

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
      font-weight: bold;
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
