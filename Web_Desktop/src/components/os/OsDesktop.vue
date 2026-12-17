<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue';
import { useOsAuthStore } from '/@/stores/os.auth';
import { useOsAppsStore } from '/@/stores/os.apps';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { useOsSystemStore } from '/@/stores/os.system';
import { useOsSettingsStore } from '/@/stores/os.settings';
import WidgetManager from '/@/components/widgets/WidgetManager.vue';
import { usePermission } from '/@/composables/usePermission';

const authStore = useOsAuthStore();
const appsStore = useOsAppsStore();
const windowsStore = useOsWindowsStore();
const systemStore = useOsSystemStore();
const settingsStore = useOsSettingsStore();

const { hasPermission } = usePermission();

// 超级管理员显示所有桌面图标
const desktopIcons = computed(() => {
  // 直接使用 authStore 中的权限判断
  const perms = authStore.currentUser?.permissions || [];

  // 从 appsStore 生成桌面图标
  const apps = appsStore.apps || [];

  // 收集所有文件夹内的应用 ID
  const appIdsInFolders = new Set<string>();
  apps.forEach((app) => {
    if (app.type === 'folder' && app.children) {
      app.children.forEach((child) => {
        appIdsInFolders.add(child.id);
      });
    }
  });

  // 只显示顶级应用和文件夹（不在任何文件夹内的应用），并且 showOnDesktop 为 true
  let topLevelApps = apps.filter(
    (app) =>
      !appIdsInFolders.has(app.id) &&
      app.showOnDesktop !== false &&
      (app.permission == null ? true : hasPermission(app.permission || ''))
  );

  // 根据设置过滤桌面图标
  const desktopSettings = settingsStore.systemSettings.desktop || { apps: [] };
  const desktopApps = desktopSettings.apps || [];
  const appsSettings = settingsStore.systemSettings.apps || { showDynamicAppsOnDesktop: false };
  const showDynamicApps = appsSettings.showDynamicAppsOnDesktop;
  if (desktopApps.length > 0) {
    topLevelApps = topLevelApps.filter(
      (app) =>
        // 动态应用（有 appName 的应用）根据设置显示
        (app.appName && showDynamicApps) ||
        // 系统应用根据设置显示
        desktopApps.includes(app.id) ||
        (app.type === 'folder' &&
          app.children?.some((child) => desktopApps.includes(child.id) || (child.appName && showDynamicApps)))
    );
  } else {
    // 如果没有设置桌面应用列表，根据 showDynamicAppsOnDesktop 设置过滤动态应用
    if (!showDynamicApps) {
      topLevelApps = topLevelApps.filter((app) => !app.appName);
    }
  }

  const icons: any[] = [];
  let index = 0;

  // 遍历顶级应用和文件夹
  topLevelApps.forEach((app) => {
    const iconId = `desktop-${app.id}`;
    // 检查是否有保存的图标位置
    const savedIcon = windowsStore.desktopIcons.find((i) => i.id === iconId);

    // 计算顶级图标的位置
    const col = index % 6;
    const row = Math.floor(index / 6);
    const baseX = savedIcon?.x || GRID_OFFSET_X + col * gridSizeX.value;
    const baseY = savedIcon?.y || GRID_OFFSET_Y + row * gridSizeY.value;

    // 添加顶级图标
    const desktopFolderIcon = {
      id: iconId,
      name: app.name,
      icon: app.icon,
      appId: app.id,
      appName: app.appName,
      type: app.type,
      x: baseX,
      y: baseY,
      isFolder: app.type === 'folder',
      isExpanded: systemStore.expandedFolders.has(app.id),
      baseX: baseX,
      baseY: baseY,
    };
    icons.push(desktopFolderIcon);

    // 如果是文件夹且已展开，添加其下的应用图标（手机APP文件夹风格）
    if (app.type === 'folder' && app.children && systemStore.expandedFolders.has(app.id)) {
      // 为子应用计算位置（在文件夹原地形成网格）
      const gridSize = 70; // 子应用图标大小
      const labelHeight = 20; // 标签高度
      const gapX = 8; // 水平间距
      const gapY = 28; // 垂直间距
      const cols = 4; // 每行显示4个

      // 根据设置过滤子应用
      const filteredChildren = app.children.filter(
        (child: any) =>
          // 动态应用（有 appName 的应用）根据设置显示
          (child.appName && showDynamicApps) ||
          // 系统应用根据设置显示
          desktopApps.includes(child.id)
      );

      const rows = Math.ceil(filteredChildren.length / cols); // 需要显示的行数
      const padding = 20; // 背景内边距

      // 计算背景大小和位置（与 getFolderBackgroundStyle 函数保持一致）
      const width = Math.max(cols * (gridSize + gapX) - gapX + padding * 2, 200);
      const height = Math.max(rows * (gridSize + labelHeight + gapY) - gapY + padding * 2, 150);

      // 计算初始背景位置
      let left = baseX - width / 2 + 45;
      let top = baseY - height / 2 + 45;

      // 边界检查，确保背景不会超出屏幕
      const screenWidth = window.innerWidth;
      const screenHeight = window.innerHeight;

      if (left < 10) left = 10;
      if (left + width > screenWidth - 10) left = screenWidth - width - 10;
      if (top < 10) top = 10;
      if (top + height > screenHeight - 10) top = screenHeight - height - 10;

      // 计算子应用图标的起始位置（考虑背景内边距）
      const startX = left + padding;
      const startY = top + padding;

      filteredChildren.forEach((child: any, childIndex: number) => {
        const childCol = childIndex % cols;
        const childRow = Math.floor(childIndex / cols);
        const desktopIcon = {
          id: `desktop-${child.id}`,
          name: child.name,
          appName: child.appName || '',
          icon: child.icon,
          appId: child.id,
          type: child.type,
          x: startX + childCol * (gridSize + gapX),
          y: startY + childRow * (gridSize + labelHeight + gapY),
          parentId: app.id,
          isFolderChild: true,
          gridSize: gridSize,
        };
        icons.push(desktopIcon);
      });
    }

    index++;
  });

  // 超级管理员显示所有桌面图标
  if (perms.includes('*')) {
    return icons;
  }

  // 如果权限数组为空，默认显示所有图标
  if (perms.length === 0) {
    return icons;
  }

  return icons;
});

// 根据设置计算网格配置
const gridSizeX = computed(() => {
  const iconSize = settingsStore.systemSettings.desktop.iconSize;
  const spacing = settingsStore.systemSettings.desktop.iconSpacing;
  return iconSize + spacing;
});

const gridSizeY = computed(() => {
  const iconSize = settingsStore.systemSettings.desktop.iconSize;
  const spacing = settingsStore.systemSettings.desktop.iconSpacing;
  const labelHeight = settingsStore.systemSettings.desktop.showItemInfo ? 30 : 20;
  return iconSize + spacing + labelHeight;
});

const GRID_OFFSET_X = 20; // 左边距
const GRID_OFFSET_Y = 20; // 上边距

// 拖拽状态
const draggingIcon = ref<string | null>(null);
const dragOffset = ref({ x: 0, y: 0 });
const localPosition = ref({ x: 0, y: 0 });
const isActuallyDragging = ref(false);

// 图片懒加载
function setupLazyLoading() {
  // 直接在DOM中查找所有的图片元素
  const imgElements = document.querySelectorAll('.icon-img');

  imgElements.forEach((img) => {
    if (!img) return;

    // 检查图片是否已经加载
    if (img.src && img.src !== window.location.href && img.src !== 'about:blank') {
      return;
    }

    // 直接设置 src 属性，不使用交叉观察器
    const dataSrc = img.dataset.src;
    if (dataSrc) {
      img.src = dataSrc;
    }
  });
}

// 切换文件夹展开/折叠状态
function toggleFolder(appId: string) {
  systemStore.toggleFolder(appId);
}

// 关闭所有展开的文件夹
function closeAllFolders() {
  systemStore.closeAllFolders();
}

// 初始化桌面图标
function initDesktopIcons() {
  // 收集当前显示的桌面图标ID
  const currentIconIds = new Set(desktopIcons.value.map((icon) => icon.id));

  // 收集需要移除的图标ID
  const iconsToRemove = windowsStore.desktopIcons.filter((icon) => !currentIconIds.has(icon.id));

  // 移除不再显示的图标
  if (iconsToRemove.length > 0) {
    iconsToRemove.forEach((icon) => {
      windowsStore.removeDesktopIcon(icon.id);
    });
  }

  // 收集所有桌面图标
  const iconsToAdd: any[] = [];

  // 遍历顶级应用和文件夹，重新计算所有图标的位置
  desktopIcons.value.forEach((icon, index) => {
    // 计算新图标的位置
    const col = index % 6;
    const row = Math.floor(index / 6);
    const baseX = GRID_OFFSET_X + col * gridSizeX.value;
    const baseY = GRID_OFFSET_Y + row * gridSizeY.value;

    // 检查是否已经在 desktopIcons 中
    const existingIcon = windowsStore.desktopIcons.find((i) => i.id === icon.id);

    if (existingIcon) {
      // 更新现有图标的位置
      windowsStore.updateDesktopIcon(icon.id, baseX, baseY);
    } else {
      // 添加新图标到 desktopIcons 数组
      iconsToAdd.push({
        id: icon.id,
        x: baseX,
        y: baseY,
      });
    }

    // 更新图标对象的位置
    icon.x = baseX;
    icon.y = baseY;
  });

  // 如果有新图标，添加到 windowsStore 中并保存
  if (iconsToAdd.length > 0) {
    // 使用新的 addDesktopIcons 方法
    windowsStore.addDesktopIcons(iconsToAdd);
  }
}

// 生命周期
onMounted(() => {
  // 组件挂载后设置图片懒加载
  setTimeout(() => {
    setupLazyLoading();
  }, 100);

  // 初始化桌面图标
  setTimeout(() => {
    initDesktopIcons();
  }, 500);
});

// 监听桌面图标变化，重新设置图片懒加载
watch(
  desktopIcons,
  () => {
    // 延迟更长时间，确保图片元素已经被渲染
    setTimeout(() => {
      setupLazyLoading();
    }, 300);
  },
  { deep: true }
);

// 监听桌面图标设置变化，重新初始化桌面图标
watch(
  () => settingsStore.systemSettings.desktop.apps,
  () => {
    // 延迟一段时间，确保设置已经更新
    setTimeout(() => {
      // 重新初始化桌面图标
      initDesktopIcons();
    }, 500);
  },
  { deep: true }
);

// 获取文件夹内的应用数量
function getFolderAppCount(folderId: string) {
  const app = appsStore.getAppById(folderId);
  if (!app || !app.children) return 0;

  // 根据设置过滤应用
  const desktopApps = settingsStore.systemSettings.desktop.apps || [];
  const showDynamicApps = settingsStore.systemSettings.apps.showDynamicAppsOnDesktop;
  if (desktopApps.length > 0) {
    return app.children.filter(
      (child: any) =>
        // 动态应用（有 appName 的应用）根据设置显示
        (child.appName && showDynamicApps) ||
        // 系统应用根据设置显示
        desktopApps.includes(child.id)
    ).length;
  } else {
    // 如果没有设置桌面应用列表，根据 showDynamicAppsOnDesktop 设置过滤动态应用
    if (!showDynamicApps) {
      return app.children.filter((child: any) => !child.appName).length;
    }
  }

  return app.children.length;
}

// 打开应用
function openApp(appId: string, isFolder = false) {
  systemStore.openApp(appId, isFolder);
}

function handleDesktopClick(event: MouseEvent) {
  // 检查点击是否在任何文件夹或其子元素上
  let clickedOnFolder = false;
  systemStore.expandedFolders.forEach((folderId) => {
    if (systemStore.isClickOnFolder(event, folderId)) {
      clickedOnFolder = true;
    }
  });

  // 如果点击的是桌面空白区域，关闭所有展开的文件夹
  if (!clickedOnFolder) {
    closeAllFolders();
  }
}

// 开始拖拽图标
function startDrag(e: MouseEvent, iconId: string, iconX: number, iconY: number) {
  e.preventDefault();
  e.stopPropagation();

  draggingIcon.value = iconId;
  isActuallyDragging.value = false;
  dragOffset.value = {
    x: e.clientX - iconX,
    y: e.clientY - iconY,
  };
  localPosition.value = { x: iconX, y: iconY };

  document.addEventListener('mousemove', onDrag);
  document.addEventListener('mouseup', stopDrag);
}

// 拖拽中
function onDrag(e: MouseEvent) {
  if (!draggingIcon.value) return;

  isActuallyDragging.value = true;

  const newX = e.clientX - dragOffset.value.x;
  const newY = e.clientY - dragOffset.value.y;

  localPosition.value = { x: newX, y: newY };
}

// 停止拖拽，对齐到网格
function stopDrag() {
  if (draggingIcon.value && isActuallyDragging.value) {
    // 计算对齐后的位置
    const alignedX =
      Math.round((localPosition.value.x - GRID_OFFSET_X) / gridSizeX.value) * gridSizeX.value + GRID_OFFSET_X;
    const alignedY =
      Math.round((localPosition.value.y - GRID_OFFSET_Y) / gridSizeY.value) * gridSizeY.value + GRID_OFFSET_Y;

    // 限制范围，确保不超出桌面
    const maxX = window.innerWidth - gridSizeX.value - 20;
    const maxY = window.innerHeight - gridSizeY.value - 60;

    const finalX = Math.max(GRID_OFFSET_X, Math.min(alignedX, maxX));
    const finalY = Math.max(GRID_OFFSET_Y, Math.min(alignedY, maxY));

    // 更新图标位置并保存到 localStorage
    const icon = desktopIcons.value.find((i) => i.id === draggingIcon.value);
    if (icon) {
      // 直接更新图标位置
      icon.x = finalX;
      icon.y = finalY;
      // 保存到 localStorage
      windowsStore.updateDesktopIcon(draggingIcon.value, finalX, finalY);
    }
  }

  draggingIcon.value = null;
  isActuallyDragging.value = false;
  document.removeEventListener('mousemove', onDrag);
  document.removeEventListener('mouseup', stopDrag);
}

// 获取图标样式
function getIconStyle(icon: any) {
  const style: any = {
    left: icon.x + 'px',
    top: icon.y + 'px',
  };

  // 为子应用图标设置大小
  if (icon.isFolderChild) {
    style.width = `${icon.gridSize}px`;
    style.height = `${icon.gridSize + 20}px`; // 20px 是标签高度
  }

  // 拖拽时的样式
  if (draggingIcon.value === icon.id && isActuallyDragging.value) {
    style.left = localPosition.value.x + 'px';
    style.top = localPosition.value.y + 'px';
    style.zIndex = 9999;
    style.opacity = 0.8;
    style.transform = 'scale(1.05)';
  }

  return style;
}

// 获取图标包装器样式（根据设置动态调整大小）
function getIconWrapperStyle() {
  const iconSize = settingsStore.systemSettings.desktop.iconSize;
  return {
    width: `${iconSize}px`,
    height: `${iconSize}px`,
  };
}

// 获取图标信息（显示项目信息时使用）
function getIconInfo(icon: any) {
  const app = appsStore.getAppById(icon.appId);
  if (app) {
    return app.appName ? '动态应用' : '系统应用';
  }
  return '';
}

// 获取文件夹背景样式
function getFolderBackgroundStyle(icon: any) {
  // 找到对应的应用
  const app = appsStore.getAppById(icon.appId);
  if (!app || !app.children) {
    return {};
  }

  const childCount = app.children.length;
  const cols = 4; // 每行显示4个
  const rows = Math.ceil(childCount / cols);

  // 子应用图标大小和间距
  const gridSize = 70; // 子应用图标大小
  const labelHeight = 20; // 标签高度
  const gapX = 8; // 水平间距
  const gapY = 28; // 垂直间距

  // 计算背景大小
  const padding = 20; // 背景内边距
  const width = Math.max(cols * (gridSize + gapX) - gapX + padding * 2, 200); // 最小宽度200px
  const height = Math.max(rows * (gridSize + labelHeight + gapY) - gapY + padding * 2, 150); // 最小高度150px

  // 计算背景位置（以文件夹图标为中心）
  let left = icon.baseX - width / 2 + 45; // 45 是文件夹图标宽度的一半
  let top = icon.baseY - height / 2 + 45; // 45 是文件夹图标高度的一半

  // 边界检查，确保背景不会超出屏幕
  const screenWidth = window.innerWidth;
  const screenHeight = window.innerHeight;

  // 检查左侧边界
  if (left < 10) {
    left = 10;
  }

  // 检查右侧边界
  if (left + width > screenWidth - 10) {
    left = screenWidth - width - 10;
  }

  // 检查顶部边界
  if (top < 10) {
    top = 10;
  }

  // 检查底部边界
  if (top + height > screenHeight - 10) {
    top = screenHeight - height - 10;
  }

  return {
    left: `${left}px`,
    top: `${top}px`,
    width: `${width}px`,
    height: `${height}px`,
  };
}
</script>

<template>
  <div class="os-desktop" @click="handleDesktopClick">
    <!-- Desktop Background -->
    <div class="desktop-bg">
      <div class="bg-gradient"></div>
    </div>

    <!-- Desktop Icons - macOS Style -->
    <div class="desktop-icons">
      <!-- 文件夹背景（当文件夹展开时显示） -->
      <div
        v-for="icon in desktopIcons.filter((i) => i.isFolder && i.isExpanded)"
        :key="`folder-bg-${icon.appId}`"
        class="folder-background"
        :style="getFolderBackgroundStyle(icon)"
        :data-folder-id="icon.appId"
      ></div>

      <!-- 桌面图标 -->
      <div
        v-for="icon in desktopIcons"
        :key="icon.id"
        :title="icon.description"
        class="desktop-icon"
        :class="{
          'is-dragging': draggingIcon === icon.id && isActuallyDragging,
          'folder-icon': icon.type === 'folder',
          'expanded-folder': icon.type === 'folder' && icon.isExpanded,
          'folder-child': icon.isFolderChild,
        }"
        :style="getIconStyle(icon)"
        :data-folder-id="icon.type === 'folder' ? icon.appId : icon.parentId"
        @dblclick="icon.type === 'folder' ? toggleFolder(icon.appId) : openApp(icon.appId, false)"
        @mousedown="startDrag($event, icon.id, icon.x, icon.y)"
      >
        <div class="icon-wrapper" :class="{ 'small-icon': icon.isFolderChild }" :style="getIconWrapperStyle()">
          <img :src="`/icons/${icon.type === 'folder' ? 'folder' : icon.icon}.svg`" :alt="icon.name" class="icon-img" />
          <span v-if="icon.type === 'folder'" class="folder-indicator" :class="{ expanded: icon.isExpanded }">
            {{ getFolderAppCount(icon.appId) }}
          </span>
        </div>
        <span class="icon-label" :class="{ 'small-label': icon.isFolderChild }">{{ icon.name }}</span>
        <span v-if="settingsStore.systemSettings.desktop.showItemInfo && icon.type !== 'folder'" class="icon-info">
          {{ getIconInfo(icon) }}
        </span>
      </div>
    </div>

    <!-- Widgets -->
    <WidgetManager />

    <!-- Windows rendered in desktop -->
    <slot />
  </div>
</template>

<style scoped>
.os-desktop {
  flex: 1;
  position: relative;
  overflow: hidden;
}

.desktop-bg {
  position: absolute;
  inset: 0;
  background: linear-gradient(180deg, #2c1a4a 0%, #1a1035 30%, #0d0d1a 100%);
}

.bg-gradient {
  position: absolute;
  inset: 0;
  background:
    radial-gradient(ellipse at 20% 20%, rgba(139, 92, 246, 0.25) 0%, transparent 50%),
    radial-gradient(ellipse at 80% 80%, rgba(59, 130, 246, 0.2) 0%, transparent 50%),
    radial-gradient(ellipse at 50% 50%, rgba(20, 20, 30, 0.8) 0%, transparent 100%);
}

.desktop-icons {
  position: absolute;
  inset: 0;
  padding: 16px 20px;
}

.desktop-icon {
  position: absolute;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 6px;
  cursor: pointer;
  width: 90px;
  padding: 8px 6px;
  border-radius: 10px;
  transition:
    background 0.15s ease,
    transform 0.1s ease,
    box-shadow 0.1s ease;
  user-select: none;
}

.desktop-icon.is-dragging {
  cursor: grabbing;
  box-shadow: 0 10px 30px rgba(0, 0, 0, 0.5);
  background: rgba(255, 255, 255, 0.1);
}

.desktop-icon:hover {
  background: rgba(255, 255, 255, 0.08);
}

.desktop-icon:active {
  background: rgba(255, 255, 255, 0.04);
}

.desktop-icon:active .icon-label {
  background: rgba(10, 132, 255, 0.4);
}

.icon-wrapper {
  width: 64px;
  height: 64px;
  display: flex;
  align-items: center;
  justify-content: center;
  filter: drop-shadow(0 4px 8px rgba(0, 0, 0, 0.4));
}

.icon-img {
  width: 100%;
  height: 100%;
  object-fit: contain;
  transition: transform 0.2s ease;
}

.desktop-icon:hover .icon-img {
  transform: scale(1.05);
}

.icon-label {
  font-size: 11px;
  font-weight: 500;
  color: #fff;
  text-align: center;
  text-shadow: 0 1px 3px rgba(0, 0, 0, 0.6);
  max-width: 88px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  padding: 2px 6px;
  border-radius: 4px;
  transition: background 0.15s ease;
}

/* 文件夹图标样式 */
.desktop-icon.folder-icon .icon-wrapper {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 10px;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.2);
  transition: all 0.2s ease;
  position: relative;
}

.desktop-icon.folder-icon:hover .icon-wrapper {
  background: rgba(255, 255, 255, 0.15);
  border: 1px solid rgba(255, 255, 255, 0.3);
  transform: translateY(-2px);
  box-shadow: 0 4px 8px rgba(0, 0, 0, 0.3);
}

.desktop-icon.folder-icon .icon-label {
  color: #f0f0f0;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
  background: rgba(139, 92, 246, 0.2);
}

.desktop-icon.folder-icon:hover .icon-label {
  background: rgba(139, 92, 246, 0.3);
}

/* 展开的文件夹样式 */
.desktop-icon.expanded-folder .icon-wrapper {
  background: rgba(139, 92, 246, 0.2);
  border: 1px solid rgba(139, 92, 246, 0.4);
}

/* 文件夹指示器样式 */
.folder-indicator {
  position: absolute;
  top: -5px;
  right: -5px;
  width: 16px;
  height: 16px;
  background: rgba(139, 92, 246, 0.8);
  color: white;
  border-radius: 50%;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 10px;
  font-weight: bold;
  transition: transform 0.2s ease;
  box-shadow: 0 1px 3px rgba(0, 0, 0, 0.3);
}

.folder-indicator.expanded {
  transform: rotate(0deg);
}

/* 文件夹背景样式 */
.folder-background {
  position: absolute;
  background: rgba(255, 255, 255, 0.1);
  border-radius: 12px;
  box-shadow: 0 8px 32px rgba(0, 0, 0, 0.3);
  backdrop-filter: blur(10px);
  border: 1px solid rgba(255, 255, 255, 0.2);
  z-index: 10;
  transition: all 0.3s ease;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
}

/* 文件夹子应用样式 */
.desktop-icon.folder-child {
  opacity: 1;
  z-index: 20;
  transition: all 0.3s ease;
}

.desktop-icon.folder-child .icon-wrapper {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 8px;
  transition: all 0.2s ease;
}

.desktop-icon.folder-child:hover .icon-wrapper {
  background: rgba(255, 255, 255, 0.15);
  border: 1px solid rgba(255, 255, 255, 0.3);
  transform: translateY(-2px);
  box-shadow: 0 4px 8px rgba(0, 0, 0, 0.3);
}

/* 小图标样式 */
.icon-wrapper.small-icon {
  width: 50px;
  height: 50px;
}

.icon-wrapper.small-icon .icon-img {
  width: 32px;
  height: 32px;
}

/* 小标签样式 */
.icon-label.small-label {
  color: #f0f0f0;
  font-size: 9px;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.4);
  background: rgba(0, 0, 0, 0.3);
  padding: 2px 6px;
  border-radius: 4px;
  margin-top: 4px;
}
</style>
