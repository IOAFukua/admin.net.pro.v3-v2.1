<!-- 用户菜单 -->
<template>
  <ElPopover
    ref="userMenuPopover"
    placement="bottom-end"
    :width="240"
    :hide-after="0"
    :offset="10"
    trigger="click"
    :show-arrow="false"
    popper-class="user-menu-popover"
    popper-style="padding: 5px 16px;"
  >
    <template #reference>
      <!-- <ArtLogo class="pr-0.5" /> -->
      <div class="flex items-center cursor-pointer">
        <el-tooltip effect="dark" placement="left">
          <template #content>
            账号：{{ userInfoStore.userInfos.account }}<br />
            姓名：{{ userInfoStore.userInfos.realName }}<br />
            电话：{{ userInfoStore.userInfos.phone }}<br />
            邮箱：{{ userInfoStore.userInfos.email }}<br />
            部门：{{ userInfoStore.userInfos.orgName }}<br />
            职位：{{ userInfoStore.userInfos.posName }}<br />
          </template>

          <img :src="userInfoStore.userInfos.avatar" class="w-[25px] h-[25px] rounded-[100%] mr5" />
        </el-tooltip>
        <span class="mr-[7px]">
          {{ userInfoStore.userInfos.realName == '' ? userInfoStore.userInfos.account : userInfoStore.userInfos.realName }}
        </span>
      </div>
    </template>
    <template #default>
      <div class="pt-3">
        <div class="flex-c pb-1 px-0">
          <img class="w-10 h-10 mr-3 ml-0 overflow-hidden rounded-full float-left" :src="userInfoStore.userInfos.avatar" />
          <div class="w-[calc(100%-60px)] h-full">
            <span class="block text-sm font-medium text-g-800 truncate">{{ userInfoStore.userInfos.realName }}</span>
            <span class="block mt-0.5 text-xs text-g-500 truncate">{{ userInfoStore.userInfos.account }}</span>
          </div>
        </div>
        <ul class="py-4 mt-3 border-t border-g-300/80">
          <li class="btn-item" @click="goPage('/system/userCenter')">
            <ArtSvgIcon icon="ri:user-3-line" />
            <span>{{ $t('topBar.user.userCenter') }}</span>
          </li>
          <li class="btn-item" @click="toClearCache()">
            <ArtSvgIcon icon="ri:book-2-line" />
            <span>{{ $t('topBar.user.clearCache') }}</span>
          </li>
          <li class="btn-item" @click="lockScreen()">
            <ArtSvgIcon icon="ri:lock-line" />
            <span>{{ $t('topBar.user.lockScreen') }}</span>
          </li>
          <div class="w-full h-px my-2 bg-g-300/80"></div>
          <div class="log-out c-p" @click="loginOut">
            <ArtSvgIcon icon="ri:logout-box-r-line" />
            {{ $t('topBar.user.logout') }}
          </div>
        </ul>
      </div>
    </template>
  </ElPopover>
</template>

<script setup lang="ts">
  import { useI18n } from 'vue-i18n'
  import { useRouter } from 'vue-router'
  import { ElMessageBox } from 'element-plus'
  import { useUserInfo } from '@/store/userInfo'
  import { WEB_LINKS } from '@/utils/constants'
  import { mittBus } from '@/utils/sys'
  import { clearAccessTokens, getAPI } from '@/utils/axios-utils'
  import { SysAuthApi } from '@/api-services/system/api'
  import { Local, Session } from '@/utils/storage'
  import { useUserStore } from '@/store/modules/user'
  defineOptions({ name: 'ArtUserMenu' })

  const router = useRouter()
  const { t } = useI18n()
  const userInfoStore = useUserInfo()
  const userMenuPopover = ref()
  const userStore = useUserStore()

  /**
   * 页面跳转
   * @param {string} path - 目标路径
   */
  const goPage = (path: string): void => {
    router.push(path)
  }

  /**
   * 打开文档页面
   */
  const toClearCache = (): void => {
    Session.clear()
    Local.clear()
    window.location.reload()
  }

  /**
   * 打开锁屏功能
   */
  const lockScreen = (): void => {
    mittBus.emit('openLockScreen')
  }

  /**
   * 用户登出确认
   */
  const loginOut = (): void => {
    closeUserMenu()
    ElMessageBox({
      closeOnClickModal: false,
      closeOnPressEscape: false,
      title: t('topBar.user.logOutTitle'),
      message: t('topBar.user.logOutMessage'),
      type: 'warning',
      showCancelButton: true,
      confirmButtonText: t('topBar.user.logOutConfirm'),
      cancelButtonText: t('topBar.user.logOutCancel'),
      // buttonSize: 'default',
      beforeClose: async (action, instance, done) => {
        if (action === 'confirm') {
          instance.confirmButtonLoading = true
          instance.confirmButtonText = t('topBar.user.logOutExit')
          try {
            await getAPI(SysAuthApi).apiSysAuthLogoutPost()
          } catch (error) {
            console.error(error)
          }
          instance.confirmButtonLoading = false
          done()
        } else {
          done()
        }
      }
    })
      .then(async () => {
        clearAccessTokens()
      })
      .catch(() => {})
  }

  /**
   * 关闭用户菜单弹出层
   */
  const closeUserMenu = (): void => {
    setTimeout(() => {
      userMenuPopover.value.hide()
    }, 100)
  }
</script>

<style scoped>
  @reference '@styles/core/tailwind.css';

  @layer components {
    .btn-item {
      @apply flex items-center p-2 mb-3 select-none rounded-md cursor-pointer last:mb-0;

      span {
        @apply text-sm;
      }

      .art-svg-icon {
        @apply mr-2 text-base;
      }

      &:hover {
        background-color: var(--art-gray-200);
      }
    }
  }

  .log-out {
    @apply py-1.5
    mt-5
    text-xs
    text-center
    border
    border-g-400
    rounded-md
    transition-all
    duration-200
    hover:shadow-xl;
  }
</style>
