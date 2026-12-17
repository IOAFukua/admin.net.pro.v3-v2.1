<script setup lang="ts">
import { ref, computed } from 'vue';
import { useOsAppsStore } from '/@/stores/os.apps';
import { useOsSettingsStore } from '/@/stores/os.settings';

const appsStore = useOsAppsStore();
const settingsStore = useOsSettingsStore();
const settings = computed(() => settingsStore.systemSettings);

// 应用管理
const apps = computed(() => appsStore.apps);
const editVisible = ref(false);
const editApp = ref({ id: '', name: '', icon: 'app', category: 'utilities' });
const searchQuery = ref('');
const activeCategory = ref<string | 'all'>('all');
const showIconPickerVisible = ref(false);

// 简单的消息提示
function msgBox(message: string, type: 'success' | 'error' | 'info' = 'info') {
  alert(message);
}

function confirmBox(message: string, onConfirm: () => void) {
  if (confirm(message)) {
    onConfirm();
  }
}

// 分类配置
const categories = [
  { key: 'system', name: '系统', icon: '⚙️' },
  { key: 'utilities', name: '工具', icon: '🔧' },
  { key: 'development', name: '开发', icon: '💻' },
  { key: 'entertainment', name: '娱乐', icon: '🎮' },
];

// 可用图标列表
const availableIcons = [
  'app',
  'settings',
  'files',
  'photos',
  'music',
  'video',
  'calendar',
  'mail',
  'chat',
  'browser',
  'terminal',
  'code',
  'calculator',
  'notes',
  'todo',
  'weather',
  'clock',
  'map',
  'news',
  'social',
  'shop',
  'game',
  'player',
];

// 筛选后的应用
const filteredApps = computed(() => {
  let result = apps.value;

  // 按分类筛选
  if (activeCategory.value !== 'all') {
    result = result.filter((a) => a.category === activeCategory.value);
  }

  // 按搜索关键词筛选
  if (searchQuery.value.trim()) {
    const query = searchQuery.value.toLowerCase();
    result = result.filter((a) => a.name.toLowerCase().includes(query) || a.icon.toLowerCase().includes(query));
  }

  return result;
});

// 按分组展示
const groupedApps = computed(() => {
  const groups: Array<{ key: string; name: string; icon: string; apps: typeof apps.value }> = [];

  if (activeCategory.value !== 'all') {
    const category = categories.find((c) => c.key === activeCategory.value);
    if (category) {
      groups.push({
        key: category.key,
        name: category.name,
        icon: category.icon,
        apps: filteredApps.value,
      });
    }
  } else {
    categories.forEach((cat) => {
      const appsInCategory = filteredApps.value.filter((a) => a.category === cat.key);
      if (appsInCategory.length > 0) {
        groups.push({
          key: cat.key,
          name: cat.name,
          icon: cat.icon,
          apps: appsInCategory,
        });
      }
    });
  }

  return groups;
});

function openNewAppForm() {
  editApp.value = { id: '', name: '', icon: 'app', category: 'utilities' };
  editVisible.value = true;
}

function openEditAppForm(app: any) {
  editApp.value = { ...app };
  editVisible.value = true;
}

function saveApp() {
  if (!editApp.value.name.trim()) {
    const message = editApp.value.id ? '请输入新应用名称不能为空' : '请输入新应用名称';
    msgBox(message, 'error');
    return;
  }

  if (editApp.value.id) {
    // 编辑现有应用
    appsStore.updateApp(editApp.value.id, {
      name: editApp.value.name,
      icon: editApp.value.icon,
      category: editApp.value.category,
    });
    msgBox('应用更新成功', 'success');
  } else {
    // 添加新应用
    const appId = Date.now().toString();
    appsStore.addApp({
      id: appId,
      name: editApp.value.name,
      icon: editApp.value.icon,
      category: editApp.value.category,
      path: `/app/${appId}`,
      type: 'system',
      permission: '',
      lazy: false,
    });
    msgBox('应用添加成功', 'success');
  }

  editVisible.value = false;
}

function removeApp(appId: string, appName: string) {
  confirmBox(`确定要移除应用「${appName}」吗？`, () => {
    appsStore.removeApp(appId);
    msgBox('应用已移除', 'success');
  });
}

function toggleApp(appId: string, appName: string, isDisabled: boolean) {
  appsStore.toggleApp(appId);
  msgBox(isDisabled ? `应用「${appName}」已启用` : `应用「${appName}」已禁用`, 'success');
}

function selectIcon(icon: string) {
  editApp.value.icon = icon;
  showIconPickerVisible.value = false;
}

// 处理图片加载失败
function handleImageError(event: Event) {
  const img = event.target as HTMLImageElement;
  if (img) {
    img.style.display = 'none';
  }
}
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>应用管理</h2>
        <p class="section-description">管理系统中的应用程序</p>
      </div>
      <div class="header-actions">
        <button class="btn-primary" @click="openNewAppForm">
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
            <path d="M12 5v14M5 12h14" />
          </svg>
          添加应用
        </button>
      </div>
    </div>

    <div class="settings-item">
      <div class="settings-item-info">
        <h4>从后端菜单加载应用</h4>
        <p class="settings-item-description">启用后，系统将从后端菜单API加载应用</p>
      </div>
      <div class="settings-item-control">
        <label class="toggle-switch">
          <input
            type="checkbox"
            :checked="settings.apps.loadAppsFromMenu"
            @change="settingsStore.updateSettings('apps', { loadAppsFromMenu: $event.target.checked })"
          />
          <span class="toggle-slider"></span>
        </label>
      </div>
    </div>

    <div class="settings-item">
      <div class="settings-item-info">
        <h4>在桌面显示动态应用</h4>
        <p class="settings-item-description">启用后，系统将在桌面显示从后端菜单加载的动态应用</p>
      </div>
      <div class="settings-item-control">
        <label class="toggle-switch">
          <input
            type="checkbox"
            :checked="settings.apps.showDynamicAppsOnDesktop"
            @change="settingsStore.updateSettings('apps', { showDynamicAppsOnDesktop: $event.target.checked })"
          />
          <span class="toggle-slider"></span>
        </label>
      </div>
    </div>

    <!-- 搜索和筛选栏 -->
    <div class="filter-bar" v-if="!editVisible">
      <div class="search-box">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
          <circle cx="11" cy="11" r="8" />
          <path d="m21 21-4.3-4.3" />
        </svg>
        <input v-model="searchQuery" type="text" class="search-input" placeholder="搜索应用..." />
        <button v-if="searchQuery" class="clear-btn" @click="searchQuery = ''">×</button>
      </div>
      <div class="category-tabs">
        <button
          v-for="cat in [{ key: 'all' as const, name: '全部', icon: '📋' }, ...categories]"
          :key="cat.key"
          class="category-tab"
          :class="{ active: activeCategory === cat.key }"
          @click="activeCategory = cat.key"
        >
          <span class="tab-icon">{{ cat.icon }}</span>
          {{ cat.name }}
          <span v-if="cat.key === 'all'" class="count-badge">{{ apps.length }}</span>
          <span v-else class="count-badge">{{ apps.filter((a) => a.category === cat.key).length }}</span>
        </button>
      </div>
    </div>

    <!-- 应用列表 -->
    <div class="app-categories" v-if="!editVisible">
      <div v-if="filteredApps.length === 0" class="empty-state">
        <div class="empty-icon">📦</div>
        <p class="empty-text">{{ searchQuery ? '没有找到匹配的应用' : '暂无应用' }}</p>
        <button class="btn-secondary" v-if="!searchQuery" @click="openNewAppForm">添加第一个应用</button>
      </div>

      <div v-for="group in groupedApps" :key="group.key" class="app-category">
        <div class="category-header">
          <div class="category-title">
            <span class="category-icon">{{ group.icon }}</span>
            <h4>{{ group.name }}</h4>
            <span class="category-count">{{ group.apps.length }} 个应用</span>
          </div>
        </div>
        <div class="app-grid">
          <div v-for="app in group.apps" :key="app.id" class="app-card" :class="{ disabled: app.disabled }">
            <div class="app-icon-wrapper">
              <div class="app-icon">
                <img :src="`/icons/${app.icon}.svg`" @error="handleImageError" />
              </div>
              <div v-if="app.disabled" class="disabled-badge">已禁用</div>
            </div>
            <div class="app-info">
              <h5>{{ app.name }}</h5>
              <p class="app-category-tag">
                {{ categories.find((c) => c.key === app.category)?.name || app.category }}
              </p>
            </div>
            <div class="app-actions">
              <button class="action-btn" @click="openEditAppForm(app)" title="编辑">
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                  <path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7" />
                  <path d="M18.5 2.5a2.121 2.121 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z" />
                </svg>
              </button>
              <button
                class="action-btn"
                :class="{ active: !app.disabled }"
                @click="toggleApp(app.id, app.name, app.disabled)"
                :title="app.disabled ? '启用' : '禁用'"
              >
                <svg
                  v-if="app.disabled"
                  width="16"
                  height="16"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  stroke-width="2"
                >
                  <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
                  <path d="M7 11V7a5 5 0 0 1 9.9-1" />
                </svg>
                <svg
                  v-else
                  width="16"
                  height="16"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  stroke-width="2"
                >
                  <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
                  <path d="M7 11V7a5 5 0 0 1 9.9-1" />
                  <path d="M7 11V7a5 5 0 0 1 9.9-1" />
                </svg>
              </button>
              <button class="action-btn danger" @click="removeApp(app.id, app.name)" title="移除">
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                  <polyline points="3 6 5 6 21 6" />
                  <path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2" />
                  <line x1="10" y1="11" x2="10" y2="17" />
                  <line x1="14" y1="11" x2="14" y2="17" />
                </svg>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- 编辑/添加应用弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <div class="modal-title">
            <span class="modal-icon">{{ editApp.id ? '✏️' : '➕' }}</span>
            <h3>{{ editApp.id ? '编辑应用' : '添加应用' }}</h3>
          </div>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>应用名称</label>
            <input v-model="editApp.name" class="form-input" placeholder="请输入应用名称" />
          </div>
          <div class="form-item">
            <label>应用图标</label>
            <div class="icon-selector">
              <div class="selected-icon-preview" @click="showIconPickerVisible = !showIconPickerVisible">
                <div class="preview-icon">
                  <img :src="`/icons/${editApp.icon}.svg`" @error="handleImageError" />
                </div>
                <span class="icon-name">{{ editApp.icon }}</span>
                <svg
                  class="dropdown-arrow"
                  width="14"
                  height="14"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  stroke-width="2"
                >
                  <polyline points="6 9 12 15 18 9"></polyline>
                </svg>
              </div>
              <div v-if="showIconPickerVisible" class="icon-picker" @click.stop>
                <div class="icon-grid">
                  <div
                    v-for="icon in availableIcons"
                    :key="icon"
                    class="icon-option"
                    :class="{ selected: editApp.icon === icon }"
                    @click="selectIcon(icon)"
                  >
                    <img :src="`/icons/${icon}.svg`" @error="handleImageError" />
                    <span>{{ icon }}</span>
                  </div>
                </div>
              </div>
            </div>
          </div>
          <div class="form-item">
            <label>应用分类</label>
            <div class="category-selector">
              <div
                v-for="cat in categories"
                :key="cat.key"
                class="category-option"
                :class="{ selected: editApp.category === cat.key }"
                @click="editApp.category = cat.key"
              >
                <span class="cat-icon">{{ cat.icon }}</span>
                <span class="cat-name">{{ cat.name }}</span>
                <svg
                  v-if="editApp.category === cat.key"
                  class="check-icon"
                  width="16"
                  height="16"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  stroke-width="3"
                >
                  <polyline points="20 6 9 17 4 12"></polyline>
                </svg>
              </div>
            </div>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="saveApp">确定</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 应用管理样式 */

.filter-bar {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-md);
  margin-bottom: var(--os-space-lg);
}

.search-box {
  display: flex;
  align-items: center;
  background: rgba(255, 255, 255, 0.06);
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: var(--os-radius-md);
  padding: 10px 14px;
  transition: all 0.2s ease;
}

.search-box:focus-within {
  border-color: rgba(10, 132, 255, 0.6);
  box-shadow: 0 0 0 3px rgba(10, 132, 255, 0.2);
  background: rgba(255, 255, 255, 0.1);
}

.search-box svg {
  color: rgba(255, 255, 255, 0.4);
  flex-shrink: 0;
}

.search-input {
  flex: 1;
  background: transparent;
  border: none;
  outline: none;
  color: var(--os-text-primary);
  font-size: 14px;
  margin-left: 10px;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.search-input::placeholder {
  color: rgba(255, 255, 255, 0.3);
}

.clear-btn {
  background: rgba(255, 255, 255, 0.1);
  border: none;
  width: 22px;
  height: 22px;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  color: rgba(255, 255, 255, 0.6);
  cursor: pointer;
  font-size: 14px;
  transition: all 0.2s ease;
}

.clear-btn:hover {
  background: rgba(255, 255, 255, 0.2);
}

.category-tabs {
  display: flex;
  gap: 6px;
  background: rgba(255, 255, 255, 0.05);
  padding: 6px;
  border-radius: var(--os-radius-md);
  flex-wrap: wrap;
}

.category-tab {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 8px 14px;
  background: transparent;
  border: none;
  color: rgba(255, 255, 255, 0.6);
  cursor: pointer;
  border-radius: var(--os-radius-sm);
  transition: all 0.2s ease;
  font-size: 13px;
  font-weight: 500;
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
}

.category-tab:hover {
  background: rgba(255, 255, 255, 0.06);
  color: rgba(255, 255, 255, 0.9);
}

.category-tab.active {
  background: rgba(10, 132, 255, 0.2);
  color: var(--os-accent-blue);
}

.tab-icon {
  font-size: 16px;
}

.count-badge {
  background: rgba(255, 255, 255, 0.1);
  padding: 2px 8px;
  border-radius: 10px;
  font-size: 11px;
}

.app-categories {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-lg);
}

.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 60px 20px;
  text-align: center;
}

.empty-icon {
  font-size: 56px;
  margin-bottom: 16px;
  opacity: 0.5;
}

.empty-text {
  color: var(--os-text-tertiary);
  font-size: 14px;
  margin-bottom: 16px;
}

.app-category {
  display: flex;
  flex-direction: column;
}

.category-header {
  margin-bottom: var(--os-space-md);
}

.category-title {
  display: flex;
  align-items: center;
  gap: 10px;
}

.category-icon {
  font-size: 20px;
}

.category-header h4 {
  font-size: 15px;
  font-weight: 600;
  color: var(--os-text-primary);
  margin: 0;
}

.category-count {
  font-size: 12px;
  color: var(--os-text-tertiary);
  background: rgba(255, 255, 255, 0.06);
  padding: 2px 10px;
  border-radius: 12px;
}

.app-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));
  gap: var(--os-space-md);
}

.app-card {
  display: flex;
  align-items: center;
  gap: var(--os-space-md);
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-md);
  transition: all 0.2s ease;
}

.app-card:hover {
  background: var(--os-glass-bg-hover);
  transform: translateY(-2px);
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.2);
}

.app-card.disabled {
  opacity: 0.6;
}

.app-card.disabled .app-icon-wrapper {
  opacity: 0.6;
}

.app-icon-wrapper {
  position: relative;
  flex-shrink: 0;
}

.app-icon {
  width: 48px;
  height: 48px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(255, 255, 255, 0.08);
  border-radius: var(--os-radius-md);
  overflow: hidden;
}

.app-icon img {
  width: 28px;
  height: 28px;
  object-fit: contain;
}

.disabled-badge {
  position: absolute;
  top: -6px;
  right: -6px;
  background: rgba(255, 69, 58, 0.9);
  color: white;
  font-size: 10px;
  padding: 2px 8px;
  border-radius: 10px;
  font-weight: 500;
}

.app-info {
  flex: 1;
  min-width: 0;
}

.app-info h5 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin: 0 0 4px 0;
}

.app-category-tag {
  font-size: 12px;
  color: var(--os-text-tertiary);
  margin: 0;
  background: rgba(255, 255, 255, 0.06);
  display: inline-block;
  padding: 2px 10px;
  border-radius: 10px;
}

.app-actions {
  display: flex;
  gap: 4px;
  flex-shrink: 0;
}

.action-btn {
  width: 32px;
  height: 32px;
  background: rgba(255, 255, 255, 0.06);
  border: none;
  color: rgba(255, 255, 255, 0.6);
  border-radius: var(--os-radius-sm);
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.2s ease;
}

.action-btn:hover {
  background: rgba(255, 255, 255, 0.12);
  color: var(--os-text-primary);
}

.action-btn.active {
  background: rgba(16, 185, 129, 0.2);
  color: #10b981;
}

.action-btn.danger:hover {
  background: rgba(255, 69, 58, 0.15);
  color: var(--os-accent-red);
}

/* 弹窗样式 */

.modal-title {
  display: flex;
  align-items: center;
  gap: 10px;
}

.modal-icon {
  font-size: 22px;
}

/* 图标选择器 */

.icon-selector {
  position: relative;
}

.selected-icon-preview {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px;
  background: rgba(255, 255, 255, 0.06);
  border: 1px solid rgba(255, 255, 255, 0.12);
  border-radius: var(--os-radius-md);
  cursor: pointer;
  transition: all 0.2s ease;
}

.selected-icon-preview:hover {
  background: rgba(255, 255, 255, 0.1);
  border-color: rgba(10, 132, 255, 0.4);
}

.preview-icon {
  width: 40px;
  height: 40px;
  background: rgba(255, 255, 255, 0.08);
  border-radius: var(--os-radius-sm);
  display: flex;
  align-items: center;
  justify-content: center;
}

.preview-icon img {
  width: 24px;
  height: 24px;
  object-fit: contain;
}

.fallback-icon {
  font-size: 20px;
}

.icon-name {
  flex: 1;
  color: var(--os-text-primary);
  font-size: 14px;
  font-family: 'SF Mono', Monaco, 'Cascadia Code', monospace;
}

.dropdown-arrow {
  color: rgba(255, 255, 255, 0.4);
}

.icon-picker {
  position: absolute;
  top: 100%;
  left: 0;
  right: 0;
  margin-top: 8px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-md);
  padding: 12px;
  z-index: 100;
  box-shadow: 0 8px 32px rgba(0, 0, 0, 0.3);
}

.icon-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(80px, 1fr));
  gap: 8px;
}

.icon-option {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 6px;
  padding: 12px;
  background: rgba(255, 255, 255, 0.04);
  border: 1px solid transparent;
  border-radius: var(--os-radius-md);
  cursor: pointer;
  transition: all 0.2s ease;
}

.icon-option:hover {
  background: rgba(255, 255, 255, 0.08);
  border-color: rgba(255, 255, 255, 0.1);
}

.icon-option.selected {
  background: rgba(10, 132, 255, 0.15);
  border-color: rgba(10, 132, 255, 0.4);
}

.icon-option img {
  width: 28px;
  height: 28px;
  object-fit: contain;
}

.icon-option span {
  font-size: 11px;
  color: var(--os-text-tertiary);
  font-family: 'SF Mono', Monaco, 'Cascadia Code', monospace;
}

/* 分类选择器 */

.category-selector {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 10px;
}

.category-option {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 12px;
  background: rgba(255, 255, 255, 0.06);
  border: 1px solid rgba(255, 255, 255, 0.1);
  border-radius: var(--os-radius-md);
  cursor: pointer;
  transition: all 0.2s ease;
}

.category-option:hover {
  background: rgba(255, 255, 255, 0.1);
  border-color: rgba(255, 255, 255, 0.2);
}

.category-option.selected {
  background: rgba(10, 132, 255, 0.15);
  border-color: rgba(10, 132, 255, 0.4);
}

.cat-icon {
  font-size: 22px;
}

.cat-name {
  flex: 1;
  color: var(--os-text-primary);
  font-size: 14px;
  font-weight: 500;
}

.check-icon {
  color: var(--os-accent-blue);
}

/* 设置选项样式 */

.settings-section {
  margin-bottom: var(--os-space-xl);
}

.settings-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px;
  background: var(--os-glass-bg);
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-md);
  margin-bottom: 12px;
  transition: all 0.2s ease;
}

.settings-item:hover {
  background: var(--os-glass-bg-hover);
  border-color: rgba(255, 255, 255, 0.15);
}

.settings-item-info {
  flex: 1;
  margin-right: 20px;
}

.settings-item-info h4 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin: 0 0 6px 0;
}

.settings-item-description {
  font-size: 12px;
  color: var(--os-text-tertiary);
  margin: 0;
  line-height: 1.4;
}

.settings-item-control {
  flex-shrink: 0;
}

/* 开关样式 */

.toggle-switch {
  position: relative;
  display: inline-block;
  width: 50px;
  height: 24px;
}

.toggle-switch input {
  opacity: 0;
  width: 0;
  height: 0;
}

.toggle-slider {
  position: absolute;
  cursor: pointer;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background-color: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  transition: all 0.2s ease;
  border-radius: 24px;
}

.toggle-slider:before {
  position: absolute;
  content: '';
  height: 18px;
  width: 18px;
  left: 2px;
  bottom: 2px;
  background-color: white;
  transition: all 0.2s ease;
  border-radius: 50%;
}

input:checked + .toggle-slider {
  background-color: rgba(10, 132, 255, 0.6);
  border-color: rgba(10, 132, 255, 0.8);
}

input:checked + .toggle-slider:before {
  transform: translateX(26px);
}
</style>
