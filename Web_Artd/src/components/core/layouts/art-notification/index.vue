<!-- 通知组件 -->
<template>
  <Teleport to="body">
    <div
      class="art-notification-panel art-card-sm !shadow-xl"
      :style="{
        transform: show ? 'scaleY(1)' : 'scaleY(0.9)',
        opacity: show ? 1 : 0,
        zIndex: 100
      }"
      v-show="visible"
      @click.stop
    >
      <el-tabs stretch class="content-box">
        <el-tab-pane label="消息/站内信">
          <template #label>
            <el-icon><ele-Bell /></el-icon>
            <span style="margin-left: 5px">消息/站内信</span>
          </template>
          <div class="notice-box">
            <template v-if="noticeList.length > 0">
              <div class="notice-item" v-for="(v, k) in noticeList" :key="k" @click="viewNoticeDetail(v)" v-show="v.readStatus == 1 ? false : true">
                <div class="notice-item-icon">
                  <el-icon size="24" color="var(--el-color-primary)">
                    <ele-Notification v-if="v.type == 1" />
                    <ele-Message v-else />
                  </el-icon>
                </div>
                <div class="flex-1 pr-[15px]">
                  <div class="notice-title">{{ v.title }}</div>
                  <div class="notice-content">{{ removeHtmlSub(v.content) }}</div>
                  <div class="notice-time">{{ v.publicTime }}</div>
                </div>
              </div>
            </template>
            <el-empty v-else description="暂无消息" style="height: 85%"></el-empty>
          </div>
          <div class="notice-foot" @click="goToNotice" v-if="noticeList.length > 0">{{ '查看所有消息' }}</div>
        </el-tab-pane>

        <el-tab-pane label="我的">
          <template #label>
            <el-icon><ele-Position /></el-icon>
            <span style="margin-left: 5px">我的</span>
          </template>
          <div class="notice-box" style="height: 435px">
            <el-empty description="暂无消息" style="height: 85%"></el-empty>
          </div>
        </el-tab-pane>
      </el-tabs>
    </div>

    <el-dialog v-model="state.dialogVisible" draggable width="769px">
      <template #header>
        <div style="color: #fff">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle">
            <ele-Bell />
          </el-icon>
          <span> 详情 </span>
        </div>
      </template>
      <div class="w-e-text-container">
        <div v-html="state.content" data-slate-editor></div>
      </div>
      <!-- <template #footer>
        <span class="dialog-footer">
          <el-button type="primary" @click="state.dialogVisible = false"> 确认 </el-button>
        </span>
      </template> -->
    </el-dialog>
  </Teleport>
</template>

<script setup lang="ts">
  import { reactive, ref, watch } from 'vue'
  import { router } from '@/router'
  import commonFunction from '@/utils/commonFunction'
  import '@wangeditor/editor/dist/css/style.css'

  import { getAPI } from '@/utils/axios-utils'
  import { SysNoticeApi } from '@/api-services/system/api'

  defineOptions({ name: 'ArtNotification' })

  const props = defineProps<{
    value: boolean
    noticeList: any
  }>()
  const { removeHtmlSub } = commonFunction()
  const visible = ref(false)
  const show = ref(false)
  const state = reactive({
    dialogVisible: false,
    content: ''
  })
  const emit = defineEmits<{
    'update:value': [value: boolean]
  }>()
  // 前往通知中心点击
  const goToNotice = () => {
    router.push('/dashboard/notice')
  }
  // 查看消息详情
  const viewNoticeDetail = async (notice: any) => {
    state.content = notice.content
    state.dialogVisible = true

    // 设置已读
    // notice.readStatus = 1
    // await getAPI(SysNoticeApi).apiSysNoticeSetReadPost({ id: notice.id })
  }
  // 动画管理
  const useNotificationAnimation = () => {
    const showNotice = (open: boolean) => {
      if (open) {
        visible.value = true
        setTimeout(() => {
          show.value = true
        }, 5)
      } else {
        show.value = false
        setTimeout(() => {
          visible.value = false
        }, 350)
      }
    }

    return {
      showNotice
    }
  }

  // 组合所有逻辑
  const { showNotice } = useNotificationAnimation()

  // 监听属性变化
  watch(
    () => props.value,
    (newValue) => {
      showNotice(newValue)
    }
  )
</script>

<style scoped>
  @reference '@styles/core/tailwind.css';

  .art-notification-panel {
    @apply absolute
     top-14.5
     right-5
     w-90
     h-125
     overflow-hidden
     transition-all
     duration-300
     origin-top
     will-change-[top,left]
     max-[640px]:top-[65px]
     max-[640px]:right-0
     max-[640px]:w-full
     max-[640px]:h-[80vh];
  }

  .bar-active {
    color: var(--theme-color) !important;
    border-bottom: 2px solid var(--theme-color);
  }

  .scrollbar-thin::-webkit-scrollbar {
    width: 5px !important;
  }

  .dark .scrollbar-thin::-webkit-scrollbar-track {
    background-color: var(--default-box-color);
  }

  .dark .scrollbar-thin::-webkit-scrollbar-thumb {
    background-color: #222 !important;
  }

  .content-box {
    font-size: 12px;
    .notice-box {
      height: 400px;
      padding: 0 5px;
      overflow-y: auto;
    }
    .notice-item {
      display: flex;
      align-items: center;
      padding: 10px 0;
      border-bottom: 1px dashed var(--el-border-color);

      .notice-item-icon {
        margin: 0 15px;
        display: inline-flex;
        justify-content: center;
        align-items: center;
      }

      &:hover {
        background-color: var(--el-color-primary-light-9);
        cursor: pointer;
      }
      .notice-title {
        font-size: 14px;
        font-weight: 600;
      }
      .notice-content {
        color: var(--el-text-color-secondary);
        margin: 10px 0;
      }
      .notice-time {
        color: var(--el-text-color-secondary);
        text-align: right;
      }
    }
  }
  .notice-foot {
    height: 35px;
    width: 100%;
    color: var(--el-color-primary);
    font-size: 14px;
    cursor: pointer;
    background-color: #fff;
    display: flex;
    align-items: center;
    justify-content: center;

    border-top: 1px solid #eee;
    padding-top: 9px;
  }
</style>
