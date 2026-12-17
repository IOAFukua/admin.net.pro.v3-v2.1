<script setup lang="ts">
import { ref, computed, reactive, onMounted } from 'vue';
import { useOsAuthStore } from '/@/stores/os.auth';
import { getAPI } from '/@/utils/axios-utils';
import { SysUserApi } from '/@/api-services/_system/api';
import { ChangePwdInput, SysUser } from '/@/api-services/_system/models';

const authStore = useOsAuthStore();
const userApi = getAPI(SysUserApi);

// 账号设置相关状态
const avatarInput = ref<HTMLInputElement | null>(null);
const nicknameFormVisible = ref(false);
const emailFormVisible = ref(false);
const passwordFormVisible = ref(false);
const nicknameForm = reactive({ nickname: '' });
const emailForm = reactive({ email: '', verifyCode: '' });
const passwordForm = reactive({ oldPassword: '', newPassword: '', confirmPassword: '' });
const verifyCodeSent = ref(false);
const verifyCountdown = ref(0);

// 用户信息
const userInfo = ref<SysUser | null>(null);
const loading = ref(false);

function handleLogout() {
  authStore.logout();
}

// 加载用户信息
async function loadUserInfo() {
  loading.value = true;
  try {
    const response = await userApi.apiSysUserBaseInfoGet();
    userInfo.value = response.data.result;
  } catch (error) {
    console.error('加载用户信息失败:', error);
  } finally {
    loading.value = false;
  }
}

// 当前用户职位
const currentUserPosition = computed(() => {
  return userInfo.value?.PositionName || '未设置';
});

// 头像上传
function handleAvatarChange(e: Event) {
  const file = (e.target as HTMLInputElement).files?.[0];
  if (!file) return;

  // 检查文件大小（最大2MB）
  if (file.size > 2 * 1024 * 1024) {
    alert('图片大小不能超过2MB');
    return;
  }

  // 模拟上传 - 实际项目中应该调用API
  const reader = new FileReader();
  reader.onload = async () => {
    // 更新用户头像
    if (userInfo.value) {
      try {
        const updatedUser = { ...userInfo.value, Avatar: reader.result as string };
        const response = await userApi.apiSysUserUpdateBaseInfoPost(updatedUser);
        if (response.data.success) {
          userInfo.value.Avatar = reader.result as string;
          // 更新 authStore 中的用户信息
          if (authStore.currentUser) {
            authStore.currentUser.avatar = reader.result as string;
          }
          alert('头像更新成功');
        }
      } catch (error) {
        console.error('更新头像失败:', error);
        alert('头像更新失败');
      }
    }
  };
  reader.readAsDataURL(file);
}

// 修改昵称
function openNicknameForm() {
  nicknameForm.nickname = userInfo.value?.NickName || '';
  nicknameFormVisible.value = true;
}

async function saveNickname() {
  if (!userInfo.value || !nicknameForm.nickname.trim()) {
    alert('昵称不能为空');
    return;
  }

  try {
    const updatedUser = { ...userInfo.value, NickName: nicknameForm.nickname.trim() };
    const response = await userApi.apiSysUserUpdateBaseInfoPost(updatedUser);
    if (response.data.success) {
      userInfo.value.NickName = nicknameForm.nickname.trim();
      // 更新 authStore 中的用户信息
      if (authStore.currentUser) {
        authStore.currentUser.nickname = nicknameForm.nickname.trim();
      }
      nicknameFormVisible.value = false;
      alert('昵称修改成功');
    }
  } catch (error) {
    console.error('更新昵称失败:', error);
    alert('昵称修改失败');
  }
}

// 修改邮箱
function openEmailForm() {
  emailForm.email = userInfo.value?.Email || '';
  emailForm.verifyCode = '';
  emailFormVisible.value = true;
}

function sendVerifyCode() {
  if (!emailForm.email) {
    alert('请输入邮箱地址');
    return;
  }

  // 模拟发送验证码
  verifyCodeSent.value = true;
  verifyCountdown.value = 60;

  const timer = setInterval(() => {
    verifyCountdown.value--;
    if (verifyCountdown.value <= 0) {
      clearInterval(timer);
      verifyCodeSent.value = false;
    }
  }, 1000);

  alert('验证码已发送到您的邮箱（演示环境验证码为：123456）');
}

async function saveEmail() {
  if (!userInfo.value || !emailForm.email || !emailForm.verifyCode) {
    alert('请填写完整信息');
    return;
  }

  // 演示环境验证码
  if (emailForm.verifyCode !== '123456') {
    alert('验证码错误');
    return;
  }

  try {
    const updatedUser = { ...userInfo.value, Email: emailForm.email };
    const response = await userApi.apiSysUserUpdateBaseInfoPost(updatedUser);
    if (response.data.success) {
      userInfo.value.Email = emailForm.email;
      // 更新 authStore 中的用户信息
      if (authStore.currentUser) {
        authStore.currentUser.email = emailForm.email;
      }
      emailFormVisible.value = false;
      alert('邮箱修改成功');
    }
  } catch (error) {
    console.error('更新邮箱失败:', error);
    alert('邮箱修改失败');
  }
}

// 修改密码
function openPasswordForm() {
  passwordForm.oldPassword = '';
  passwordForm.newPassword = '';
  passwordForm.confirmPassword = '';
  passwordFormVisible.value = true;
}

async function savePassword() {
  if (!passwordForm.oldPassword || !passwordForm.newPassword || !passwordForm.confirmPassword) {
    alert('请填写完整信息');
    return;
  }

  if (passwordForm.newPassword.length < 6) {
    alert('新密码长度不能少于6位');
    return;
  }

  if (passwordForm.newPassword !== passwordForm.confirmPassword) {
    alert('两次输入的密码不一致');
    return;
  }

  try {
    const changePwdInput: ChangePwdInput = {
      OldPassword: passwordForm.oldPassword,
      NewPassword: passwordForm.newPassword,
    };
    const response = await userApi.apiSysUserChangePwdPost(changePwdInput);
    if (response.data.success) {
      passwordFormVisible.value = false;
      alert('密码修改成功');
    } else {
      alert('原密码错误');
    }
  } catch (error) {
    console.error('修改密码失败:', error);
    alert('密码修改失败');
  }
}

// 当前用户权限详情 - 优化后
const myPermVisible = ref(false);
const permSearchQuery = ref('');
const permActiveTab = ref<'all' | 'menu' | 'button'>('all');

interface PermissionItem {
  code: string;
  name: string;
  type: 'menu' | 'button';
  group: string;
}

const allPermissions = ref<PermissionItem[]>([]);

// 筛选后的权限
const filteredPermissions = computed(() => {
  let result = allPermissions.value;

  // 按类型筛选
  if (permActiveTab.value !== 'all') {
    result = result.filter((p) => p.type === permActiveTab.value);
  }

  // 按搜索关键词筛选
  if (permSearchQuery.value.trim()) {
    const query = permSearchQuery.value.toLowerCase();
    result = result.filter((p) => p.code.toLowerCase().includes(query) || p.name.toLowerCase().includes(query));
  }

  return result;
});

// 按分组组织筛选后的权限
const groupedPermissions = computed(() => {
  const groups: { name: string; icon: string; perms: PermissionItem[] }[] = [];
  const groupMap = new Map<string, PermissionItem[]>();

  filteredPermissions.value.forEach((perm) => {
    if (!groupMap.has(perm.group)) {
      groupMap.set(perm.group, []);
    }
    groupMap.get(perm.group)!.push(perm);
  });

  groupMap.forEach((perms, groupName) => {
    const order = ['view', 'list', 'add', 'update', 'delete', 'approve', 'execute'];
    perms.sort((a, b) => {
      const aIdx = order.indexOf(a.code.split(':')[1]);
      const bIdx = order.indexOf(b.code.split(':')[1]);
      return (aIdx === -1 ? 999 : aIdx) - (bIdx === -1 ? 999 : bIdx);
    });

    groups.push({
      name: groupName,
      icon: getGroupIcon(groupName),
      perms: perms,
    });
  });

  return groups;
});

function getGroupIcon(groupName: string): string {
  const iconMap: Record<string, string> = {
    全部权限: '⭐',
    sys: '⚙️',
    system: '⚙️',
    workflow: '🔄',
    wf: '🔄',
    material: '📦',
    mat: '📦',
    production: '🏭',
    prod: '🏭',
    quality: '✅',
    qc: '✅',
    lab: '🔬',
    archives: '📚',
    arc: '📚',
    setting: '🔧',
    cfg: '🔧',
  };

  for (const [key, icon] of Object.entries(iconMap)) {
    if (groupName.toLowerCase().includes(key)) {
      return icon;
    }
  }

  return '📄';
}

function showMyPermissions() {
  const perms = authStore.currentUser?.permissions || [];
  const newAllPerms: PermissionItem[] = [];

  // 如果有 * 权限
  if (perms.includes('*')) {
    newAllPerms.push({
      code: '*',
      name: '超级管理员拥有所有权限',
      type: 'menu',
      group: '全部权限',
    });
  } else {
    perms.forEach((code) => {
      if (code === '*') return;

      const prefix = code.split(':')[0];
      const type = code.includes(':list') || code.includes(':view') || code.includes(':page') ? 'menu' : 'button';

      newAllPerms.push({
        code,
        name: code,
        type,
        group: prefix,
      });
    });
  }

  allPermissions.value = newAllPerms;
  permSearchQuery.value = '';
  permActiveTab.value = 'all';
  myPermVisible.value = true;
}

// 组件挂载时加载用户信息
onMounted(() => {
  loadUserInfo();
});
</script>

<template>
  <div class="settings-section">
    <!-- 加载状态 -->
    <div v-if="loading" class="loading">
      <div class="loading-indicator">加载中...</div>
    </div>

    <template v-else>
      <!-- 简洁版账号信息卡片 -->
      <div class="account-card">
        <div class="account-avatar-large">
          {{ userInfo?.NickName?.charAt(0) || userInfo?.Account?.charAt(0).toUpperCase() }}
        </div>
        <div class="account-details">
          <h2>{{ userInfo?.NickName || userInfo?.Account }}</h2>
          <p>{{ userInfo?.Email }}</p>
          <div class="account-roles">
            <span v-for="role in authStore.currentUser?.roles" :key="role" class="role-tag">{{ role.name }}</span>
          </div>
        </div>
        <button class="avatar-edit-btn" @click="avatarInput?.click()">
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
            <path d="M23 19a2 2 0 01-2 2H3a2 2 0 01-2-2V8a2 2 0 012-2h4l2-3h6l2 3h4a2 2 0 012 2z" />
            <circle cx="12" cy="13" r="4" />
          </svg>
          更改头像
        </button>
        <input ref="avatarInput" type="file" accept="image/*" hidden @change="handleAvatarChange" />
      </div>

      <div class="setting-item">
        <div class="setting-info">
          <h3>用户名</h3>
          <p>{{ userInfo?.Account }}</p>
        </div>
        <button class="btn-icon btn-secondary">修改</button>
      </div>

      <div class="setting-item">
        <div class="setting-info">
          <h3>昵称</h3>
          <p>{{ userInfo?.NickName }}</p>
        </div>
        <button class="btn-icon btn-secondary" @click="openNicknameForm">修改</button>
      </div>

      <div class="setting-item">
        <div class="setting-info">
          <h3>邮箱</h3>
          <p>{{ userInfo?.Email }}</p>
        </div>
        <button class="btn-icon btn-secondary" @click="openEmailForm">修改</button>
      </div>

      <div class="setting-item">
        <div class="setting-info">
          <h3>职位</h3>
          <p>{{ currentUserPosition }}</p>
        </div>
        <button class="btn-icon btn-secondary">修改</button>
      </div>

      <!-- 拥有权限（按应用分组显示） -->
      <div class="setting-item">
        <div class="setting-info">
          <h3>拥有权限</h3>
          <p>共 {{ authStore.currentUser?.permissions?.length || 0 }} 项权限</p>
        </div>
        <button class="btn-icon btn-secondary" @click="showMyPermissions">查看详情</button>
      </div>

      <div class="setting-item">
        <div class="setting-info">
          <h3>修改密码</h3>
          <p>定期修改密码可以提高账号安全性</p>
        </div>
        <button class="btn-icon btn-secondary" @click="openPasswordForm">修改</button>
      </div>

      <div class="setting-item danger">
        <div class="setting-info">
          <h3>退出登录</h3>
          <p>退出当前账号</p>
        </div>
        <button class="btn-icon btn-danger" @click="handleLogout">退出</button>
      </div>

      <!-- 修改昵称弹窗 -->
      <div v-if="nicknameFormVisible" class="modal-overlay" @click="nicknameFormVisible = false">
        <div class="modal" @click.stop>
          <div class="modal-header">
            <h3>修改昵称</h3>
            <button class="modal-close" @click="nicknameFormVisible = false">×</button>
          </div>
          <div class="modal-body">
            <div class="form-item">
              <label>新昵称</label>
              <input v-model="nicknameForm.nickname" class="form-input" placeholder="请输入新昵称" />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn-icon btn-secondary" @click="nicknameFormVisible = false">取消</button>
            <button class="btn-icon btn-primary" @click="saveNickname">确定</button>
          </div>
        </div>
      </div>

      <!-- 修改邮箱弹窗 -->
      <div v-if="emailFormVisible" class="modal-overlay" @click="emailFormVisible = false">
        <div class="modal" @click.stop>
          <div class="modal-header">
            <h3>修改邮箱</h3>
            <button class="modal-close" @click="emailFormVisible = false">×</button>
          </div>
          <div class="modal-body">
            <div class="form-item">
              <label>新邮箱</label>
              <input v-model="emailForm.email" type="email" class="form-input" placeholder="请输入新邮箱地址" />
            </div>
            <div class="form-item">
              <label>验证码</label>
              <div class="form-input-with-button">
                <input v-model="emailForm.verifyCode" class="form-input" placeholder="请输入验证码" />
                <button class="btn-icon btn-secondary" @click="sendVerifyCode" :disabled="verifyCodeSent">
                  {{ verifyCodeSent ? `${verifyCountdown}s后重发` : '发送验证码' }}
                </button>
              </div>
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn-icon btn-secondary" @click="emailFormVisible = false">取消</button>
            <button class="btn-icon btn-primary" @click="saveEmail">确定</button>
          </div>
        </div>
      </div>

      <!-- 修改密码弹窗 -->
      <div v-if="passwordFormVisible" class="modal-overlay" @click="passwordFormVisible = false">
        <div class="modal" @click.stop>
          <div class="modal-header">
            <h3>修改密码</h3>
            <button class="modal-close" @click="passwordFormVisible = false">×</button>
          </div>
          <div class="modal-body">
            <div class="form-item">
              <label>原密码</label>
              <input v-model="passwordForm.oldPassword" type="password" class="form-input" placeholder="请输入原密码" />
            </div>
            <div class="form-item">
              <label>新密码</label>
              <input v-model="passwordForm.newPassword" type="password" class="form-input" placeholder="请输入新密码" />
            </div>
            <div class="form-item">
              <label>确认新密码</label>
              <input
                v-model="passwordForm.confirmPassword"
                type="password"
                class="form-input"
                placeholder="请再次输入新密码"
              />
            </div>
          </div>
          <div class="modal-footer">
            <button class="btn-icon btn-secondary" @click="passwordFormVisible = false">取消</button>
            <button class="btn-icon btn-primary" @click="savePassword">确定</button>
          </div>
        </div>
      </div>

      <!-- 优化后的我的权限详情弹窗 -->
      <div v-if="myPermVisible" class="modal-overlay perm-modal-overlay" @click="myPermVisible = false">
        <div class="modal perm-modal" @click.stop>
          <div class="modal-header perm-modal-header">
            <div class="perm-header-left">
              <div class="perm-header-icon">🔐</div>
              <div>
                <h3>我的权限</h3>
                <p class="perm-header-subtitle">
                  {{ userInfo?.NickName }} - 共 {{ filteredPermissions.length }} 项权限
                </p>
              </div>
            </div>
            <button class="modal-close" @click="myPermVisible = false">×</button>
          </div>

          <!-- 搜索和筛选区域 -->
          <div class="perm-filter-bar">
            <div class="perm-search-box">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                <circle cx="11" cy="11" r="8" />
                <path d="m21 21-4.3-4.3" />
              </svg>
              <input v-model="permSearchQuery" type="text" class="perm-search-input" placeholder="搜索权限..." />
              <button v-if="permSearchQuery" class="perm-clear-btn" @click="permSearchQuery = ''">×</button>
            </div>
            <div class="perm-tabs">
              <button
                v-for="tab in [
                  { key: 'all' as const, label: '全部' },
                  { key: 'menu' as const, label: '菜单' },
                  { key: 'button' as const, label: '按钮' },
                ]"
                :key="tab.key"
                class="perm-tab"
                :class="{ active: permActiveTab === tab.key }"
                @click="permActiveTab = tab.key"
              >
                {{ tab.label }}
              </button>
            </div>
          </div>

          <!-- 权限列表 -->
          <div class="modal-body perm-modal-body">
            <div v-if="groupedPermissions.length === 0" class="perm-empty">
              <div class="perm-empty-icon">🔍</div>
              <p class="perm-empty-text">没有找到匹配的权限</p>
              <p class="perm-empty-hint">尝试更换搜索关键词或筛选条件</p>
            </div>

            <div v-else class="perm-groups">
              <div v-for="group in groupedPermissions" :key="group.name" class="perm-group">
                <div class="perm-group-header">
                  <span class="perm-group-icon">{{ group.icon }}</span>
                  <span class="perm-group-name">{{ group.name }}</span>
                  <span class="perm-group-count">{{ group.perms.length }} 项</span>
                </div>
                <div class="perm-group-list">
                  <div v-for="perm in group.perms" :key="perm.code" class="perm-item">
                    <div class="perm-item-left">
                      <span class="perm-item-icon" :class="perm.type">
                        {{ perm.type === 'menu' ? '📋' : '🔘' }}
                      </span>
                      <div class="perm-item-info">
                        <span class="perm-item-code">{{ perm.code }}</span>
                        <span class="perm-item-name">{{ perm.name }}</span>
                      </div>
                    </div>
                    <span class="perm-item-type" :class="perm.type">
                      {{ perm.type === 'menu' ? '菜单' : '按钮' }}
                    </span>
                  </div>
                </div>
              </div>
            </div>
          </div>

          <div class="modal-footer perm-modal-footer">
            <button class="btn-primary" @click="myPermVisible = false">关闭</button>
          </div>
        </div>
      </div>
    </template>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 账号设置样式 */
.account-card {
  display: flex;
  align-items: center;
  gap: var(--os-space-md);
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border-radius: 12px;
  margin-bottom: var(--os-space-md);
  flex-wrap: wrap;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.1);
  border: 1px solid var(--os-glass-border);
}

.account-avatar-large {
  width: 64px;
  height: 64px;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
  font-weight: 600;
  color: white;
  flex-shrink: 0;
  box-shadow: 0 2px 8px rgba(0, 0, 0, 0.2);
}

.account-details {
  flex: 1;
  min-width: 200px;
}

.account-details h2 {
  font-size: 16px;
  font-weight: 600;
  margin-bottom: 2px;
  color: var(--os-text-primary);
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.account-details p {
  font-size: 11px;
  color: var(--os-text-tertiary);
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  margin-bottom: 6px;
}

.account-roles {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
}

.role-tag {
  display: inline-block;
  padding: 2px 8px;
  background: rgba(10, 132, 255, 0.2);
  color: var(--os-accent-blue);
  border-radius: 12px;
  font-size: 10px;
  font-weight: 500;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.avatar-edit-btn {
  display: flex;
  align-items: center;
  gap: 4px;
  padding: 6px 12px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: 6px;
  color: var(--os-text-primary);
  font-size: 10px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.2s ease;
  white-space: nowrap;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  height: 28px;
}

.avatar-edit-btn:hover {
  background: var(--os-glass-bg-hover);
  border-color: var(--os-accent-blue);
  transform: translateY(-1px);
  box-shadow: 0 2px 6px rgba(0, 0, 0, 0.1);
}

.setting-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: var(--os-space-sm);
  background: var(--os-glass-bg);
  border-radius: 8px;
  margin-bottom: var(--os-space-sm);
  border: 1px solid var(--os-glass-border);
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.05);
  transition: all 0.2s ease;
}

.setting-item:hover {
  box-shadow: 0 2px 6px rgba(0, 0, 0, 0.1);
  transform: translateY(-1px);
}

.setting-item.danger {
  background: rgba(255, 69, 58, 0.1);
  border: 1px solid rgba(255, 69, 58, 0.2);
}

.setting-item.danger:hover {
  background: rgba(255, 69, 58, 0.15);
}

.setting-info {
  flex: 1;
}

.setting-info h3 {
  font-size: 12px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin-bottom: 2px;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.setting-info p {
  font-size: 10px;
  color: var(--os-text-tertiary);
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  margin: 0;
}

/* 按钮样式 */
.btn-icon {
  padding: 4px 12px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: 6px;
  color: var(--os-text-primary);
  cursor: pointer;
  font-size: 11px;
  transition: all 0.2s ease;
  display: flex;
  align-items: center;
  gap: 4px;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.05);
  height: 28px;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.btn-icon:hover {
  background: var(--os-glass-bg-hover);
  border-color: rgba(255, 255, 255, 0.2);
  box-shadow: 0 2px 6px rgba(0, 0, 0, 0.1);
  transform: translateY(-1px);
}

.btn-secondary {
  background: var(--os-glass-bg-hover);
  color: var(--os-text-primary);
  border: 1px solid var(--os-glass-border);
}

.btn-primary {
  background: var(--os-accent-blue);
  color: white;
  border: none;
}

.btn-danger {
  color: var(--os-accent-red);
  border-color: var(--os-accent-red);
}

.btn-danger:hover {
  background: rgba(239, 68, 68, 0.1);
  border-color: var(--os-accent-red);
}

/* ==================== 权限弹窗样式 ==================== */

.perm-modal-overlay {
  z-index: 2000;
}

.perm-modal {
  width: 90%;
  max-width: 700px;
  max-height: 85vh;
  display: flex;
  flex-direction: column;
}

.perm-modal-header {
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
  padding: 16px 20px;
}

.perm-header-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.perm-header-icon {
  font-size: 28px;
  display: flex;
  align-items: center;
  justify-content: center;
  width: 44px;
  height: 44px;
  background: rgba(10, 132, 255, 0.1);
  border-radius: 10px;
}

.perm-header-subtitle {
  font-size: 11px;
  color: var(--os-text-tertiary);
  margin: 0;
  margin-top: 2px;
}

.perm-filter-bar {
  padding: 12px 20px;
  background: rgba(255, 255, 255, 0.03);
  border-bottom: 1px solid rgba(255, 255, 255, 0.08);
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.perm-search-box {
  display: flex;
  align-items: center;
  background: rgba(255, 255, 255, 0.06);
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: 8px;
  padding: 8px 12px;
  transition: all 0.2s ease;
}

.perm-search-box:focus-within {
  border-color: rgba(10, 132, 255, 0.6);
  box-shadow: 0 0 0 3px rgba(10, 132, 255, 0.2);
  background: rgba(255, 255, 255, 0.1);
}

.perm-search-box svg {
  color: rgba(255, 255, 255, 0.4);
  flex-shrink: 0;
}

.perm-search-input {
  flex: 1;
  background: transparent;
  border: none;
  outline: none;
  color: var(--os-text-primary);
  font-size: 13px;
  margin-left: 8px;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.perm-search-input::placeholder {
  color: rgba(255, 255, 255, 0.3);
}

.perm-clear-btn {
  background: rgba(255, 255, 255, 0.1);
  border: none;
  width: 20px;
  height: 20px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  color: rgba(255, 255, 255, 0.6);
  cursor: pointer;
  font-size: 14px;
  transition: all 0.2s ease;
}

.perm-clear-btn:hover {
  background: rgba(255, 255, 255, 0.2);
}

.perm-tabs {
  display: flex;
  gap: 6px;
  background: rgba(255, 255, 255, 0.05);
  padding: 4px;
  border-radius: 8px;
  align-self: flex-start;
}

.perm-tab {
  padding: 6px 14px;
  background: transparent;
  border: none;
  color: rgba(255, 255, 255, 0.5);
  font-size: 12px;
  font-weight: 500;
  cursor: pointer;
  border-radius: 6px;
  transition: all 0.2s ease;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.perm-tab:hover {
  color: rgba(255, 255, 255, 0.8);
}

.perm-tab.active {
  background: rgba(10, 132, 255, 0.2);
  color: var(--os-accent-blue);
}

.perm-modal-body {
  flex: 1;
  overflow-y: auto;
  padding: 16px 20px;
}

.perm-empty {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 40px 20px;
  text-align: center;
}

.perm-empty-icon {
  font-size: 48px;
  margin-bottom: 12px;
  opacity: 0.6;
}

.perm-empty-text {
  color: var(--os-text-primary);
  font-size: 14px;
  font-weight: 500;
  margin-bottom: 4px;
}

.perm-empty-hint {
  color: var(--os-text-tertiary);
  font-size: 12px;
  margin: 0;
}

.perm-groups {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.perm-group {
  background: rgba(255, 255, 255, 0.04);
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 10px;
  overflow: hidden;
}

.perm-group-header {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 10px 14px;
  background: rgba(255, 255, 255, 0.03);
  border-bottom: 1px solid rgba(255, 255, 255, 0.06);
}

.perm-group-icon {
  font-size: 18px;
}

.perm-group-name {
  flex: 1;
  color: var(--os-text-primary);
  font-size: 13px;
  font-weight: 600;
}

.perm-group-count {
  font-size: 11px;
  color: var(--os-text-tertiary);
  background: rgba(255, 255, 255, 0.06);
  padding: 2px 8px;
  border-radius: 10px;
}

.perm-group-list {
  display: flex;
  flex-direction: column;
  gap: 2px;
  padding: 6px;
}

.perm-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 10px 12px;
  border-radius: 8px;
  transition: all 0.15s ease;
}

.perm-item:hover {
  background: rgba(255, 255, 255, 0.06);
}

.perm-item-left {
  display: flex;
  align-items: center;
  gap: 10px;
  flex: 1;
  min-width: 0;
}

.perm-item-icon {
  width: 32px;
  height: 32px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 8px;
  font-size: 16px;
  flex-shrink: 0;
}

.perm-item-icon.menu {
  background: rgba(10, 132, 255, 0.1);
}

.perm-item-icon.button {
  background: rgba(16, 185, 129, 0.1);
}

.perm-item-info {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.perm-item-code {
  color: var(--os-text-primary);
  font-size: 12px;
  font-weight: 500;
  font-family: 'SF Mono', Monaco, 'Cascadia Code', monospace;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.perm-item-name {
  color: var(--os-text-tertiary);
  font-size: 11px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.perm-item-type {
  padding: 4px 10px;
  border-radius: 6px;
  font-size: 10px;
  font-weight: 500;
  flex-shrink: 0;
}

.perm-item-type.menu {
  background: rgba(10, 132, 255, 0.15);
  color: var(--os-accent-blue);
}

.perm-item-type.button {
  background: rgba(16, 185, 129, 0.15);
  color: #10b981;
}

.perm-modal-footer {
  border-top: 1px solid rgba(255, 255, 255, 0.1);
  padding: 14px 20px;
  justify-content: flex-end;
}

/* 响应式优化 */
@media (max-width: 640px) {
  .perm-modal {
    width: 95%;
    max-height: 90vh;
  }

  .perm-filter-bar {
    padding: 10px 16px;
  }

  .perm-modal-body {
    padding: 12px 16px;
  }

  .perm-group-header {
    padding: 8px 12px;
  }

  .perm-item {
    padding: 8px 10px;
  }

  .perm-item-icon {
    width: 28px;
    height: 28px;
    font-size: 14px;
  }
}
</style>
