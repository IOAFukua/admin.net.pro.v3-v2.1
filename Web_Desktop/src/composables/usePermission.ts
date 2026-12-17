import { useOsAuthStore } from '/@/stores/os.auth';

/**
 * 权限控制组合式函数
 * @returns 权限相关的方法和状态
 */
export function usePermission() {
  const authStore = useOsAuthStore();

  /**
   * 检查用户是否有指定权限
   * @param permCode 权限代码
   * @returns 是否有权限
   */
  function hasPermission(permCode: string): boolean {
    return authStore.hasPermission(permCode);
  }

  /**
   * 检查用户是否有指定角色
   * @param roleCode 角色代码
   * @returns 是否有角色
   */
  function hasRole(roleCode: string): boolean {
    if (!authStore.currentUser) return false;
    return authStore.currentUser.roles.some((role) => role.code === roleCode);
  }

  /**
   * 检查用户是否为超级管理员
   * @returns 是否为超级管理员
   */
  function isSuperAdmin(): boolean {
    return hasRole('admin') || hasPermission('*');
  }

  /**
   * 检查用户是否已登录
   * @returns 是否已登录
   */
  function isAuthenticated(): boolean {
    return authStore.isLoggedIn;
  }

  /**
   * 获取当前用户信息
   * @returns 当前用户信息
   */
  function getCurrentUser() {
    return authStore.currentUser;
  }

  return {
    hasPermission,
    hasRole,
    isSuperAdmin,
    isAuthenticated,
    getCurrentUser,
  };
}
