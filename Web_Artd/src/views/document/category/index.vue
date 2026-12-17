<template>
  <div class="document-category-container">
    <el-card shadow="hover" :body-style="{ padding: '5px 5px 0 5px', display: 'flex', width: '100%', height: '100%', alignItems: 'start' }">
      <el-form :model="state.queryParams" ref="queryForm" :show-message="false" :inlineMessage="true" label-width="auto" style="flex: 1 1 0%">
        <el-row :gutter="10">
          <el-col class="mb5" :xs="24" :sm="12" :md="8" :lg="6" :xl="6">
            <el-form-item label="分类名称" prop="name">
              <el-input v-model="state.queryParams.name" placeholder="分类名称" clearable @keyup.enter.native="handleQuery(true)" />
            </el-form-item>
          </el-col>
        </el-row>
      </el-form>

      <el-divider style="height: calc(100% - 5px); margin: 0 10px" direction="vertical" />

      <el-row>
        <el-col>
          <el-button-group>
            <el-button type="primary" icon="ele-Search" @click="handleQuery(true)" v-auth="'document/category/tree'" :loading="options.loading"> 查询 </el-button>
            <el-button icon="ele-Refresh" @click="resetQuery" :loading="options.loading"> 重置 </el-button>
          </el-button-group>
        </el-col>
      </el-row>
    </el-card>

    <el-card class="full-table" shadow="hover" style="margin-top: 5px">
      <vxe-grid ref="xGrid" class="xGrid-style" v-bind="options" v-on="gridEvents">
        <template #toolbar_buttons>
          <el-button type="primary" icon="ele-Plus" @click="handleAdd" v-auth="'document/category/add'"> 新增 </el-button>
          <el-button-group style="padding-left: 12px">
            <el-button icon="ele-Expand" @click="handleExpand"> 全部展开 </el-button>
            <el-button icon="ele-Fold" @click="handleFold"> 全部折叠 </el-button>
          </el-button-group>
        </template>
        <template #toolbar_tools> </template>
        <template #empty>
          <el-empty :image-size="200" />
        </template>
        <template #row_name="{ row }">
          <SvgIcon v-if="row.icon" :name="row.icon" />
          <span :class="{ ml10: row.icon }">{{ row.name }}</span>
        </template>
        <template #row_color="{ row }">
          <el-tag :color="row.color || 'var(--el-color-primary-light-3)'" effect="dark">{{ row.name }}</el-tag>
        </template>
        <template #row_record="{ row }">
          <ModifyRecord :data="row" />
        </template>
        <template #row_buttons="{ row }">
          <el-button icon="ele-Edit" text type="primary" v-auth="'document/category/update'" @click="handleEdit(row)"> 编辑 </el-button>
          <el-button icon="ele-Delete" text type="danger" v-auth="'document/category/delete'" @click="handleDelete(row)"> 删除 </el-button>
        </template>
      </vxe-grid>
    </el-card>

    <EditCategoryDialog ref="editCategoryRef" :title="state.title" :categoryData="state.categoryData" @handleQuery="handleQuery(false)" />
  </div>
</template>

<!-- 文档分类管理 -->
<script lang="ts" setup name="documentCategory">
  import { reactive, ref } from 'vue'
  import { ElMessageBox, ElMessage } from 'element-plus'
  import { VxeGridInstance, VxeGridListeners } from 'vxe-table'
  import { useVxeTable } from '@/hooks/useVxeTableOptionsHook'
  import { useI18n } from 'vue-i18n'

  import EditCategoryDialog from './component/editCategoryDialog.vue'
  import ModifyRecord from '@/components/table/modifyRecord.vue'
  import SvgIcon from '@/components/svgIcon/index.vue'

  import { getAPI } from '@/utils/axios-utils'
  import { DocumentCategoryApiInstance } from '@/api-services/document/apis/category-api'

  const i18n = useI18n()
  const xGrid = ref<VxeGridInstance>()
  const editCategoryRef = ref()
  const state = reactive({
    categoryData: [] as any[],
    queryParams: {
      name: undefined as string | undefined
    },
    title: ''
  })

  // 表格参数配置
  const options = useVxeTable<any>(
    {
      id: 'documentCategory',
      name: '文档分类',
      columns: [
        { field: 'seq', type: 'seq', title: '序号', width: 80, fixed: 'left' },
        { field: 'name', title: '分类名称', minWidth: 180, showOverflow: 'tooltip', treeNode: true, align: 'left', headerAlign: 'center', slots: { default: 'row_name' } },
        { field: 'code', title: '分类编码', minWidth: 150, showOverflow: 'tooltip' },
        { field: 'color', title: '分类颜色', minWidth: 150, showOverflow: 'tooltip', slots: { default: 'row_color' } },
        { field: 'sort', title: '排序', width: 80, showOverflow: 'tooltip' },
        { field: 'description', title: '描述', minWidth: 200, showOverflow: 'tooltip' },
        { field: 'record', title: '修改记录', width: 100, showOverflow: 'tooltip', slots: { default: 'row_record' } },
        { field: 'buttons', title: '操作', fixed: 'right', width: 150, showOverflow: true, slots: { default: 'row_buttons' } }
      ]
    },
    // vxeGrid配置参数(此处可覆写任何参数)，参考vxe-table官方文档
    {
      stripe: false,
      // 多选配置
      checkboxConfig: { range: false },
      // 代理配置
      proxyConfig: { autoLoad: true, ajax: { query: () => handleQueryApi() } },
      // 分页配置
      pagerConfig: { enabled: false },
      // 工具栏配置
      toolbarConfig: { export: true },
      // 树形配置
      treeConfig: { expandAll: true, reserve: true },
      // 行配置信息
      rowConfig: {
        keyField: 'id'
      }
    }
  )

  // 查询api
  const handleQueryApi = async () => {
    const params = Object.assign(state.queryParams)
    return DocumentCategoryApiInstance.apiDocumentCategoryTreeGet(params.name)
  }

  // 查询操作
  const handleQuery = async (reset = false) => {
    options.loading = true
    reset ? await xGrid.value?.commitProxy('reload') : await xGrid.value?.commitProxy('query')
    state.categoryData = xGrid.value?.getTableData().tableData ?? []
    options.loading = false
  }

  // 重置操作
  const resetQuery = async () => {
    state.queryParams.name = undefined
    // 调用vxe-grid的commitProxy(reload)方法，触发表格重新加载数据
    await xGrid.value?.commitProxy('reload')
  }

  // 打开新增页面
  const handleAdd = () => {
    state.title = '新增分类'
    editCategoryRef.value?.openDialog({ parentId: 0, sort: 100 })
  }

  // 打开编辑页面
  const handleEdit = (row: any) => {
    state.title = '编辑分类'
    editCategoryRef.value?.openDialog(row)
  }

  // 删除
  const handleDelete = (row: any) => {
    ElMessageBox.confirm(`确定要删除分类"${row.name}"吗？`, '提示', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
      .then(async () => {
        await DocumentCategoryApiInstance.apiDocumentCategoryDeletePost({ id: row.id })
        ElMessage.success('删除成功')
        await handleQuery(false)
      })
      .catch(() => {})
  }

  // 表格事件
  const gridEvents: VxeGridListeners<any> = {
    // 只对 proxy-config.ajax.query 配置时有效，当手动点击查询时会触发该事件
    async proxyQuery() {
      state.categoryData = xGrid.value?.getTableData().tableData ?? []
    },
    // 双击行事件
    async cellDblclick({ row }) {
      await handleEdit(row)
    }
  }

  // 全部展开
  const handleExpand = () => {
    xGrid.value?.setAllTreeExpand(true)
  }

  // 全部折叠
  const handleFold = () => {
    xGrid.value?.clearTreeExpand()
  }
</script>

<style lang="scss" scoped>
  .document-category-container {
    .ml10 {
      margin-left: 10px;
    }
  }
</style>
