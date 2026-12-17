<script setup lang="ts">
import { ref, reactive, computed, onMounted, watch } from 'vue';
import { useAppMenu } from '/@/composables/useAppMenu';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { useOsAppsStore } from '/@/stores/os.apps';
import { SysFileApi } from '/@/api-services/_system/api';
import { getAPI } from '/@/utils/axios-utils';
import { downloadByUrl } from '/@/utils/download';
import FileTree from './components/FileTree.vue';
import EditFile from './components/EditFile.vue';

const props = defineProps({
  windowParams: {
    type: Object,
    default: () => {},
  },
});

const windowsStore = useOsWindowsStore();
const appsStore = useOsAppsStore();

const menus = [
  {
    id: 'finder',
    label: 'Finder',
    items: [
      { label: '关于 Finder', shortcut: '' },
      { type: 'separator' },
      { label: '设置...', shortcut: '⌘,' },
      { type: 'separator' },
      { label: '清空废纸篓...', shortcut: '⇧⌘⌫' },
      { type: 'separator' },
      { label: '退出 Finder', shortcut: '⌘Q', action: 'close-window' },
    ],
  },
  {
    id: 'file',
    label: '文件',
    items: [
      { label: '新建 Finder 窗口', shortcut: '⌘N' },
      { label: '新建文件夹', shortcut: '⇧⌘N' },
      { type: 'separator' },
      { label: '打开', shortcut: '⌘O' },
      { label: '关闭窗口', shortcut: '⌘W' },
      { type: 'separator' },
      { label: '获取信息', shortcut: '⌘I' },
    ],
  },
  {
    id: 'view',
    label: '视图',
    items: [
      { label: '图标', shortcut: '⌘1' },
      { label: '列表', shortcut: '⌘2' },
      { label: '分栏', shortcut: '⌘3' },
      { label: '画廊', shortcut: '⌘4' },
      { type: 'separator' },
      { label: '显示预览', shortcut: '⇧⌘P' },
      { type: 'separator' },
      { label: '进入全屏幕', shortcut: '⌃⌘F' },
    ],
  },
  {
    id: 'window',
    label: '窗口',
    items: [
      { label: '最小化', shortcut: '⌘M' },
      { label: '缩放', shortcut: '' },
      { type: 'separator' },
      { label: '将所有窗口移到前面', shortcut: '' },
    ],
  },
  { id: 'help', label: '帮助', items: [{ label: 'macOS 帮助', shortcut: '?' }] },
];

useAppMenu(menus);

const activeTab = ref('file-management');
const currentPath = ref('/');
const viewMode = ref<'grid' | 'list'>('list');

const tabs = [
  { id: 'favorites', name: '个人收藏' },
  { id: 'recents', name: '最近项目' },
  { id: 'applications', name: '应用程序' },
  { id: 'documents', name: '文稿' },
  { id: 'file-management', name: '文件管理' },
];

const favorites = [
  { name: 'AirDrop', icon: 'folder', path: '/' },
  { name: 'Admin.NET', icon: 'folder', path: '/Admin.NET' },
  { name: 'GoView', icon: 'folder', path: '/GoView' },
  { name: 'Web', icon: 'folder', path: '/Web' },
  { name: 'WebOS', icon: 'folder', path: '/WebOS' },
];

const recents = [
  { name: '项目报告.docx', date: '今天', type: 'doc' },
  { name: '财务报表.xlsx', date: '昨天', type: 'excel' },
  { name: '产品演示.pdf', date: '3天前', type: 'pdf' },
  { name: '会议记录.txt', date: '1周前', type: 'text' },
];

const desktopIcons = computed(() => {
  const allApps = appsStore.apps;
  const appIdsInFolders = new Set<string>();
  allApps.forEach((app) => {
    if (app.type === 'folder' && app.children) {
      app.children.forEach((child) => {
        appIdsInFolders.add(child.id);
      });
    }
  });
  return allApps.filter((app) => !appIdsInFolders.has(app.id));
});

const editRef = ref();

const state = reactive({
  loading: false,
  queryParams: {
    fileName: undefined as string | undefined,
    filePath: undefined as string | undefined,
    startTime: undefined as string | undefined,
    endTime: undefined as string | undefined,
  },
  visible: false,
  fileList: [] as any[],
  fileType: '相关文件',
  tableData: [] as any[],
  total: 0,
  currentPage: 1,
  pageSize: 20,
});

const loadData = async () => {
  state.loading = true;
  try {
    const response = await getAPI(SysFileApi).apiSysFilePagePost({
      page: state.currentPage,
      pageSize: state.pageSize,
      ...state.queryParams,
    });
    const result = (response.data as any)?.result || response.data;
    state.tableData = result?.data || result?.records || [];
    state.total = result?.total || 0;
  } catch (error) {
    console.error('加载文件列表失败:', error);
  } finally {
    state.loading = false;
  }
};

const handleQuery = () => {
  state.currentPage = 1;
  loadData();
};

const resetQuery = () => {
  state.queryParams.fileName = undefined;
  state.queryParams.filePath = undefined;
  state.queryParams.startTime = undefined;
  state.queryParams.endTime = undefined;
  handleQuery();
};

const showUpload = () => {
  state.fileList = [];
  state.visible = true;
};

const handleChange = (file: any, fileList: any[]) => {
  state.fileList = fileList;
};

const handleUpload = async () => {
  if (state.fileList.length < 1) return;
  try {
    state.loading = true;
    const files = state.fileList.map((file: any) => file.raw);
    await getAPI(SysFileApi).apiSysFileUploadFilesPostForm(files, state.fileType);
    state.visible = false;
    state.fileList = [];
    handleQuery();
  } catch (error) {
    console.error('上传失败:', error);
  } finally {
    state.loading = false;
  }
};

const handleDownload = (row: any) => {
  const fileUrl = fetchFileUrl(row);
  downloadByUrl({ url: fileUrl, fileName: row.fileName });
};

const handleDelete = (row: any) => {
  if (!confirm(`确定删除文件：【${row.fileName}】?`)) return;
  getAPI(SysFileApi)
    .apiSysFileDeletePost({ id: row.id })
    .then(() => {
      handleQuery();
    });
};

const handleEdit = (row: any) => {
  editRef.value?.openDialog(row);
};

const showPreviewDialog = (row: any) => {
  console.log('预览文件:', row.fileName);
};

const fetchFileUrl = (row: any): string => {
  if (row.bucketName == 'Local') {
    return `/${row.filePath}/${row.id}${row.suffix}`;
  } else {
    return row.url || '';
  }
};

const handleNodeChange = (node: any) => {
  state.queryParams.filePath = node.path;
  handleQuery();
};

const navigateToPath = (path: string) => {
  currentPath.value = path;
  activeTab.value = 'documents';
};

const openApp = (app: any) => {
  if (app.type === 'folder') {
    const folderPath = `/folder/${app.id}`;
    currentPath.value = folderPath;
    activeTab.value = 'documents';
  } else {
    windowsStore.openWindow(app);
  }
};

const pathParts = computed(() => {
  const parts = currentPath.value.split('/').filter(Boolean);
  return parts.map((part, index) => ({
    name: part,
    path: '/' + parts.slice(0, index + 1).join('/'),
  }));
});

const goBack = () => {
  const parts = currentPath.value.split('/');
  parts.pop();
  currentPath.value = parts.join('/') || '/';
};

const files = computed(() => {
  if (currentPath.value.startsWith('/folder/')) {
    const folderId = currentPath.value.replace('/folder/', '');
    const folderApp = appsStore.apps.find((app) => app.id === folderId && app.type === 'folder');
    if (folderApp && folderApp.children) {
      return folderApp.children.map((child) => ({
        name: child.name,
        type: child.type === 'folder' ? 'folder' : 'app',
        size: '1 KB',
        modified: '今天',
        icon: child.type === 'folder' ? 'folder' : child.icon || 'file',
        appId: child.id,
      }));
    }
  }
  return [];
});

const openFile = (item: any) => {
  if (item.appId) {
    const app = appsStore.apps.find((a) => a.id === item.appId);
    if (app && app.type === 'folder') {
      const folderPath = `/folder/${app.id}`;
      currentPath.value = folderPath;
      activeTab.value = 'documents';
    } else if (app) {
      windowsStore.openWindow(app);
    }
  } else if (item.type === 'folder') {
    const newPath = currentPath.value === '/' ? '/' + item.name : currentPath.value + '/' + item.name;
    currentPath.value = newPath;
  }
};

const getFileIcon = (suffix: string) => {
  const ext = suffix?.toLowerCase() || '';
  if (['.jpg', '.jpeg', '.png', '.gif', '.bmp', '.webp'].includes(ext)) return 'file-image';
  if (['.pdf'].includes(ext)) return 'file-pdf';
  if (['.doc', '.docx'].includes(ext)) return 'file-doc';
  if (['.xls', '.xlsx'].includes(ext)) return 'file-excel';
  if (['.ppt', '.pptx'].includes(ext)) return 'file-ppt';
  if (['.zip', '.rar', '.7z', '.tar', '.gz'].includes(ext)) return 'file-zip';
  if (['.txt'].includes(ext)) return 'file-text';
  if (['.html', '.htm', '.xml'].includes(ext)) return 'file-code';
  if (['.js', '.ts', '.jsx', '.tsx', '.vue', '.json', '.css', '.scss', '.less'].includes(ext)) return 'file-code';
  return 'file';
};

const fileManagementFiles = computed(() => {
  return state.tableData.map((item) => ({
    id: item.id,
    name: item.fileName,
    suffix: item.suffix,
    type: 'file',
    size: item.sizeKb ? `${item.sizeKb} KB` : '-',
    modified: item.createTime || '-',
    icon: getFileIcon(item.suffix),
    raw: item,
  }));
});

watch(
  () => props.windowParams,
  (newParams) => {
    if (newParams && newParams.folderId) {
      activeTab.value = 'documents';
      currentPath.value = newParams.folderPath || `/folder/${newParams.folderId}`;
    }
  },
  { immediate: true }
);

onMounted(() => {
  windowsStore.updateWindowForAppId('finder-app', 1200, 800);
  if (activeTab.value === 'file-management') {
    loadData();
  }
});

watch(activeTab, (newTab) => {
  if (newTab === 'file-management') {
    loadData();
  }
});
</script>

<template>
  <div class="finder-app">
    <div class="finder-sidebar">
      <div class="sidebar-search">
        <div class="search-input">
          <svg width="14" height="14" viewBox="0 0 16 16" fill="currentColor">
            <circle cx="6" cy="6" r="4" fill="none" stroke="currentColor" stroke-width="2" />
            <path d="M11 11L8 8" stroke="currentColor" stroke-width="2" stroke-linecap="round" />
          </svg>
          <input
            v-if="activeTab === 'file-management'"
            v-model="state.queryParams.fileName"
            placeholder="搜索文件"
            @keyup.enter="handleQuery"
          />
          <input v-else placeholder="搜索" />
        </div>
      </div>

      <div class="sidebar-section">
        <div class="section-title">常用</div>
        <div
          v-for="tab in tabs"
          :key="tab.id"
          class="sidebar-item"
          :class="{ 'is-active': activeTab === tab.id }"
          @click="activeTab = tab.id"
        >
          <div class="sidebar-item-content">
            <img
              :src="`/icons/${
                tab.id === 'favorites'
                  ? 'home'
                  : tab.id === 'recents'
                    ? 'file'
                    : tab.id === 'file-management'
                      ? 'file'
                      : 'folder'
              }.svg`"
              :alt="tab.name"
              class="sidebar-item-icon"
            />
            <span>{{ tab.name }}</span>
          </div>
        </div>
      </div>

      <div class="sidebar-section">
        <div class="section-title">个人收藏</div>
        <div v-for="fav in favorites" :key="fav.path" class="sidebar-item" @click="navigateToPath(fav.path)">
          <div class="sidebar-item-content">
            <img :src="`/icons/${fav.icon}.svg`" :alt="fav.name" class="sidebar-item-icon" />
            <span>{{ fav.name }}</span>
          </div>
        </div>
      </div>

      <div class="sidebar-section" v-if="activeTab === 'file-management'">
        <div class="section-title">文件树</div>
        <FileTree @node-click="handleNodeChange" />
      </div>
    </div>

    <div class="finder-content">
      <div class="files-toolbar">
        <div class="toolbar-left">
          <button :disabled="currentPath === '/'" @click="goBack" class="toolbar-btn">
            <svg width="16" height="16" viewBox="0 0 16 16" fill="currentColor">
              <path d="M10 12L6 8l4-4" />
            </svg>
          </button>
          <button class="toolbar-btn">
            <svg width="16" height="16" viewBox="0 0 16 16" fill="currentColor">
              <path d="M6 10l4-4-4-4" />
            </svg>
          </button>
          <div class="breadcrumb">
            <span @click="currentPath = '/'">根目录</span>
            <template v-for="(part, index) in pathParts" :key="index">
              <span class="separator">/</span>
              <span @click="currentPath = part.path">{{ part.name }}</span>
            </template>
          </div>
        </div>
        <div class="toolbar-right">
          <template v-if="activeTab === 'file-management'">
            <button class="toolbar-btn" @click="showUpload">上传</button>
            <button class="toolbar-btn" @click="resetQuery">重置</button>
          </template>
          <div class="view-toggle">
            <div class="view-toggle-group">
              <div class="view-btn" :class="{ 'is-active': viewMode === 'grid' }" @click="viewMode = 'grid'">
                <svg width="14" height="14" viewBox="0 0 16 16" fill="currentColor">
                  <rect x="1" y="1" width="6" height="6" />
                  <rect x="9" y="1" width="6" height="6" />
                  <rect x="1" y="9" width="6" height="6" />
                  <rect x="9" y="9" width="6" height="6" />
                </svg>
              </div>
              <div class="view-btn" :class="{ 'is-active': viewMode === 'list' }" @click="viewMode = 'list'">
                <svg width="14" height="14" viewBox="0 0 16 16" fill="currentColor">
                  <rect x="1" y="2" width="14" height="3" />
                  <rect x="1" y="7" width="14" height="3" />
                  <rect x="1" y="12" width="14" height="3" />
                </svg>
              </div>
            </div>
          </div>
        </div>
      </div>

      <div class="content-body">
        <template v-if="activeTab === 'recents'">
          <div class="recent-list">
            <div v-for="item in recents" :key="item.name" class="recent-item">
              <div class="item-icon">
                <img :src="`/icons/file-${item.type}.svg`" :alt="item.name" />
              </div>
              <div class="item-info">
                <span class="item-name">{{ item.name }}</span>
                <span class="item-date">{{ item.date }}</span>
              </div>
            </div>
          </div>
        </template>

        <template v-else-if="activeTab === 'applications'">
          <div class="desktop-icons">
            <div v-for="app in desktopIcons" :key="app.id" class="desktop-icon-item" @click="openApp(app)">
              <div class="desktop-icon">
                <img :src="`/icons/${app.type === 'folder' ? 'folder' : app.icon}.svg`" :alt="app.name" />
              </div>
              <span class="desktop-icon-name">{{ app.name }}</span>
            </div>
          </div>
        </template>

        <template v-else-if="activeTab === 'file-management'">
          <div class="files-content" :class="viewMode">
            <div v-if="state.loading" class="loading-indicator">加载中...</div>
            <div v-else-if="!fileManagementFiles.length" class="empty-hint">此文件夹为空</div>
            <template v-else>
              <div v-if="viewMode === 'list'" class="list-header">
                <div class="header-name">名称</div>
                <div class="header-size">大小</div>
                <div class="header-date">修改日期</div>
                <div class="header-actions">操作</div>
              </div>
              <div
                v-for="(file, index) in fileManagementFiles"
                :key="file.id"
                class="file-item"
                :class="['file-item', { 'is-grid': viewMode === 'grid' }]"
              >
                <div v-if="viewMode === 'grid'" class="file-grid">
                  <div class="file-icon">
                    <img :src="`/icons/${file.icon}.svg`" :alt="file.name" />
                  </div>
                  <span class="file-name">{{ file.name }}</span>
                </div>
                <template v-else>
                  <div class="file-icon">
                    <img :src="`/icons/${file.icon}.svg`" :alt="file.name" />
                  </div>
                  <span class="file-name">{{ file.name }}</span>
                  <span class="file-meta size">{{ file.size }}</span>
                  <span class="file-meta date">{{ file.modified }}</span>
                  <div class="file-actions">
                    <div class="action-btn" @click.stop="handleEdit(file.raw)">编辑</div>
                    <div class="action-btn" @click.stop="showPreviewDialog(file.raw)">预览</div>
                    <div class="action-btn" @click.stop="handleDownload(file.raw)">下载</div>
                    <div class="action-btn danger" @click.stop="handleDelete(file.raw)">删除</div>
                  </div>
                </template>
              </div>

              <div class="pagination-finder" v-if="state.total > state.pageSize">
                <div class="pagination-finder-info">共 {{ state.total }} 项</div>
                <div class="pagination-finder-buttons">
                  <div
                    class="action-btn"
                    :class="{ disabled: state.currentPage <= 1 }"
                    @click="
                      state.currentPage--;
                      loadData();
                    "
                  >
                    上一页
                  </div>
                  <span class="pagination-finder-current">{{ state.currentPage }}</span>
                  <div
                    class="action-btn"
                    :class="{ disabled: state.currentPage * state.pageSize >= state.total }"
                    @click="
                      state.currentPage++;
                      loadData();
                    "
                  >
                    下一页
                  </div>
                </div>
              </div>
            </template>
          </div>
        </template>

        <template v-else>
          <div class="files-content" :class="viewMode">
            <div v-if="viewMode === 'list'" class="list-header">
              <div class="header-name">名称</div>
              <div class="header-size">大小</div>
              <div class="header-date">修改日期</div>
            </div>
            <div v-for="(file, index) in files" :key="index" class="file-item" @click="openFile(file)">
              <div class="file-icon">
                <img :src="`/icons/${file.icon}.svg`" :alt="file.name" />
              </div>
              <span class="file-name">{{ file.name }}</span>
              <span v-if="viewMode === 'list'" class="file-meta size">{{ file.size || '-' }}</span>
              <span v-if="viewMode === 'list'" class="file-meta date">{{ file.modified }}</span>
            </div>
            <div v-if="files.length === 0" class="empty-hint">此文件夹为空</div>
          </div>
        </template>
      </div>
    </div>

    <div v-if="state.visible" class="modal-overlay" @click="state.visible = false">
      <div class="modal-content" @click.stop>
        <div class="modal-header">
          <div class="modal-title">上传文件</div>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <div class="select-wrapper">
              <select v-model="state.fileType" class="select-input">
                <option value="相关文件">相关文件</option>
                <option value="归档文件">归档文件</option>
              </select>
            </div>
          </div>
          <div class="upload-area">
            <div class="upload-placeholder">将文件拖到此处，或点击上传</div>
          </div>
        </div>
        <div class="modal-footer">
          <div class="action-btn" @click="state.visible = false">取消</div>
          <div class="action-btn primary" @click="handleUpload">确定</div>
        </div>
      </div>
    </div>

    <EditFile ref="editRef" title="编辑文件" @handle-query="handleQuery" />
  </div>
</template>

<style scoped>
@import '/@/styles/finder.css';

.loading-indicator {
  display: flex;
  justify-content: center;
  align-items: center;
  height: 200px;
  color: var(--os-text-tertiary);
  font-size: 14px;
}

.file-grid {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 12px;
  border-radius: 6px;
  cursor: pointer;
  transition: all var(--os-transition-fast);
}

.file-grid:hover {
  background: var(--os-glass-bg);
}

.file-grid .file-icon {
  width: 64px;
  height: 64px;
}

.file-grid .file-icon img {
  width: 100%;
  height: 100%;
  object-fit: contain;
}

.file-grid .file-name {
  max-width: 80px;
  text-align: center;
  margin-top: 8px;
  font-size: 11px;
}

.file-actions {
  display: flex;
  gap: 4px;
  opacity: 0;
  transition: opacity var(--os-transition-fast);
}

.file-item:hover .file-actions {
  opacity: 1;
}

.list-header .header-actions {
  width: 200px;
  flex-shrink: 0;
}

.toolbar-btn {
  border: none;
  background: transparent;
  color: var(--os-text-secondary);
  width: 32px;
  height: 32px;
  border-radius: var(--os-radius-sm);
  padding: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.2s ease-in-out;
  cursor: pointer;
  font-size: 12px;
}

.toolbar-btn:hover:not(:disabled) {
  background: var(--os-glass-bg-hover);
  color: var(--os-text-primary);
}

.toolbar-btn:disabled {
  opacity: 0.4;
}

.breadcrumb {
  display: flex;
  align-items: center;
  gap: 4px;
  margin-left: var(--os-space-sm);
  font-size: 12px;
}

.breadcrumb span {
  color: var(--os-text-secondary);
  cursor: pointer;
  transition: color var(--os-transition-fast);
}

.breadcrumb span:hover {
  color: var(--os-accent-blue);
}

.breadcrumb .separator {
  color: var(--os-text-tertiary);
  cursor: default;
}

.view-toggle {
  display: flex;
  align-items: center;
  gap: var(--os-space-sm);
}

.view-toggle-group {
  display: flex;
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  border: 1px solid var(--os-glass-border);
  overflow: hidden;
}

.view-btn {
  padding: 0 var(--os-space-md);
  height: 28px;
  line-height: 28px;
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: all 0.2s ease-in-out;
  color: var(--os-text-secondary);
}

.view-btn:hover {
  background: var(--os-glass-bg-hover);
  color: var(--os-text-primary);
}

.view-btn.is-active {
  background: rgba(59, 130, 246, 0.1);
  color: var(--os-accent-blue);
}

.action-btn {
  padding: 6px 12px;
  border-radius: var(--os-radius-sm);
  cursor: pointer;
  transition: all 0.2s ease-in-out;
  font-size: 11px;
  color: var(--os-text-secondary);
  background: var(--os-glass-bg-hover);
}

.action-btn:hover {
  background: var(--os-glass-bg-hover);
  color: var(--os-accent-blue);
}

.action-btn.primary {
  background: var(--os-accent-blue);
  color: white;
}

.action-btn.primary:hover {
  background: #4f46e5;
}

.action-btn.danger {
  color: var(--os-danger);
}

.action-btn.danger:hover {
  background: rgba(239, 68, 68, 0.1);
}

.action-btn.disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.pagination-finder {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 12px 16px;
  border-top: 1px solid var(--os-glass-border);
  color: var(--os-text-secondary);
  font-size: 12px;
}

.pagination-finder-info {
}

.pagination-finder-buttons {
  display: flex;
  gap: 8px;
  align-items: center;
}

.pagination-finder-current {
  min-width: 24px;
  text-align: center;
  color: var(--os-accent-blue);
  font-weight: 500;
}

.modal-overlay {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.3);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 999;
}

.modal-content {
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  width: 400px;
  box-shadow: 0 10px 15px -3px rgba(0, 0, 0, 0.1);
}

.modal-header {
  padding: 16px;
  border-bottom: 1px solid var(--os-glass-border);
}

.modal-title {
  font-size: 14px;
  font-weight: 600;
  color: var(--os-text-primary);
}

.modal-body {
  padding: 16px;
}

.modal-footer {
  padding: 12px 16px;
  border-top: 1px solid var(--os-glass-border);
  display: flex;
  justify-content: flex-end;
  gap: 8px;
}

.form-group {
  margin-bottom: 12px;
}

.select-wrapper {
  width: 100%;
}

.select-input {
  width: 100%;
  padding: 8px 12px;
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-md);
  background: var(--os-glass-bg);
  color: var(--os-text-primary);
  font-size: 12px;
  outline: none;
  cursor: pointer;
}

.upload-area {
  border: 2px dashed var(--os-glass-border);
  border-radius: var(--os-radius-md);
  padding: 40px;
  text-align: center;
  cursor: pointer;
  transition: all 0.2s ease-in-out;
}

.upload-area:hover {
  border-color: var(--os-accent-blue);
  background: rgba(59, 130, 246, 0.05);
}

.upload-placeholder {
  color: var(--os-text-secondary);
  font-size: 12px;
}
</style>
