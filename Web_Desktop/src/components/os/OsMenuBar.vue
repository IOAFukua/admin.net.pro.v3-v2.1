<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue';
import { useOsAuthStore } from '/@/stores/os.auth';
import { useOsLogsStore } from '/@/stores/os.logs';
import { useCurrentAppMenus } from '/@/composables/useAppMenu';
import WindowManager from '/@/components/windows/WindowManager.vue';
import AboutWindow from '/@/components/windows/AboutWindow.vue';
import type { MenuGroup } from '/@/types';

// 通知相关
interface Notification {
  id: number;
  title: string;
  message: string;
  type: 'info' | 'success' | 'warning' | 'error';
  timestamp: number;
}

const notifications = ref<Notification[]>([]);
let notificationId = 0;

// 添加通知
function addNotification(title: string, message: string, type: 'info' | 'success' | 'warning' | 'error' = 'info') {
  const id = ++notificationId;
  const notification: Notification = {
    id,
    title,
    message,
    type,
    timestamp: Date.now(),
  };
  notifications.value.push(notification);

  // 5秒后自动关闭
  setTimeout(() => {
    removeNotification(id);
  }, 3000);
}

// 移除通知
function removeNotification(id: number) {
  const index = notifications.value.findIndex((n) => n.id === id);
  if (index > -1) {
    notifications.value.splice(index, 1);
  }
}

// 暴露添加通知的方法给全局
(window as any).addNotification = addNotification;

const authStore = useOsAuthStore();
const logsStore = useOsLogsStore();
const currentAppMenus = useCurrentAppMenus();

const currentTime = ref(new Date().toLocaleTimeString('zh-CN', { hour: '2-digit', minute: '2-digit' }));

setInterval(() => {
  currentTime.value = new Date().toLocaleTimeString('zh-CN', { hour: '2-digit', minute: '2-digit' });
}, 60000);

// Apple 菜单
const appleMenu = computed<MenuGroup>(() => ({
  id: 'apple',
  label: '',
  items: [
    { id: 'about-webos', label: '关于 WebOS', shortcut: '' },
    { type: 'separator' },
    { id: 'window-manager', label: '窗口管理器', shortcut: '⌥⌘W' },
    { id: 'system-settings', label: '系统设置...', shortcut: '' },
    { type: 'separator' },
    { id: 'sleep', label: '睡眠', shortcut: '' },
    { id: 'restart', label: '重新启动...', shortcut: '' },
    { id: 'shutdown', label: '关机...', shortcut: '' },
    { type: 'separator' },
    { id: 'lock-screen', label: '锁定屏幕', shortcut: '⌃⌘Q' },
    { id: 'logout', label: '退出登录', shortcut: '⇧⌘Q', action: () => authStore.logout() },
  ],
}));

// 默认菜单
const defaultMenus: MenuGroup[] = [
  {
    id: 'finder',
    label: 'Finder',
    items: [
      { id: 'about-finder', label: '关于 Finder', shortcut: '' },
      { type: 'separator' },
      { id: 'exit-finder', label: '退出', shortcut: '⌘Q' },
    ],
  },
  {
    id: 'file',
    label: '文件',
    items: [
      { id: 'new', label: '新建', shortcut: '⌘N' },
      { id: 'open', label: '打开', shortcut: '⌘O' },
      { id: 'close-window', label: '关闭窗口', shortcut: '⌘W' },
    ],
  },
  {
    id: 'edit',
    label: '编辑',
    items: [
      { id: 'undo', label: '撤销', shortcut: '⌘Z' },
      { id: 'redo', label: '重做', shortcut: '⇧⌘Z' },
      { type: 'separator' },
      { id: 'cut', label: '剪切', shortcut: '⌘X' },
      { id: 'copy', label: '拷贝', shortcut: '⌘C' },
      { id: 'paste', label: '粘贴', shortcut: '⌘V' },
    ],
  },
  {
    id: 'view',
    label: '视图',
    items: [
      { id: 'view-icons', label: '图标', shortcut: '⌘1' },
      { id: 'view-list', label: '列表', shortcut: '⌘2' },
      { type: 'separator' },
      { id: 'fullscreen', label: '进入全屏幕', shortcut: '⌃⌘F' },
    ],
  },
  {
    id: 'window',
    label: '窗口',
    items: [
      { id: 'minimize', label: '最小化', shortcut: '⌘M' },
      { id: 'zoom', label: '缩放', shortcut: '' },
    ],
  },
  { id: 'help', label: '帮助', items: [{ id: 'help', label: '帮助', shortcut: '?' }] },
];

// 当前菜单
const currentMenus = computed(() => {
  const appMenus = currentAppMenus.value;
  if (appMenus && appMenus.length > 0) {
    return appMenus;
  }
  return defaultMenus;
});

const activeMenu = ref<string | null>(null);

function toggleMenu(menuId: string) {
  if (activeMenu.value === menuId) {
    activeMenu.value = null;
  } else {
    activeMenu.value = menuId;
  }
}

function closeMenu() {
  activeMenu.value = null;
}

function handleMenuItemClick(item: any) {
  // 点击菜单项后，关闭菜单
  closeMenu();

  // 记录菜单点击事件
  logsStore.addLog('system', 'MENU_CLICK', `点击菜单项: ${item.label}`);

  // 如果菜单项有 action 函数，先执行它
  if (item.action && typeof item.action === 'function') {
    logsStore.addLog('system', 'MENU_CLICK', `action: ${item.action}`);
    item.action();
  }

  // 触发菜单点击事件
  const event = new CustomEvent('menu-item-click', {
    detail: { item: item },
  });
  logsStore.addLog('system', 'MENU_CLICK', `event: ${event}`);
  window.dispatchEvent(event);
}

function handleClickOutside(e: MouseEvent) {
  const target = e.target as HTMLElement;
  if (!target.closest('.menubar-menu')) {
    closeMenu();
  }
}

onMounted(() => {
  document.addEventListener('click', handleClickOutside);
});

onUnmounted(() => {
  document.removeEventListener('click', handleClickOutside);
});
</script>

<template>
  <header class="os-menubar">
    <div class="menubar-left">
      <!-- Apple Menu -->
      <div class="menubar-menu" @click.stop="toggleMenu('apple')">
        <div class="menu-trigger apple-icon" :class="{ active: activeMenu === 'apple' }">
          <svg width="14" height="17" viewBox="0 0 14 17" fill="currentColor">
            <path
              d="M13.5 12.3c-.3.7-.7 1.4-1.2 2-.5.6-1 1.1-1.5 1.4-.6.4-1.2.6-1.9.6-.5 0-1-.1-1.5-.3-.5-.2-.9-.4-1.2-.7-.3-.3-.5-.5-.6-.8-.1-.3-.2-.5-.2-.7 0-.3.1-.5.3-.7.2-.2.5-.3.8-.4.3-.1.7-.2 1.2-.2.5 0 .9.1 1.3.3.4.2.7.5 1 .8.2.3.4.6.5 1 .1.4.1.8.1 1.3v.4c0 .5 0 1-.1 1.5-.1.5-.3 1-.6 1.4-.3.4-.7.8-1.2 1.1-.5.3-1.1.5-1.8.5-.8 0-1.5-.2-2.1-.7-.6-.5-1-1.1-1.3-1.9-.3-.8-.5-1.7-.5-2.7 0-1 .2-1.9.5-2.7.3-.8.8-1.5 1.4-2 .6-.5 1.4-.8 2.2-.8.6 0 1.2.2 1.6.5.5.3.8.8 1.1 1.4.2.6.3 1.3.4 2.1-.5.2-1 .5-1.4 1-.4.5-.6 1.1-.6 1.8 0 .5.1 1 .4 1.4.3.4.7.6 1.2.7.5.1 1 .1 1.5 0 .5-.1 1-.3 1.4-.6.4-.3.7-.7.9-1.2.1-.3.2-.6.2-1v-.4c0-.8-.2-1.5-.6-2.1.3-.5.5-1 .5-1.5 0-.3 0-.6-.1-.9-.3-.6-.8-1.1-1.5-1.4-.4-.2-.9-.3-1.4-.3-.7 0-1.4.2-2 .7-.6.5-1 1.1-1.2 1.9l-1.2.7c.2.5.5 1 .8 1.4.4.4.9.7 1.4.9.6.2 1.2.3 1.9.3.9 0 1.7-.2 2.4-.7.7-.5 1.2-1.1 1.5-1.9.3-.8.5-1.6.5-2.5v-.4c0-.7-.1-1.3-.4-1.9z"
            />
          </svg>
        </div>
        <transition name="dropdown">
          <div v-if="activeMenu === 'apple'" class="menu-dropdown apple-menu">
            <div v-for="item in appleMenu.items" :key="item.label">
              <div v-if="item.type === 'separator'" class="menu-separator"></div>
              <div v-else class="menu-item" @click="handleMenuItemClick(item)">
                <span v-if="item.checked" class="checkmark">✓</span>
                <span v-else class="checkmark"></span>
                <span class="menu-label">{{ item.label }}</span>
                <span class="shortcut">{{ item.shortcut }}</span>
              </div>
            </div>
          </div>
        </transition>
      </div>

      <!-- Dynamic App Menus -->
      <nav class="menubar-nav">
        <div v-for="menu in currentMenus" :key="menu.id" class="menubar-menu" @click.stop="toggleMenu(menu.id)">
          <div class="menu-trigger" :class="{ active: activeMenu === menu.id }">
            {{ menu.label }}
          </div>
          <transition name="dropdown">
            <div v-if="activeMenu === menu.id" class="menu-dropdown">
              <div v-for="item in menu.items" :key="item.label">
                <div v-if="item.type === 'separator'" class="menu-separator"></div>
                <div v-else class="menu-item" @click="handleMenuItemClick(item)">
                  <span v-if="item.checked" class="checkmark">✓</span>
                  <span v-else class="checkmark"></span>
                  <span class="menu-label">{{ item.label }}</span>
                  <span class="shortcut">{{ item.shortcut }}</span>
                </div>
              </div>
            </div>
          </transition>
        </div>
      </nav>
    </div>

    <div class="menubar-right">
      <!-- 通知中心图标 -->
      <div class="notification-icon" @click="addNotification('测试通知', '这是一条测试通知，5秒后自动关闭', 'info')">
        <svg width="16" height="16" viewBox="0 0 16 16" fill="currentColor">
          <path
            d="M8 16c2.21 0 4-1.79 4-4V8c0-2.21-1.79-4-4-4S4 5.79 4 8v4c0 2.21 1.79 4 4 4zm0-2c-1.1 0-2-.9-2-2v-1.5c0-.83.67-1.5 1.5-1.5s1.5.67 1.5 1.5v.5h1v-1.5c0-.83.67-1.5 1.5-1.5s1.5.67 1.5 1.5V10c0 1.1-.9 2-2 2H8z"
          />
        </svg>
        <span v-if="notifications.length > 0" class="notification-badge">{{ notifications.length }}</span>
      </div>

      <!-- 用户信息 -->
      <div class="user-info" v-if="authStore.currentUser">
        <div class="user-avatar">
          {{ authStore.currentUser.nickname?.charAt(0) || authStore.currentUser.username.charAt(0).toUpperCase() }}
        </div>
      </div>

      <div class="menubar-time">{{ currentTime }}</div>
    </div>

    <!-- 通知栏 -->
    <div class="notification-panel">
      <transition-group name="notification" tag="div" class="notification-list">
        <div
          v-for="notification in notifications"
          :key="notification.id"
          class="notification-item"
          :class="notification.type"
        >
          <div class="notification-icon-small" :class="notification.type">
            <svg v-if="notification.type === 'info'" width="14" height="14" viewBox="0 0 14 14" fill="currentColor">
              <path d="M7 1C3.14 1 0 4.14 0 8s3.14 7 7 7 7-3.14 7-7-3.14-7-7-7zm1 10H6v-2h2v2zm0-4H6V4h2v3z" />
            </svg>
            <svg
              v-else-if="notification.type === 'success'"
              width="14"
              height="14"
              viewBox="0 0 14 14"
              fill="currentColor"
            >
              <path
                d="M7 1C3.14 1 0 4.14 0 8s3.14 7 7 7 7-3.14 7-7-3.14-7-7-7zm-1.5 9L3.5 8.5 5 7l1.5 1.5L10 4l1.5 1.5L6.5 10z"
              />
            </svg>
            <svg
              v-else-if="notification.type === 'warning'"
              width="14"
              height="14"
              viewBox="0 0 14 14"
              fill="currentColor"
            >
              <path d="M7 1C3.14 1 0 4.14 0 8s3.14 7 7 7 7-3.14 7-7-3.14-7-7-7zm1 10H6v-2h2v2zm0-4H6V4h2v3z" />
            </svg>
            <svg
              v-else-if="notification.type === 'error'"
              width="14"
              height="14"
              viewBox="0 0 14 14"
              fill="currentColor"
            >
              <path d="M7 1C3.14 1 0 4.14 0 8s3.14 7 7 7 7-3.14 7-7-3.14-7-7-7zm1 10H6V8h2v3zm0-4H6V4h2v3z" />
            </svg>
          </div>
          <div class="notification-content">
            <div class="notification-title">{{ notification.title }}</div>
            <div class="notification-message">{{ notification.message }}</div>
          </div>
          <button class="notification-close" @click="removeNotification(notification.id)">
            <svg width="12" height="12" viewBox="0 0 12 12" fill="currentColor">
              <path d="M10 1.8L8.2 0 6 2.2 3.8 0 2 1.8 4.2 4 2 6.2 3.8 8 6 5.8 8.2 8 10 6.2 7.8 4 10 1.8z" />
            </svg>
          </button>
        </div>
      </transition-group>
    </div>

    <!-- 窗口管理器 -->
    <WindowManager ref="windowManagerRef" />

    <!-- 关于窗口 -->
    <AboutWindow ref="aboutWindowRef" />
  </header>
</template>

<style scoped>
.os-menubar {
  height: 28px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 12px;
  background: transparent;
  color: rgba(255, 255, 255, 0.92);
  font-size: 13px;
  font-weight: 400;
  -webkit-app-region: drag;
  position: relative;
  z-index: 10000;
}

.menubar-left {
  display: flex;
  align-items: center;
  gap: 2px;
  -webkit-app-region: no-drag;
}

.menubar-menu {
  position: relative;
}

.menu-trigger {
  padding: 4px 10px;
  border-radius: 4px;
  cursor: pointer;
  transition: background 0.1s ease;
  white-space: nowrap;
}

.menu-trigger:hover,
.menu-trigger.active {
  background: rgba(255, 255, 255, 0.12);
}

.apple-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 15px;
}

.menubar-nav {
  display: flex;
  align-items: center;
  gap: 2px;
  margin-left: 4px;
}

.menubar-right {
  display: flex;
  align-items: center;
  gap: 8px;
  -webkit-app-region: no-drag;
}

.user-info {
  display: flex;
  align-items: center;
}

.user-avatar {
  width: 20px;
  height: 20px;
  border-radius: 50%;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 11px;
  font-weight: 600;
  color: white;
}

.menubar-time {
  padding: 4px 8px;
  font-variant-numeric: tabular-nums;
}

/* 通知中心图标 */
.notification-icon {
  position: relative;
  padding: 4px 8px;
  border-radius: 4px;
  cursor: pointer;
  transition: background 0.1s ease;
  display: flex;
  align-items: center;
  justify-content: center;
}

.notification-icon:hover {
  background: rgba(255, 255, 255, 0.12);
}

.notification-badge {
  position: absolute;
  top: 0;
  right: 0;
  background: #ff3b30;
  color: white;
  font-size: 10px;
  font-weight: 600;
  min-width: 14px;
  height: 14px;
  border-radius: 7px;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 0 4px;
  line-height: 1;
}

/* 通知面板 */
.notification-panel {
  position: absolute;
  top: 100%;
  right: 12px;
  width: 320px;
  max-height: 400px;
  overflow-y: auto;
  z-index: 10002;
}

.notification-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 8px 0;
}

/* 通知项 */
.notification-item {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  padding: 12px;
  background: rgba(40, 40, 40, 0.95);
  backdrop-filter: blur(20px) saturate(180%);
  -webkit-backdrop-filter: blur(20px) saturate(180%);
  border: 1px solid rgba(255, 255, 255, 0.15);
  border-radius: 8px;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.3);
  transition: all 0.2s ease;
}

.notification-item:hover {
  transform: translateY(-2px);
  box-shadow: 0 6px 16px rgba(0, 0, 0, 0.4);
}

/* 通知图标 */
.notification-icon-small {
  width: 24px;
  height: 24px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.notification-icon-small.info {
  background: rgba(10, 132, 255, 0.2);
  color: #0a84ff;
}

.notification-icon-small.success {
  background: rgba(52, 199, 89, 0.2);
  color: #34c759;
}

.notification-icon-small.warning {
  background: rgba(255, 149, 0, 0.2);
  color: #ff9500;
}

.notification-icon-small.error {
  background: rgba(255, 69, 58, 0.2);
  color: #ff453a;
}

/* 通知内容 */
.notification-content {
  flex: 1;
  min-width: 0;
}

.notification-title {
  font-size: 13px;
  font-weight: 600;
  color: rgba(255, 255, 255, 0.92);
  margin-bottom: 4px;
}

.notification-message {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.7);
  line-height: 1.4;
  white-space: normal;
  word-wrap: break-word;
}

/* 关闭按钮 */
.notification-close {
  background: none;
  border: none;
  color: rgba(255, 255, 255, 0.5);
  cursor: pointer;
  padding: 4px;
  border-radius: 4px;
  transition: all 0.1s ease;
  flex-shrink: 0;
  margin-top: -4px;
  margin-right: -4px;
}

.notification-close:hover {
  background: rgba(255, 255, 255, 0.1);
  color: rgba(255, 255, 255, 0.9);
}

/* 通知动画 */
.notification-enter-active,
.notification-leave-active {
  transition: all 0.3s ease;
}

.notification-enter-from {
  opacity: 0;
  transform: translateX(100%) translateY(-10px);
}

.notification-leave-to {
  opacity: 0;
  transform: translateX(100%) translateY(10px);
}

.notification-move {
  transition: transform 0.3s ease;
}

/* 通知面板滚动条 */
.notification-panel::-webkit-scrollbar {
  width: 6px;
}

.notification-panel::-webkit-scrollbar-track {
  background: rgba(255, 255, 255, 0.05);
  border-radius: 3px;
}

.notification-panel::-webkit-scrollbar-thumb {
  background: rgba(255, 255, 255, 0.2);
  border-radius: 3px;
}

.notification-panel::-webkit-scrollbar-thumb:hover {
  background: rgba(255, 255, 255, 0.3);
}

.menu-dropdown {
  position: absolute;
  top: 100%;
  left: 0;
  min-width: 220px;
  background: rgba(40, 40, 40, 0.95);
  backdrop-filter: blur(20px) saturate(180%);
  -webkit-backdrop-filter: blur(20px) saturate(180%);
  border: 1px solid rgba(255, 255, 255, 0.15);
  border-radius: 6px;
  padding: 4px;
  box-shadow: 0 10px 40px rgba(0, 0, 0, 0.5);
  z-index: 10001;
}

.apple-menu {
  left: 0;
}

.menu-item {
  display: flex;
  align-items: center;
  padding: 6px 12px;
  border-radius: 4px;
  cursor: pointer;
  font-size: 13px;
}

.checkmark {
  width: 18px;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 10px;
}

.menu-label {
  flex: 1;
}

.menu-item:hover {
  background: rgba(10, 132, 255, 0.5);
}

.menu-item .shortcut {
  color: rgba(255, 255, 255, 0.5);
  font-size: 12px;
  margin-left: 20px;
}

.menu-separator {
  height: 1px;
  background: rgba(255, 255, 255, 0.15);
  margin: 4px 12px;
}

.dropdown-enter-active,
.dropdown-leave-active {
  transition:
    opacity 0.1s ease,
    transform 0.1s ease;
}

.dropdown-enter-from,
.dropdown-leave-to {
  opacity: 0;
  transform: scale(0.96);
}
</style>
