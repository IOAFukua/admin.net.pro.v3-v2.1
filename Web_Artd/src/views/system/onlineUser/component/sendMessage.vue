<template>
  <div class="sendMessage-container">
    <el-dialog v-model="state.isShowDialog" draggable :close-on-click-modal="false" width="900px" destroy-on-close>
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle">
            <ele-Edit />
          </el-icon>
          <span> {{ props.title }} </span>
        </div>
      </template>
      <el-form :model="state.ruleForm" ref="ruleFormRef" label-width="auto">
        <el-row :gutter="10">
          <el-col :xs="24" :sm="12" :md="12" :lg="12" :xl="12" class="mb20">
            <el-form-item :label="'标题'" prop="title" :rules="[{ required: true, message: '标题不能为空', trigger: 'blur' }]">
              <el-input v-model="state.ruleForm.title" :placeholder="'标题'" clearable />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="12" :lg="12" :xl="12" class="mb20">
            <el-form-item :label="'类型'">
              <g-sys-dict v-model="state.ruleForm.messageType" code="MessageTypeEnum" render-as="radio" />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="12" :lg="12" :xl="12" class="mb20">
            <el-form-item :label="'收件人'">
              <el-input v-model="state.ruleForm.receiveUserName" :placeholder="'收件人'" disabled />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="12" :md="12" :lg="12" :xl="12" class="mb20">
            <el-form-item :label="'IP地址'">
              <el-input v-model="state.ruleForm.receiveUserId" :placeholder="'IP地址'" disabled />
            </el-form-item>
          </el-col>
          <el-col :xs="24" :sm="24" :md="24" :lg="24" :xl="24">
            <el-form-item :label="'内容'" prop="message" :rules="[{ required: true, message: '内容不能为空', trigger: 'blur' }]">
              <Editor v-model:get-html="state.ruleForm.message" style="height: 400px" />
            </el-form-item>
          </el-col>
        </el-row>
      </el-form>
      <template #footer>
        <span class="dialog-footer">
          <el-button type="primary" icon="ele-Position" @click="submit">
            {{ '发送' }}
          </el-button>
        </span>
      </template>
    </el-dialog>
  </div>
</template>

<script lang="ts" setup name="sendMessage">
  import { reactive, ref } from 'vue'
  import { ElMessage } from 'element-plus'
  import { useUserInfo } from '@/store/userInfo'
  import { storeToRefs } from 'pinia'
  import { useI18n } from 'vue-i18n'

  import Editor from '@/components/editor/index.vue'
  import { signalR } from '../signalR'

  const i18n = useI18n()
  const stores = useUserInfo()
  const { userInfos } = storeToRefs(stores)
  const props = defineProps({
    title: String
  })
  const ruleFormRef = ref()
  const state = reactive({
    isShowDialog: false,
    ruleForm: {} as any
  })

  // 打开弹窗
  const openDialog = (row: any) => {
    ruleFormRef.value?.resetFields()

    var receiveUser = JSON.parse(JSON.stringify(row))
    state.ruleForm.receiveUserIds = [receiveUser.userId]
    state.ruleForm.receiveUserName = receiveUser.realName + '/' + receiveUser.userName
    state.ruleForm.receiveUserId = receiveUser.ip
    state.ruleForm.connectionId = receiveUser.connectionId
    state.ruleForm.sendUserId = userInfos.value.id
    state.isShowDialog = true
  }

  // 发送
  const submit = () => {
    ruleFormRef.value.validate(async (valid: boolean) => {
      if (!valid) return

      // 发送消息给某人（对应后台Hub的方法名称）
      signalR.send('SendMessageToUser', state.ruleForm)
      ElMessage.success('操作成功')
    })
  }

  // 导出对象
  defineExpose({ openDialog })
</script>
