/**
 * 系统相关类型定义
 */

import { RoleOutput } from '@/api-services/_system/models';

// 用户相关
export interface User {
  id: string;
  username: string;
  password?: string;
  nickname: string;
  email: string;
  phone?: string;
  avatar?: string;
  status: 'active' | 'disabled';
  roleIds: string[];
  positionId?: string;
  createTime: string;
}

export interface Role {
  id: string;
  name: string;
  code: string;
  description?: string;
  permissionIds: string[];
  createTime: string;
}

export interface Position {
  id: string;
  name: string;
  level: number;
  description?: string;
}

export interface Permission {
  id: string;
  name: string;
  code: string;
  type: 'menu' | 'button';
  parentId?: string;
  path?: string;
  appId?: string;
}

// 认证相关
export interface LoginCredentials {
  username: string;
  password: string;
  remember?: boolean;
  captcha?: string;
  captchaId?: string;
}

export interface AuthUser {
  id: string;
  account: string;
  username: string;
  nickname: string;
  email: string;
  avatar?: string;
  token: string;
  roles: RoleOutput[];
  permissions: string[];
}

export interface AuthState {
  isLoggedIn: boolean;
  user: AuthUser | null;
  token: string | null;
}

// 系统设置
export interface SystemSettings {
  theme?: 'light' | 'dark' | 'system';
  language?: string;
  accentColor?: string;
  autoLock?: boolean;
  autoLockTime?: number;
  soundEnabled?: boolean;
  animationEnabled?: boolean;
}
