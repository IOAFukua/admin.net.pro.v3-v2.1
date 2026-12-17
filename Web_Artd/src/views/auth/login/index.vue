<!-- 登录页面 -->
<template>
  <div class="flex w-full h-screen">
    <LoginLeftView />

    <div class="relative flex-1">
      <AuthTopBar />

      <div class="auth-right-wrap">
        <div class="form">
          <h3 class="title">{{ globalTitle }}</h3>
          <p class="sub-title">{{ $t('login.subTitle') }}</p>
          <ElForm ref="formRef" :model="formData" :rules="rules" :key="formKey" size="default" @keyup.enter="handleSubmit" style="margin-top: 25px">
            <ElFormItem prop="account" class="mb20">
              <ElInput class="custom-height" v-model.trim="formData.account" :placeholder="$t('login.placeholder.username')"> </ElInput>
            </ElFormItem>
            <ElFormItem prop="password" class="mb20">
              <ElInput class="custom-height" :placeholder="$t('login.placeholder.password')" v-model.trim="formData.password" type="password" autocomplete="off" show-password />
            </ElFormItem>
            <ElFormItem v-if="captcha" prop="code">
              <ElCol :span="15">
                <ElInput class="custom-height" ref="codeRef" text maxlength="4" placeholder="请输入验证码" v-model="formData.code" clearable autocomplete="off" @keyup.enter.native="handleSubmit">
                  <template #prefix> </template>
                </ElInput>
              </ElCol>
              <ElCol :span="1"></ElCol>
              <ElCol :span="8">
                <div :class="[expirySeconds > 0 ? 'login-content-code' : 'login-content-code-expired']" @click="getCaptcha">
                  <div style="width: 130px; height: 38px; text-align: center; cursor: pointer" v-if="captchaImage == ''">
                    <ArtSvgIcon icon="ri:loader-2-fill" class="text-2xl text-red-400" />
                  </div>
                  <img class="login-content-code-img" width="130px" height="40px" :src="captchaImage" style="cursor: pointer" v-else />
                </div>
              </ElCol>
            </ElFormItem>
            <!-- 推拽验证 -->
            <div v-if="captcha" class="relative pb-5 mt-6">
              <div class="relative z-[2] overflow-hidden select-none rounded-lg border border-transparent tad-300" :class="{ '!border-[#FF4E4F]': !isPassing && isClickPass }">
                <ArtDragVerify
                  ref="dragVerify"
                  v-model:value="isPassing"
                  :text="$t('login.sliderText')"
                  textColor="var(--art-gray-700)"
                  :successText="$t('login.sliderSuccessText')"
                  progressBarBg="var(--main-color)"
                  :background="isDark ? '#26272F' : '#F1F1F4'"
                  handlerBg="var(--default-box-color)"
                />
              </div>
              <p class="absolute top-0 z-[1] px-px mt-2 text-xs text-[#f56c6c] tad-300" :class="{ 'translate-y-10': !isPassing && isClickPass }">
                {{ $t('login.placeholder.slider') }}
              </p>
            </div>
            <div style="margin-top: 30px">
              <ElButton class="w-full custom-height" icon="ele-Promotion" type="primary" @click="handleSubmit" :loading="loading" v-ripple>
                {{ $t('login.btnText') }}
              </ElButton>
            </div>
            <div style="font-size: 12px; margin-top: 20px; color: var(--el-text-color-placeholder)">
              温馨提示：建议使用谷歌、火狐、Microsoft Edge版本 146.0.3856.84 及以上浏览器，360浏览器请使用极速模式
            </div>
          </ElForm>
          <div v-if="signUp" class="mt-5 text-sm text-right text-gray-600">
            <!-- <div class="mt-5 text-sm text-right text-gray-600"> -->
            <span>{{ $t('login.noAccount') }}</span>
            <RouterLink class="text-theme" :to="{ name: 'Register' }">{{ $t('login.register') }}</RouterLink>
          </div>
        </div>
      </div>
      <div class="copyright text-[12px]" :class="[icp ? 'mb20' : 'mt5']">{{ copyright }}</div>
      <div v-if="icp" class="icp mt5">
        <el-link :href="icpUrl" target="_blank">{{ icp }}</el-link>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
  import { useUserStore } from '@/store/modules/user'
  import { useI18n } from 'vue-i18n'
  import { HttpError } from '@/utils/http/error'
  import { ElNotification, type FormInstance, type FormRules } from 'element-plus'
  import { useSettingStore } from '@/store/modules/setting'
  import { sm2 } from 'sm-crypto-v2'
  import ArtSvgIcon from '@/components/core/base/art-svg-icon/index.vue'

  // 引入系统信息
  import { loadSysInfo } from '@/utils/sysInfo'
  import { Local, Session } from '@/utils/storage'
  import { accessTokenKey, feature, getAPI } from '@/utils/axios-utils'
  import { SysAuthApi } from '@/api-services/system/api'
  import { useUserInfo } from '@/store/userInfo'
  // import { mittBus } from '@/utils/sys'
  // import logo from '@/assets/images/logo.png'

  defineOptions({ name: 'Login' })

  const settingStore = useSettingStore()
  const { isDark, signUp, captcha, icp, icpUrl, copyright, globalTitle } = storeToRefs(settingStore)
  const { t } = useI18n()
  const formKey = ref(0)
  const expirySeconds = ref(60 as any) // 验证码过期时间

  const isPassing = ref(false)

  const userStore = useUserStore()
  const userInfoStore = useUserInfo()
  const router = useRouter()
  const isClickPass = ref(false)

  const formRef = ref<FormInstance>()

  const formData = reactive({
    account: import.meta.env.VITE_DEFAULT_USER,
    password: import.meta.env.VITE_DEFAULT_USER_PASSWORD,
    code: '',
    codeId: 0 as any
  })

  const rules = computed<FormRules>(() => ({
    account: [{ required: true, message: t('login.placeholder.username'), trigger: 'blur' }],
    password: [{ required: true, message: t('login.placeholder.password'), trigger: 'blur' }]
  }))

  const loading = ref(false)
  // 验证码图片
  const captchaImage = ref('')
  // 验证码过期计时器
  let timer: any = null

  const { locale } = useI18n()
  const route = useRoute()

  //验证码过期显示文本
  const captchaExpired = computed(() => '验证码已过期')
  // 监听语言切换，重置表单
  watch(locale, () => {
    formKey.value++
  })
  onMounted(async () => {
    // 获取租户Id标识
    if (!route.query.tid) Local.remove('tid')
    let tenantid = Number(route.query.tid)
    if (isNaN(tenantid)) {
      tenantid = 0
    } else if (tenantid > 99999) {
      Local.set('tid', tenantid)
    }
    await loadSysInfo(tenantid)
    if (captcha.value) {
      // 获取验证码
      getCaptcha()
      // 注册验证码过期计时器
      timer = setInterval(() => {
        if (expirySeconds.value > 0) expirySeconds.value -= 1
      }, 1000)
    }
  })

  // 获取验证码
  const getCaptcha = async () => {
    if (!captcha.value) return

    formData.code = ''
    const res = await getAPI(SysAuthApi)
      .apiSysAuthCaptchaGet()
      .then((res) => {
        return res.data.result
      })

    captchaImage.value = 'data:text/html;base64,' + res?.img
    expirySeconds.value = res?.expirySeconds
    formData.codeId = res?.id
  }

  // 登录
  const handleSubmit = async () => {
    if (!formRef.value) return
    // 确保 window.__env__ 已初始化并从正确位置读取 publicKey
    if (!(window as any).__env__) {
      ;(window as any).__env__ = {}
    }
    const publicKey = (window as any).__env__?.VITE_SM_PUBLIC_KEY || ''
    try {
      // 表单验证
      const valid = await formRef.value.validate()
      if (!valid) return
      // 拖拽验证
      if (captcha.value && !isPassing.value) {
        isClickPass.value = true
        return
      }
      loading.value = true

      // 登录请求
      const password = sm2.doEncrypt(formData.password, publicKey, 1)
      const tenantid = route.query.tid ?? 0
      const [err, res] = await feature(
        getAPI(SysAuthApi).apiSysAuthLoginPost({
          ...formData,
          password: password,
          tenantId: Number(tenantid)
        })
      )
      if (err) {
        if (captcha.value) getCaptcha() // 重新获取验证码
        return
      }
      if (res.data.result?.accessToken == undefined) {
        if (captcha.value) getCaptcha() // 重新获取验证码
        ElMessage.error(t('account.loginfail'))
        return
      }
      await saveTokenAndInitRoutes(res.data.result?.accessToken, res.data.result?.refreshToken)
    } catch (error) {
      // 处理 HttpError
      if (error instanceof HttpError) {
        // console.log(error.code)
      } else {
        // 处理非 HttpError
        // ElMessage.error('登录失败，请稍后重试')
        console.error('[Login] Unexpected error:', error)
      }
    } finally {
      loading.value = false
    }
  }

  // 保持Token并初始化路由
  const saveTokenAndInitRoutes = async (accessToken: string | any, refreshAccessToken: string | any) => {
    // 缓存token
    Local.set(accessTokenKey, accessToken)
    // Local.set(refreshAccessTokenKey, refreshAccessToken);
    Session.set('token', accessToken)
    // 存储 token 和登录状态
    userStore.setToken(accessToken, refreshAccessToken)
    userStore.setLoginStatus(true)
    // 登录成功处理
    showLoginSuccessNotice()

    // 获取 redirect 参数，如果存在则跳转到指定页面，否则跳转到首页
    const redirect = route.query.redirect as string
    router.push(redirect || '/')
  }
  // 登录成功提示
  const showLoginSuccessNotice = () => {
    // // 触发礼花效果，使用logo图片
    // mittBus.emit('triggerFireworks', logo)
    setTimeout(() => {
      ElNotification({
        title: t('login.success.title'),
        type: 'success',
        duration: 2500,
        zIndex: 10000,
        message: `${t('login.success.message')}, ${userInfoStore.userInfos.realName}!`
      })
    }, 1000)
  }
</script>

<style scoped>
  @import './style.css';
</style>

<style lang="scss" scoped>
  :deep(.el-select__wrapper) {
    height: 40px !important;
  }
  .login-content-code {
    display: flex;
    align-items: center;
    justify-content: space-around;
    position: relative;

    .login-content-code-img {
      width: 100%;
      height: 40px;
      line-height: 40px;
      background-color: #ffffff;
      border: 1px solid rgb(220, 223, 230);
      cursor: pointer;
      transition: all ease 0.2s;
      border-radius: 4px;
      user-select: none;

      &:hover {
        border-color: #c0c4cc;
        transition: all ease 0.2s;
      }
    }
  }

  .login-content-code-expired {
    @extend .login-content-code;

    &::before {
      content: v-bind(captchaExpired);
      position: absolute;
      top: 0;
      left: 0;
      right: 0;
      bottom: 0;
      border-radius: 4px;
      background-color: rgba(0, 0, 0, 0.5);
      color: #ffffff;
      display: flex;
      align-items: center;
      justify-content: center;
    }
  }
  :deep(.copyright),
  :deep(.icp) {
    position: absolute;
    bottom: 1%;
    transform: translateX(-50%);
    white-space: nowrap;
    line-height: 1;
  }
  :deep(.el-link) {
    font-size: 11px;
  }

  @media screen and (min-width: 1200px) {
    .login-right-warp {
      width: 500px;
    }

    .copyright,
    .icp {
      left: 50%;
      color: var(--el-text-color-secondary);
    }

    .icp {
      .el-link {
        color: var(--el-text-color-secondary);
      }
    }
  }

  @media screen and (max-width: 1200px) {
    .login-right-warp {
      width: 100%;
    }
    .copyright,
    .icp {
      left: 50%;
      color: var(--el-color-white);
    }

    .icp {
      .el-link {
        color: var(--el-color-white);
      }
    }

    .change-language {
      display: none;
    }
  }

  @media screen and (max-width: 580px) {
    .copyright,
    .icp {
      left: 50%;
      color: var(--el-text-color-secondary);
    }

    .icp {
      .el-link {
        color: var(--el-text-color-secondary);
      }
    }
  }

  /* 当高度变小时隐藏版权信息 */
  @media screen and (max-height: 600px) {
    .copyright,
    .icp {
      display: none;
    }
  }
</style>
