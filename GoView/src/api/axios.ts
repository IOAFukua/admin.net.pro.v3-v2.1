import axios, { AxiosResponse, AxiosRequestConfig, Axios, AxiosError, InternalAxiosRequestConfig } from 'axios'
import { RequestHttpHeaderEnum, ResultEnum, ModuleTypeEnum } from '@/enums/httpEnum'
import { PageEnum, ErrorPageNameMap } from '@/enums/pageEnum'
import { StorageEnum } from '@/enums/storageEnum'
import { axiosPre } from '@/settings/httpSetting'
import { SystemStoreEnum, SystemStoreUserInfoEnum } from '@/store/modules/systemStore/systemStore.d'
import { redirectErrorPage, getLocalStorage, setLocalStorage, routerTurnByName, isPreview } from '@/utils'
import { fetchAllowList } from './axios.config'
import includes from 'lodash/includes'
import { useSystemStore } from '@/store/modules/systemStore/systemStore'

export interface MyResponseType<T> {
  code: ResultEnum
  data: T
  message: string
}

export interface MyRequestInstance extends Axios {
  <T = any>(config: AxiosRequestConfig): Promise<MyResponseType<T>>
}

const axiosInstance = axios.create({
  baseURL: `${import.meta.env.PROD ? import.meta.env.VITE_PRO_PATH : ''}${axiosPre}`,
  timeout: ResultEnum.TIMEOUT
}) as unknown as MyRequestInstance

const accessTokenKey = 'access-token'
const refreshAccessTokenKey = `x-${accessTokenKey}`

axiosInstance.interceptors.request.use(
  (config: InternalAxiosRequestConfig) => {
    // 白名单校验
    if (includes(fetchAllowList, config.url)) return config
    // 获取 token
    const info = getLocalStorage(StorageEnum.GO_SYSTEM_STORE)
    // 重新登录
    if (!info) {
      routerTurnByName(PageEnum.BASE_LOGIN_NAME)
      return config
    }
    const userInfo = info[SystemStoreEnum.USER_INFO]
    const token = userInfo[SystemStoreUserInfoEnum.USER_TOKEN] || ''
    const refreshToken = userInfo[SystemStoreUserInfoEnum.REFRESH_TOKEN] || ''

    config.headers[userInfo[SystemStoreUserInfoEnum.TOKEN_NAME] || 'Authorization'] = `Bearer ${token}`

    const jwt: any = decryptJWT(token)
    if (jwt && jwt.exp) {
      const exp = getJWTDate(jwt.exp as number)
      if (new Date() >= exp && refreshToken) {
        config.headers['X-Authorization'] = `Bearer ${refreshToken}`
      }
    }

    return config
  },
  (err: AxiosError) => {
    Promise.reject(err)
  }
)

// 响应拦截器
axiosInstance.interceptors.response.use(
  (res: AxiosResponse) => {
    // 预览页面错误不进行处理
    if (isPreview()) {
      return Promise.resolve(res.data)
    }

    const accessToken = res.headers[accessTokenKey]
    const refreshToken = res.headers[refreshAccessTokenKey]

    // 判断是否是无效 token
    if (accessToken === 'invalid_token') {
      clearAccessTokens()
    }
    // 判断是否存在刷新 token，如果存在则存储在本地
    else if (refreshToken && accessToken && accessToken !== 'invalid_token') {
      updateTokens(accessToken, refreshToken)
    }

    const { code } = res.data as { code: number }

    if (code === undefined || code === null) return Promise.resolve(res.data)

    // 成功
    if (code === ResultEnum.SUCCESS) {
      return Promise.resolve(res.data)
    }

    // 登录过期
    if (code === ResultEnum.TOKEN_OVERDUE) {
      clearAccessTokens()
      window['$message'].error(window['$t']('http.token_overdue_message'))
      routerTurnByName(PageEnum.BASE_LOGIN_NAME)
      return Promise.resolve(res.data)
    }

    // 固定错误码重定向
    if (ErrorPageNameMap.get(code)) {
      redirectErrorPage(code)
      return Promise.resolve(res.data)
    }

    // 提示错误
    window['$message'].error(window['$t']((res.data as any).msg))
    return Promise.resolve(res.data)
  },
  (err: AxiosError) => {
    const status = err.response?.status
    switch (status) {
      case 401:
        routerTurnByName(PageEnum.BASE_LOGIN_NAME)
        Promise.reject(err)
        break

      default:
        Promise.reject(err)
        break
    }
  }
)

export default axiosInstance

/**
 * 更新 token 到本地存储
 * @param accessToken access token
 * @param refreshToken refresh token
 * @returns
 */
export function updateTokens(accessToken?: string, refreshToken?: string) {
  const systemStore = useSystemStore()
  const info = getLocalStorage(StorageEnum.GO_SYSTEM_STORE)
  if (!info) return

  const userInfo = info[SystemStoreEnum.USER_INFO] || {}

  if (accessToken) {
    userInfo[SystemStoreUserInfoEnum.USER_TOKEN] = accessToken
  }
  if (refreshToken) {
    userInfo[SystemStoreUserInfoEnum.REFRESH_TOKEN] = refreshToken
  }

  systemStore.setItem(SystemStoreEnum.USER_INFO, userInfo)
}

/**
 * 清空本地存储 token
 * @returns
 */
export function clearAccessTokens() {
  const systemStore = useSystemStore()
  const info = getLocalStorage(StorageEnum.GO_SYSTEM_STORE)
  if (!info) return

  const userInfo = info[SystemStoreEnum.USER_INFO] || {}
  delete userInfo[SystemStoreUserInfoEnum.USER_TOKEN]
  delete userInfo[SystemStoreUserInfoEnum.REFRESH_TOKEN]

  systemStore.setItem(SystemStoreEnum.USER_INFO, userInfo)
}

/**
 * 解密 JWT token 的信息
 * @param token jwt token 字符串
 * @returns <any>object
 */
export function decryptJWT(token: string): any {
  token = token.replace(/_/g, '/').replace(/-/g, '+')
  var json = decodeURIComponent(escape(window.atob(token.split('.')[1])))
  return JSON.parse(json)
}

/**
 * 将 JWT 时间戳转换成 Date
 * @description 主要针对 `exp`，`iat`，`nbf`
 * @param timestamp 时间戳
 * @returns Date 对象
 */
export function getJWTDate(timestamp: number): Date {
  return new Date(timestamp * 1000)
}
