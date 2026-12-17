<template>
  <div class="sys-onlineUser-container">
    <el-drawer v-model="state.isVisible" size="40%">
      <template #header>
        <div style="color: #fff; display: flex; align-items: center">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle">
            <ele-UserFilled />
          </el-icon>
          <span> {{ '在线用户列表' }} </span>
        </div>
      </template>

      <el-card class="full-table" shadow="hover" style="margin-top: 5px">
        <vxe-grid ref="xGrid" class="xGrid-style" v-bind="options">
          <template #toolbar_buttons> </template>
          <template #toolbar_tools> </template>
          <template #empty>
            <el-empty :image-size="200" />
          </template>
          <template #row_buttons="{ row }">
            <el-tooltip :content="'发送消息'" placement="top">
              <el-button icon="ele-Position" text type="primary" @click="openSendMessage(row)"> </el-button>
            </el-tooltip>
            <el-tooltip :content="'强制下线'" placement="top">
              <el-button icon="ele-CircleCloseFilled" text type="danger" v-auth="'sysOnlineUser/forceOffline'" @click="forceOffline(row)"> </el-button>
            </el-tooltip>
          </template>
        </vxe-grid>
      </el-card>
    </el-drawer>

    <SendMessage ref="sendMessageRef" :title="'发送消息'" />
  </div>
</template>

<!-- 在线用户 -->
<script lang="ts" setup>
  import { onMounted, reactive, ref } from 'vue'
  import { ElMessage, ElMessageBox, ElNotification } from 'element-plus'
  import { VxeGridInstance } from 'vxe-table'
  import { useVxeTable } from '@/hooks/useVxeTableOptionsHook'
  import { useSettingStore } from '@/store/modules/setting'
  import { storeToRefs } from 'pinia'
  import { useI18n } from 'vue-i18n'
  import { signalR } from './signalR'

  import SendMessage from '@/views/system/onlineUser/component/sendMessage.vue'

  import { getAPI, clearAccessTokens } from '@/utils/axios-utils'
  import { SysAuthApi, SysOnlineUserApi } from '@/api-services/system/api'
  import { OnlineUser } from '@/api-services/system/models'

  const settingStore = useSettingStore()
  const { onlineNotice } = storeToRefs(settingStore)
  const { t } = useI18n()
  const xGrid = ref<VxeGridInstance>()
  const sendMessageRef = ref<InstanceType<typeof SendMessage>>()
  const state = reactive({
    isVisible: false
  })

  // 表格参数配置
  const options = useVxeTable<OnlineUser>(
    {
      id: 'sysOnlineUser',
      name: '在线用户列表',
      columns: [
        // { type: 'checkbox', width: 40, fixed: 'left' },
        { type: 'seq', title: '序号', width: 50, fixed: 'left' },
        { field: 'userName', title: '账号', minWidth: 110, showOverflow: 'tooltip' },
        { field: 'realName', title: '姓名', minWidth: 110, showOverflow: 'tooltip' },
        { field: 'time', title: '登录时间', minWidth: 120, showOverflow: 'tooltip' },
        { field: 'ip', title: 'IP地址', minWidth: 100, showOverflow: 'tooltip' },
        { field: 'browser', title: '浏览器', minWidth: 160, showOverflow: 'tooltip' },
        // { field: 'connectionId', title: '连接Id', minWidth: 160, showOverflow: 'tooltip', sortable: true },
        { field: 'buttons', title: '操作', fixed: 'right', width: 'auto', showOverflow: true, slots: { default: 'row_buttons' } }
      ]
    },
    // vxeGrid配置参数(此处可覆写任何参数)，参考vxe-table官方文档
    {
      // 代理配置
      proxyConfig: { enabled: false },
      // 分页配置
      pagerConfig: { enabled: false },
      // 工具栏配置
      toolbarConfig: { enabled: false }
    }
  )

  // 页面初始化
  onMounted(async () => {
    // 监听用户在线列表
    signalR.on('OnlineUserList', async (data: any) => {
      options.data = data.userList

      // 上下线通知
      if (!onlineNotice.value) return
      ElNotification({
        title: '提示',
        message: data.online ? `【${data.realName}】上线了` : `【${data.realName}】离开了`,
        type: (data.online ? 'primary' : 'error') as 'primary' | 'error',
        position: 'bottom-right'
      })
    })

    // 监听用户强制下线
    signalR.on('ForceOffline', async (data: any) => {
      await signalR.stop()

      await getAPI(SysAuthApi).apiSysAuthLogoutPost()
      clearAccessTokens()
    })
  })

  // 打开页面
  const openDrawer = async () => {
    state.isVisible = true

    // 获取用户在线列表
    var res = await getAPI(SysOnlineUserApi).apiSysOnlineUserOnlineUserListGet()
    options.data = res.data.result ?? []
  }

  // 发送消息
  const openSendMessage = (row: any) => {
    sendMessageRef.value?.openDialog(row)
  }

  // 强制下线
  const forceOffline = async (row: any) => {
    ElMessageBox.confirm(t('list.confirmKickAccount', { account: row.realName }), '提示', {
      confirmButtonText: '确认',
      cancelButtonText: '取消',
      type: 'warning'
    })
      .then(async () => {
        // 强制用户下线（对应后台Hub的方法名称）
        await signalR.send('ForceOffline', { connectionId: row.connectionId }).catch(function (err: any) {
          ElMessage.error(err)
        })
      })
      .catch(() => {})
  }

  // 导出对象
  defineExpose({ openDrawer })
</script>

<style lang="scss" scoped>
  :deep(.el-drawer__body) {
    padding: 5px;
    display: flex;
    flex-direction: column;
    height: 100%;
  }
  .full-table {
    flex: 1;

    :deep(.el-card__body) {
      height: 100%;
      display: flex;
      flex-direction: column;
    }
  }
</style>
