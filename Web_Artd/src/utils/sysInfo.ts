import { updateIdleTimeout } from '@/utils/idleTimeout'
import { feature, getAPI } from '@/utils/axios-utils'
import { SysTenantApi } from '@/api-services/system/api'
import { useSettingStore } from '@/store/modules/setting'
const settingStore = useSettingStore()

// 加载系统信息
export async function loadSysInfo(tenantid: number) {
  const [err, res] = await feature(getAPI(SysTenantApi).apiSysTenantSysInfoTenantIdGet(Number(tenantid)))
  if (res.data.type != 'success' || res.data.result == null) return

  const data = res.data.result
  // 系统logo
  settingStore.setLogoUrl(data.logo)
  // 主标题
  settingStore.setGlobalTitle(data.title)
  // 副标题
  settingStore.setGlobalViceTitle(data.viceTitle)
  // 系统说明
  settingStore.setGlobalViceTitleMsg(data.viceDesc)
  // Icp备案信息
  settingStore.setIcp(data.icp)
  // Icp备案链接
  settingStore.setIcpUrl(data.icpUrl)
  // 版权说明
  settingStore.setCopyright(data.copyright)
  // 开启用户注册
  settingStore.setSignUp(data.signUp)
  // 开启登录验证码
  settingStore.setCaptcha(data.captcha ?? true)
  // 水印
  settingStore.setWatermarkVisible(data.watermark != null)
  settingStore.setWatermarkText(data.watermark)
  // 密码加解密公匙
  window.__env__.VITE_SM_PUBLIC_KEY = data.publicKey
  // 系统主题颜色
  settingStore.setElementTheme(data.themeColor)

  // 更新 favicon
  updateFavicon(data.logo)

  // 更新空闲超时时间
  updateIdleTimeout(data.idleTimeout ?? 0)
}

// 更新 favicon
export const updateFavicon = (url: string): void => {
  const favicon = document.getElementById('favicon') as HTMLAnchorElement
  favicon!.href = url ? url : 'data:;base64,='
}
