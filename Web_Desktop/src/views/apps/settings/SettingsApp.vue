<script setup lang="ts">
import { onMounted } from 'vue';
import { useAppMenu } from '/@/composables/useAppMenu';
import { useSettingsNavigation } from '/@/composables/useSettingsNavigation';
import { useOsWindowsStore } from '/@/stores/os.windows';

const windowsStore = useOsWindowsStore();

import AccountSettings from './components/AccountSettings.vue';
import AppearanceSettings from './components/AppearanceSettings.vue';
import DockSettings from './components/DockSettings.vue';
import AppsSettings from './components/AppsSettings.vue';
import CacheSettings from './components/CacheSettings.vue';
import ConfigSettings from './components/ConfigSettings.vue';
import DictionarySettings from './components/DictionarySettings.vue';
import MenuSettings from './components/MenuSettings.vue';
import OrganizationSettings from './components/OrganizationSettings.vue';
import TaskSettings from './components/TaskSettings.vue';
import LogSettings from './components/LogSettings.vue';
import PluginSettings from './components/PluginSettings.vue';
import TenantSettings from './components/TenantSettings.vue';
import UserSettings from './components/UserSettings.vue';
import RoleSettings from './components/RoleSettings.vue';
import PermissionSettings from './components/PermissionSettings.vue';
import PositionSettings from './components/PositionSettings.vue';
import DesktopIconsSettings from './components/DesktopIconsSettings.vue';
import WidgetSettings from './components/WidgetSettings.vue';

const settingsItems = [
  { id: 'account', name: '账号信息', icon: '👤' },
  { id: 'user', name: '账号管理', icon: '👥', perm: 'sysUser/page' },
  { id: 'role', name: '角色管理', icon: '🎭', perm: 'sysRole/page' },
  { id: 'permission', name: '权限管理', icon: '🔐', perm: 'sysRole/page' },
  { id: 'position', name: '职位管理', icon: '💼', perm: 'sysPos/page' },
  { id: 'organization', name: '组织管理', icon: '🏢', perm: 'sysOrg/list' },
  { id: 'cache', name: '缓存管理', icon: '💾', perm: 'sysConfig/page' },
  { id: 'config', name: '配置管理', icon: '⚙️', perm: 'sysConfig/page' },
  { id: 'dictionary', name: '字典管理', icon: '📚', perm: 'sysDictType/page' },
  { id: 'menu', name: '菜单管理', icon: '📋', perm: 'sysMenu/list' },
  { id: 'task', name: '定时任务', icon: '⏰', perm: 'sysJob/page' },
  { id: 'log', name: '日志管理', icon: '📄', perm: 'sysLogOp/page' },
  { id: 'plugin', name: '插件管理', icon: '🔌', perm: 'sysPlugin/page' },
  { id: 'tenant', name: '租户管理', icon: '🏠', perm: 'sysTenant/page' },
  { id: 'apps', name: '应用管理', icon: '📦' },
  { id: 'appearance', name: '外观设置', icon: '🎨' },
  { id: 'dock', name: '程序坞设置', icon: '📱' },
  { id: 'desktop', name: '桌面图标', icon: '🖥️' },
  { id: 'widgets', name: '桌面挂件', icon: '📊' },
];

const { activeTab, filteredItems, setActiveTab } = useSettingsNavigation(settingsItems);

const menus = [
  {
    id: 'settings',
    label: '系统设置',
    items: [
      { label: '关于系统设置', shortcut: '' },
      { type: 'separator' },
      { label: '退出系统设置', shortcut: '⌘Q', action: 'close-window' },
    ],
  },
  { id: 'file', label: '文件', items: [{ label: '关闭', shortcut: '⌘W' }] },
  { id: 'window', label: '窗口', items: [{ label: '最小化', shortcut: '⌘M' }] },
  { id: 'help', label: '帮助', items: [{ label: '系统设置帮助', shortcut: '?' }] },
];

useAppMenu(menus);

onMounted(() => {
  windowsStore.updateWindowForAppId(menus[0].id, 800, 640);
});
</script>

<template>
  <div class="settings-app">
    <div class="app-sidebar">
      <nav class="app-nav">
        <div
          v-for="item in filteredItems"
          :key="item.id"
          class="app-nav-item"
          :class="{ 'is-active': activeTab === item.id }"
          @click="setActiveTab(item.id)"
        >
          <span class="app-nav-icon">{{ item.icon }}</span>
          <span>{{ item.name }}</span>
        </div>
      </nav>
    </div>

    <div class="app-content">
      <div class="app-body">
        <AccountSettings v-if="activeTab === 'account'" />
        <UserSettings v-else-if="activeTab === 'user'" />
        <RoleSettings v-else-if="activeTab === 'role'" />
        <PermissionSettings v-else-if="activeTab === 'permission'" />
        <PositionSettings v-else-if="activeTab === 'position'" />
        <OrganizationSettings v-else-if="activeTab === 'organization'" />
        <CacheSettings v-else-if="activeTab === 'cache'" />
        <ConfigSettings v-else-if="activeTab === 'config'" />
        <DictionarySettings v-else-if="activeTab === 'dictionary'" />
        <MenuSettings v-else-if="activeTab === 'menu'" />
        <TaskSettings v-else-if="activeTab === 'task'" />
        <LogSettings v-else-if="activeTab === 'log'" />
        <PluginSettings v-else-if="activeTab === 'plugin'" />
        <TenantSettings v-else-if="activeTab === 'tenant'" />
        <AppsSettings v-else-if="activeTab === 'apps'" />
        <AppearanceSettings v-else-if="activeTab === 'appearance'" />
        <DockSettings v-else-if="activeTab === 'dock'" />
        <DesktopIconsSettings v-else-if="activeTab === 'desktop'" />
        <WidgetSettings v-else-if="activeTab === 'widgets'" />
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/setting.css';
@import '/@/styles/app.css';
</style>
