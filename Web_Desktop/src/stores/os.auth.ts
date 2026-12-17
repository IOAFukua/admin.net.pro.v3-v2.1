import { defineStore } from 'pinia';
import { ref } from 'vue';
import type { AuthUser } from '/@/types';
import { encryptSM2 } from '../utils/sm2';
import { accessTokenKey, refreshAccessTokenKey, getToken, clearAccessTokens } from '/@/utils/request';
import { getAPI } from '/@/utils/axios-utils';
import { SysAuthApi, SysUserApi } from '/@/api-services/_system/api';
import { Local, Session } from '/@/utils/storage';
import { useOsLogsStore } from './os.logs';

// 日志辅助函数 - 避免循环依赖
function logMessage(category: string, action: string, details: string) {
  const logsStore = useOsLogsStore();
  logsStore.addLog(category as any, action, details);
}

export const useOsAuthStore = defineStore('os.auth', () => {
  // 认证状态
  const isLoggedIn = ref(false);
  const currentUser = ref<AuthUser | null>(null);
  const token = ref<string | null>(getToken());

  // 保存 Token 到本地存储
  function saveTokens(accessToken: string, refreshToken: string, remember?: boolean) {
    if (remember) {
      Local.set(accessTokenKey, accessToken);
      Local.set(refreshAccessTokenKey, refreshToken);
    } else {
      Session.set(accessTokenKey, accessToken);
      Session.set(refreshAccessTokenKey, refreshToken);
    }
    // 同时保存到 Session 的 'token' key，供 axios 请求拦截器使用
    Session.set('token', accessToken);
  }

  async function getAuthUser(accessToken: string) {
    // 获取用户信息
    const userInfoResponse = await getAPI(SysUserApi).apiSysUserBaseInfoGet();
    const userInfo = userInfoResponse.data.result;
    if (!userInfo) {
      throw new Error('获取用户信息失败');
    }

    // 获取用户权限
    const authInfoResponse = await getAPI(SysAuthApi).apiSysAuthUserInfoGet();
    const authInfo = authInfoResponse.data.result;
    if (!authInfo) {
      throw new Error('获取用户权限失败');
    }

    const authUser: AuthUser = {
      id: String(userInfo.id ?? ''),
      account: userInfo.account ?? '',
      username: userInfo.account ?? '',
      nickname: userInfo.realName ?? userInfo.nickName ?? '',
      email: userInfo.email ?? '',
      avatar: userInfo.avatar ?? '',
      token: accessToken ?? '',
      roles: authInfo.roles || [],
      permissions: authInfo.apis || [],
    };
    return authUser;
  }

  // 登录
  async function login(credentials: {
    username: string;
    password: string;
    remember?: boolean;
    captcha?: string;
    captchaId?: string;
  }) {
    // 使用真实 API 登录
    try {
      // SM2 加密密码
      const encryptedPassword = encryptSM2(credentials.password);

      // 调用登录 API
      const loginResponse = await getAPI(SysAuthApi).apiSysAuthLoginPost({
        account: credentials.username,
        password: encryptedPassword,
        code: credentials.captcha,
        codeId: credentials.captchaId,
      } as any);

      const loginResult = loginResponse.data.result;
      if (!loginResult) {
        throw new Error('登录响应缺少结果');
      }

      // 保存 Token
      const accessToken = loginResult.accessToken;
      const refreshToken = loginResult.refreshToken;
      if (!accessToken || !refreshToken) {
        throw new Error('登录响应缺少Token');
      }
      saveTokens(accessToken, refreshToken, credentials.remember);

      const authUser = await getAuthUser(accessToken);

      currentUser.value = authUser;
      token.value = accessToken;
      isLoggedIn.value = true;

      if (credentials.remember) {
        localStorage.setItem('webos:user_id', String(authUser.id));
      }
      sessionStorage.setItem('webos:user_id', String(authUser.id));

      logMessage('user', 'LOGIN', `用户登录: ${authUser.account}`);
    } catch (error: any) {
      throw new Error(error.message || '登录失败，请检查用户名密码');
    }
  }

  // 登出
  function logout() {
    const username = currentUser.value?.username;

    // 清除 token
    Local.remove(accessTokenKey);
    Local.remove(refreshAccessTokenKey);
    Session.remove(accessTokenKey);
    Session.remove(refreshAccessTokenKey);
    Session.remove('token');

    // 立即清除本地状态，确保 UI 立即更新
    currentUser.value = null;
    token.value = null;
    isLoggedIn.value = false;
    localStorage.removeItem('webos:user_id');
    sessionStorage.removeItem('webos:user_id');

    // 异步调用后端登出 API，不阻塞 UI
    getAPI(SysAuthApi)
      .apiSysAuthLogoutPost()
      .catch((error) => {
        console.error('登出失败', error);
      });

    logMessage('user', 'LOGOUT', `用户登出: ${username}`);
  }

  // 检查登录状态
  async function checkAuth() {
    // 使用真实 API 检查登录状态
    const savedToken = getToken();
    if (savedToken) {
      try {
        const authUser = await getAuthUser(savedToken);
        currentUser.value = authUser;
        token.value = savedToken;
        isLoggedIn.value = true;
        logMessage('user', 'CHECK_AUTH', `自动登录: ${authUser.account ?? '未知用户'}`);
      } catch (error) {
        console.error('检查登录状态失败', error);
        logout();
      }
    } else {
      // 没有 token 时，直接设置为未登录状态，不调用 logout()
      currentUser.value = null;
      token.value = null;
      isLoggedIn.value = false;
    }
  }

  // 检查当前用户是否有某权限
  function hasPermission(permCode: string): boolean {
    if (!currentUser.value) return false;
    return currentUser.value.permissions.includes('*') || currentUser.value.permissions.includes(permCode);
  }

  return {
    // Auth
    isLoggedIn,
    currentUser,
    token,
    login,
    logout,
    checkAuth,
    hasPermission,
  };
});
