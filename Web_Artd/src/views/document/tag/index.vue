<template>
  <div class="document-tag-container">
    <el-card shadow="hover" :body-style="{ padding: '5px 5px 0 5px', display: 'flex', width: '100%', height: '100%', alignItems: 'start' }">
      <el-form :model="state.queryParams" ref="queryForm" :show-message="false" :inlineMessage="true" label-width="auto" style="flex: 1 1 0%">
        <el-row :gutter="10">
          <el-col class="mb5" :xs="24" :sm="12" :md="8" :lg="6" :xl="6">
            <el-form-item label="标签名称" prop="name">
              <el-input v-model="state.queryParams.name" placeholder="标签名称" clearable @keyup.enter.native="handleQuery(true)" />
            </el-form-item>
          </el-col>
        </el-row>
      </el-form>

      <el-divider style="height: calc(100% - 5px); margin: 0 10px" direction="vertical" />

      <el-row>
        <el-col>
          <el-button-group>
            <el-button type="primary" icon="ele-Search" @click="handleQuery(true)" v-auth="'document/tag/page'" :loading="options.loading"> 查询 </el-button>
            <el-button icon="ele-Refresh" @click="resetQuery" :loading="options.loading"> 重置 </el-button>
          </el-button-group>
        </el-col>
      </el-row>
    </el-card>

    <el-card class="full-table" shadow="hover" style="margin-top: 5px">
      <vxe-grid ref="xGrid" class="xGrid-style" v-bind="options" v-on="gridEvents">
        <template #toolbar_buttons>
          <el-button type="primary" icon="ele-Plus" @click="handleAdd" v-auth="'document/tag/add'"> 新增 </el-button>
        </template>
        <template #toolbar_tools></template>
        <template #empty><el-empty :image-size="200" /></template>
        <template #row_color="{ row }">
          <el-tag :color="row.color || 'var(--el-color-primary-light-3)'" effect="dark">{{ row.name }}</el-tag>
        </template>
        <template #row_record="{ row }">
          <ModifyRecord :data="row" />
        </template>
        <template #row_buttons="{ row }">
          <el-button icon="ele-Edit" text type="primary" v-auth="'document/tag/update'" @click="handleEdit(row)"> 编辑 </el-button>
          <el-button icon="ele-Delete" text type="danger" v-auth="'document/tag/delete'" @click="handleDelete(row)"> 删除 </el-button>
        </template>
      </vxe-grid>
    </el-card>

    <EditTagDialog ref="editTagDialogRef" :title="state.title" @handleQuery="handleQuery(false)" />
  </div>
</template>

<!-- 文档标签管理 -->
<script lang="ts" setup name="documentTag">
  import { reactive, ref } from 'vue'
  import { ElMessageBox, ElMessage } from 'element-plus'
  import { VxeGridInstance, VxeGridListeners, VxeGridPropTypes } from 'vxe-table'
  import { useVxeTable } from '@/hooks/useVxeTableOptionsHook'
  import { Local } from '@/utils/storage'

  import ModifyRecord from '@/components/table/modifyRecord.vue'
  import EditTagDialog from './component/editTagDialog.vue'

  import { DocumentTagApiInstance } from '@/api-services/document/apis/tag-api'

  // 页面初始化
  const xGrid = ref<VxeGridInstance>()
  const editTagDialogRef = ref<InstanceType<typeof EditTagDialog>>()
  const localPageParamKey = 'localPageParam:documentTag'

  const state = reactive({
    queryParams: {
      name: undefined as string | undefined
    },
    title: '',
    localPageParam: {
      pageSize: 20 as number,
      defaultSort: { field: 'id', order: 'desc', descStr: 'desc' }
    }
  })

  // 表格参数配置
  const options = useVxeTable<any>(
    {
      id: 'documentTag',
      name: '文档标签',
      columns: [
        { field: 'seq', type: 'seq', title: '序号', width: 60, fixed: 'left' },
        { field: 'name', title: '标签名称', minWidth: 150, showOverflow: 'tooltip' },
        { field: 'color', title: '标签颜色', minWidth: 150, showOverflow: 'tooltip', slots: { default: 'row_color' } },
        { field: 'useCount', title: '使用次数', width: 100, showOverflow: 'tooltip' },
        { field: 'record', title: '修改记录', width: 100, showOverflow: 'tooltip', slots: { default: 'row_record' } },
        { field: 'buttons', title: '操作', fixed: 'right', width: 150, showOverflow: true, slots: { default: 'row_buttons' } }
      ]
    },
    {
      // vxeGrid配置参数
      // 代理配置
      proxyConfig: { autoLoad: true, ajax: { query: ({ page, sort }) => handleQueryApi(page, sort) } },
      // 排序配置
      sortConfig: { defaultSort: Local.get(localPageParamKey)?.defaultSort || state.localPageParam.defaultSort },
      // 分页配置
      pagerConfig: { pageSize: Local.get(localPageParamKey)?.pageSize || state.localPageParam.pageSize },
      // 工具栏配置
      toolbarConfig: { import: false, export: true }
    }
  )

  // 表格查询api
  const handleQueryApi = async (page: VxeGridPropTypes.ProxyAjaxQueryPageParams, sort: VxeGridPropTypes.ProxyAjaxQuerySortCheckedParams) => {
    const params = Object.assign(state.queryParams, {
      page: page.currentPage,
      pageSize: page.pageSize,
      field: sort.field,
      order: sort.order,
      descStr: 'desc'
    })
    return DocumentTagApiInstance.apiDocumentTagPagePost(params)
  }

  // 查询操作
  const handleQuery = async (reset = false) => {
    options.loading = true
    reset ? await xGrid.value?.commitProxy('reload') : await xGrid.value?.commitProxy('query')
    options.loading = false
  }

  // 重置操作
  const resetQuery = async () => {
    state.queryParams.name = undefined
    await xGrid.value?.commitProxy('reload')
  }

  // 打开新增页面
  const handleAdd = () => {
    state.title = '新增标签'
    editTagDialogRef.value?.openDialog(undefined)
  }

  // 打开编辑页面
  const handleEdit = (row: any) => {
    state.title = '编辑标签'
    editTagDialogRef.value?.openDialog(row)
  }

  // 删除
  const handleDelete = (row: any) => {
    ElMessageBox.confirm(`确定要删除标签"${row.name}"吗？`, '提示', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
      .then(async () => {
        await DocumentTagApiInstance.apiDocumentTagDeletePost({ id: row.id })
        ElMessage.success('删除成功')
        await handleQuery(false)
      })
      .catch(() => {})
  }

  // 表格事件
  const gridEvents: VxeGridListeners<any> = {
    // 双击行事件
    async cellDblclick({ row }) {
      await handleEdit(row)
    }
  }
</script>

<style lang="scss" scoped>
  .document-tag-container {
    .mb5 {
      margin-bottom: 5px;
    }
  }
</style>
