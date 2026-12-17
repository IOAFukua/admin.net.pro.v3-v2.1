<template>
  <div class="sys-file-container">
    <splitpanes class="default-theme">
      <pane size="15" style="display: flex">
        <FileTree ref="fileTreeRef" @node-click="handleNodeChange" />
      </pane>

      <pane size="80" style="display: flex; flex-direction: column">
        <el-card shadow="hover" :body-style="{ padding: '5px 5px 0 5px', display: 'flex', width: '100%', height: '100%', alignItems: 'start' }">
          <el-form :model="state.queryParams" ref="queryForm" :show-message="false" :inlineMessage="true" label-width="auto" style="flex: 1 1 0%">
            <el-row :gutter="10">
              <el-col class="mb5" :xs="24" :sm="12" :md="8" :lg="6" :xl="6">
                <el-form-item label="文件名称" prop="fileName">
                  <el-input v-model="state.queryParams.fileName" placeholder="文件名称" clearable @keyup.enter.native="handleQuery(true)" />
                </el-form-item>
              </el-col>
              <el-col class="mb5" :xs="24" :sm="12" :md="8" :lg="6" :xl="6">
                <el-form-item label="开始时间" prop="name">
                  <el-date-picker v-model="state.queryParams.startTime" type="datetime" placeholder="开始时间" format="YYYY-MM-DD HH:mm:ss" value-format="YYYY-MM-DD HH:mm:ss" class="w100" />
                </el-form-item>
              </el-col>
              <el-col class="mb5" :xs="24" :sm="12" :md="8" :lg="6" :xl="6">
                <el-form-item label="结束时间" prop="code">
                  <el-date-picker v-model="state.queryParams.endTime" type="datetime" placeholder="结束时间" format="YYYY-MM-DD HH:mm:ss" value-format="YYYY-MM-DD HH:mm:ss" class="w100" />
                </el-form-item>
              </el-col>
            </el-row>
          </el-form>

          <el-divider style="height: calc(100% - 5px); margin: 0 10px" direction="vertical" />

          <el-row>
            <el-col>
              <el-button-group>
                <el-button type="primary" icon="ele-Search" @click="handleQuery(true)" v-auth="'sysFile/page'" :loading="options.loading"> 查询 </el-button>
                <el-button icon="ele-Refresh" @click="resetQuery" :loading="options.loading"> 重置 </el-button>
              </el-button-group>
            </el-col>
          </el-row>
        </el-card>

        <el-card class="full-table" shadow="hover" style="margin-top: 5px">
          <vxe-grid ref="xGrid" class="xGrid-style" v-bind="options" v-on="gridEvents">
            <template #toolbar_buttons>
              <el-button type="primary" icon="ele-UploadFilled" @click="showUpload"> 上传 </el-button>
            </template>
            <template #toolbar_tools> </template>
            <template #empty>
              <el-empty :image-size="200" />
            </template>
            <template #row_suffix="{ row }">
              <el-tag v-if="row.suffix === '.png' || row.suffix === '.jpg' || row.suffix === '.jpeg' || row.suffix === '.gif' || row.suffix === '.bmp'" type="success">{{ row.suffix }}</el-tag>
              <el-tag v-else type="danger">{{ row.suffix }}</el-tag>
            </template>
            <template #row_provider="{ row }">
              {{ row.provider + '|' + row.filePath }}
            </template>
            <template #row_url="{ row }">
              <el-image v-if="isImage(row.suffix)" :src="`${row.url}?format=jpg&width=45`" hide-on-click-modal :preview-src-list="[row.url!]" :initial-index="0" preview-teleported lazy />
              <FileIcons v-else :name="row.suffix" :width="45" :height="45" />
            </template>
            <template #row_record="{ row }">
              <ModifyRecord :data="row" />
            </template>
            <template #row_buttons="{ row }">
              <el-tooltip content="编辑" placement="top">
                <el-button icon="ele-Edit" size="small" text type="primary" @click="handleEdit(row)" v-auth="'sysFile/update'" />
              </el-tooltip>
              <el-tooltip content="删除" placement="top">
                <el-button icon="ele-Delete" size="small" text type="danger" @click="handleDelete(row)" v-auth="'sysFile/delete'" />
              </el-tooltip>
              <el-tooltip content="预览" placement="top">
                <el-button icon="ele-View" size="small" text type="primary" @click="showPreviewDialog(row)" v-auth="'sysFile/preview'" />
              </el-tooltip>
              <el-tooltip content="下载" placement="top">
                <el-button icon="ele-Download" size="small" text type="primary" @click="handleDownload(row)" />
              </el-tooltip>
            </template>
          </vxe-grid>
        </el-card>

        <el-dialog v-model="state.visible" :lock-scroll="false" draggable overflow destroy-on-close width="400px">
          <template #header>
            <div style="color: #fff">
              <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"> <ele-UploadFilled /> </el-icon>
              <span> 上传文件 </span>
            </div>
          </template>
          <div v-loading="state.loading">
            <el-select v-model="state.fileType" placeholder="请选择文件类型" style="margin-bottom: 10px">
              <el-option label="相关文件" value="相关文件" />
              <el-option label="归档文件" value="归档文件" />
            </el-select>

            <el-upload
              ref="uploadRef"
              drag
              :auto-upload="false"
              :file-list="state.fileList"
              action
              :on-change="handleChange"
              :on-remove="handleChange"
              accept=".jpg,.png,.bmp,.gif,.txt,.xml,.pdf,.xlsx,.docx"
            >
              <el-icon class="el-icon--upload">
                <ele-UploadFilled />
              </el-icon>
              <div class="el-upload__text">将文件拖到此处，或<em>点击上传</em></div>
              <template #tip>
                <div class="el-upload__tip">请上传大小不超过 10MB 的文件</div>
              </template>
            </el-upload>
          </div>
          <template #footer>
            <span class="dialog-footer">
              <el-button icon="ele-CircleCloseFilled" @click="state.visible = false">取消</el-button>
              <el-button icon="ele-CircleCheckFilled" type="primary" @click="handleUpload" :loading="state.loading">确定</el-button>
            </span>
          </template>
        </el-dialog>
      </pane>
    </splitpanes>

    <el-drawer v-model="state.filePreviewViewer" :title="state.fileName" size="60%" destroy-on-close>
      <OnlineFilePreview :url="state.filePreviewUrl" class="file-preview-viewer" />
    </el-drawer>

    <el-image-viewer v-if="state.imagePreviewViewer" :url-list="[state.filePreviewUrl]" :hideOnClickModal="true" @close="state.imagePreviewViewer = false" />

    <EditFile ref="editRef" title="编辑文件" @handleQuery="handleQuery" />
  </div>
</template>

<!-- 文件管理 -->
<script lang="ts" setup name="sysFile">
  import { onMounted, reactive, ref } from 'vue'
  import { ElMessageBox, ElMessage, UploadInstance } from 'element-plus'
  import { VxeGridInstance, VxeGridListeners, VxeGridPropTypes } from 'vxe-table'
  import { useVxeTable } from '@/hooks/useVxeTableOptionsHook'
  import { Local } from '@/utils/storage'
  import { downloadByUrl } from '@/utils/download'
  import { auth } from '@/utils/authFunction'
  import FileIconsModule from 'file-icons-vue'
  const FileIcons = FileIconsModule.default || FileIconsModule

  import { Splitpanes, Pane } from 'splitpanes'
  import 'splitpanes/dist/splitpanes.css'

  import FileTree from './component/fileTree.vue'
  import EditFile from './component/editFile.vue'
  import ModifyRecord from '@/components/table/modifyRecord.vue'
  import OnlineFilePreview from '@/components/file/OnlineFilePreview.vue'

  import { getAPI } from '@/utils/axios-utils'
  import { SysFileApi } from '@/api-services/system/api'
  import { SysFile, PageFileInput } from '@/api-services/system/models'

  const isImage = (filename: string) => /\.(jpg|jpeg|png|gif|bmp|webp|svg|ico)$/i.test(filename) // 判断是否是图片类型

  const xGrid = ref<VxeGridInstance>()
  // const baseUrl = window.__env__.VITE_API_URL;
  const uploadRef = ref<UploadInstance>()
  const editRef = ref<InstanceType<typeof EditFile>>()
  const fileTreeRef = ref<InstanceType<typeof FileTree>>()

  const state = reactive({
    loading: false,
    queryParams: {
      fileName: undefined,
      filePath: undefined,
      startTime: undefined,
      endTime: undefined
    },
    localPageParam: {
      pageSize: 50 as number,
      defaultSort: { field: 'orderNo', order: 'asc', descStr: 'desc' }
    },
    visible: false,
    fileList: [] as any,
    fileName: '',
    fileType: '相关文件',
    filePreviewViewer: false,
    imagePreviewViewer: false,
    filePreviewUrl: ''
  })

  // 本地存储参数
  const localPageParamKey = 'localPageParam:sysFile'
  // 表格参数配置
  const options = useVxeTable<SysFile>(
    {
      id: 'sysFile',
      name: '文件信息',
      columns: [
        { field: 'seq', type: 'seq', title: '序号', width: 60, fixed: 'left' },
        { field: 'url', title: '缩略图', minWidth: 60, slots: { default: 'row_url' } },
        { field: 'createTime', title: '上传时间', minWidth: 150, showOverflow: 'tooltip' },
        { field: 'fileName', title: '名称', minWidth: 220, headerAlign: 'center', align: 'left', showOverflow: 'tooltip' },
        { field: 'suffix', title: '后缀', minWidth: 80, showOverflow: 'tooltip', slots: { default: 'row_suffix' } },
        { field: 'sizeKb', title: '大小(KB)', minWidth: 80, showOverflow: 'tooltip' },
        { field: 'contentType', title: 'MIME类型', minWidth: 220, headerAlign: 'center', align: 'left', showOverflow: 'tooltip' },
        { field: 'provider', title: '存储位置', minWidth: 150, showOverflow: 'tooltip', slots: { default: 'row_provider' } },
        { field: 'id', title: '存储标识', minWidth: 120, showOverflow: 'tooltip' },
        { field: 'fileType', title: '类别', showOverflow: 'tooltip' },
        { field: 'fileAlias', title: '别名', showOverflow: 'tooltip' },
        { field: 'dataId', title: '业务数据ID', showOverflow: 'tooltip' },
        { field: 'fileMd5', title: 'MD5', showOverflow: 'tooltip' },
        { field: 'record', title: '修改记录', width: 80, showOverflow: 'tooltip', slots: { default: 'row_record' } },
        { field: 'buttons', title: '操作', fixed: 'right', width: 'auto', showOverflow: true, slots: { default: 'row_buttons' } }
      ]
    },
    // vxeGrid配置参数(此处可覆写任何参数)，参考vxe-table官方文档
    {
      // 代理配置
      proxyConfig: { autoLoad: true, ajax: { query: ({ page, sort }) => handleQueryApi(page, sort) } },
      // 排序配置
      sortConfig: { defaultSort: Local.get(localPageParamKey)?.defaultSort || state.localPageParam.defaultSort },
      // 分页配置
      pagerConfig: { pageSize: Local.get(localPageParamKey)?.pageSize || state.localPageParam.pageSize },
      // 工具栏配置
      toolbarConfig: { export: true },
      // 行设置
      cellConfig: { height: 80 }
    }
  )

  // 页面初始化
  onMounted(() => {})

  // 查询api
  const handleQueryApi = async (page: VxeGridPropTypes.ProxyAjaxQueryPageParams, sort: VxeGridPropTypes.ProxyAjaxQuerySortCheckedParams) => {
    const params = Object.assign(state.queryParams, { page: page.currentPage, pageSize: page.pageSize, field: sort.field, order: sort.order, descStr: 'desc' }) as PageFileInput
    return getAPI(SysFileApi).apiSysFilePagePost(params)
  }

  // 查询操作
  const handleQuery = async (reset = false) => {
    options.loading = true
    reset ? await xGrid.value?.commitProxy('reload') : await xGrid.value?.commitProxy('query')
    options.loading = false
  }

  // 重置操作
  const resetQuery = async () => {
    state.queryParams.fileName = undefined
    state.queryParams.filePath = undefined
    state.queryParams.startTime = undefined
    state.queryParams.endTime = undefined
    await xGrid.value?.commitProxy('reload')
  }

  // 打开上传页面
  const showUpload = () => {
    state.fileList = []
    state.visible = true
  }

  // 通过onChanne方法获得文件列表
  const handleChange = (file: any, fileList: []) => {
    state.fileList = fileList
  }

  // 上传
  const handleUpload = async () => {
    if (state.fileList.length < 1) return
    // // 单文件上传
    // await getAPI(SysFileApi).apiSysFileUploadFilePostForm(state.fileList[0].raw, state.fileType);
    // 多文件上传
    var files = state.fileList.map((file: any) => file.raw)
    state.loading = true
    await getAPI(SysFileApi)
      .apiSysFileUploadFilesPostForm(files, state.fileType)
      .finally(() => (state.loading = false))
    handleQuery()
    ElMessage.success('上传成功')
    state.visible = false
  }

  // 下载
  const handleDownload = async (row: any) => {
    // var res = await getAPI(SysFileApi).apiSysFileDownloadFilePost({ id: row.id });
    // downloadStreamFile(res, row.fileName);

    downloadByUrl({ url: row.url!, fileName: row.fileName })
  }

  // 删除
  const handleDelete = (row: any) => {
    ElMessageBox.confirm(`确定删除文件：【${row.fileName}】?`, '提示', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    })
      .then(async () => {
        await getAPI(SysFileApi).apiSysFileDeletePost({ id: row.id })
        handleQuery()
        ElMessage.success('删除成功')
      })
      .catch(() => {})
  }

  // 表格事件
  const gridEvents: VxeGridListeners<SysFile> = {
    // 只对 pager-config 配置时有效，分页发生改变时会触发该事件
    async pageChange({ pageSize }) {
      state.localPageParam.pageSize = pageSize
      Local.set(localPageParamKey, state.localPageParam)
    },
    // 当排序条件发生变化时会触发该事件
    async sortChange({ field, order }) {
      state.localPageParam.defaultSort = { field: field, order: order!, descStr: 'desc' }
      Local.set(localPageParamKey, state.localPageParam)
    },
    // 双击行事件
    async cellDblclick({ row }) {
      if (auth('sysFile/update')) await handleEdit(row)
    }
  }

  // 树组件点击
  const handleNodeChange = async (node: any) => {
    state.queryParams.fileName = undefined
    state.queryParams.filePath = node.path
    state.queryParams.startTime = undefined
    state.queryParams.endTime = undefined
    await handleQuery()
  }

  // 打开编辑页面
  const handleEdit = (row: any) => {
    editRef.value?.openDialog(row)
  }

  // 打开文件预览页面
  const showPreviewDialog = async (row: any) => {
    state.loading = true
    state.fileName = `【${row.fileName}${row.suffix}】`
    state.filePreviewUrl = row.url!
    if (isImage(row.suffix)) {
      state.imagePreviewViewer = true
      state.filePreviewViewer = false
    } else {
      state.filePreviewViewer = true
      state.imagePreviewViewer = false
    }
    state.loading = false
  }
</script>

<style lang="scss" scoped>
  .file-preview-viewer {
    width: 100%;
    height: 100%;
  }
</style>
