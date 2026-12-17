<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue';
import type { WidgetConfig } from '/@/types/widgets';
import { useOsSettingsStore } from '/@/stores/os.settings';

const props = defineProps<{
  widget: WidgetConfig;
}>();

const emit = defineEmits<{
  (e: 'update', updates: Partial<WidgetConfig>): void;
  (e: 'remove'): void;
  (e: 'bring-to-front'): void;
  (e: 'configure'): void;
}>();

const settingsStore = useOsSettingsStore();

const isDragging = ref(false);
const isResizing = ref(false);
const isHovering = ref(false);
const resizeDirection = ref<string | null>(null);
const dragOffset = ref({ x: 0, y: 0 });
const resizeStart = ref({ x: 0, y: 0, width: 0, height: 0 });

const GRID_OFFSET_X = 20;
const GRID_OFFSET_Y = 20;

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

const snapToGrid = (x: number, y: number) => {
  if (!settingsStore.systemSettings.desktop.snapToGrid) {
    return { x, y };
  }

  const alignedX = Math.round((x - GRID_OFFSET_X) / gridSizeX.value) * gridSizeX.value + GRID_OFFSET_X;
  const alignedY = Math.round((y - GRID_OFFSET_Y) / gridSizeY.value) * gridSizeY.value + GRID_OFFSET_Y;

  const maxX = window.innerWidth - (props.widget.width || 200) - 20;
  const maxY = window.innerHeight - (props.widget.height || 150) - 60;

  const finalX = Math.max(GRID_OFFSET_X, Math.min(alignedX, maxX));
  const finalY = Math.max(GRID_OFFSET_Y, Math.min(alignedY, maxY));

  return { x: finalX, y: finalY };
};

const style = computed(() => ({
  left: `${props.widget.x}px`,
  top: `${props.widget.y}px`,
  width: `${props.widget.width}px`,
  height: `${props.widget.height}px`,
  zIndex: props.widget.zIndex,
}));

// 拖动逻辑
const startDrag = (e: MouseEvent) => {
  // 只排除按钮区域，允许在 header 上拖动
  if (e.target instanceof HTMLElement && e.target.closest('button')) {
    return;
  }
  e.preventDefault();
  e.stopPropagation();
  
  isDragging.value = true;
  dragOffset.value = {
    x: e.clientX - props.widget.x,
    y: e.clientY - props.widget.y,
  };
  emit('bring-to-front');

  const onMove = (moveEvent: MouseEvent) => {
    if (isDragging.value) {
      moveEvent.preventDefault();
      
      let newX = moveEvent.clientX - dragOffset.value.x;
      let newY = moveEvent.clientY - dragOffset.value.y;

      // 如果开启了对齐到网格，实时对齐
      if (settingsStore.systemSettings.desktop.snapToGrid) {
        const snapped = snapToGrid(newX, newY);
        newX = snapped.x;
        newY = snapped.y;
      }

      emit('update', { x: newX, y: newY });
    }
  };

  const onUp = () => {
    isDragging.value = false;
    document.removeEventListener('mousemove', onMove);
    document.removeEventListener('mouseup', onUp);
  };

  document.addEventListener('mousemove', onMove, { passive: false });
  document.addEventListener('mouseup', onUp);
};

// 调整大小逻辑
const startResize = (e: MouseEvent, direction: string) => {
  e.preventDefault();
  e.stopPropagation();
  isResizing.value = true;
  resizeDirection.value = direction;
  resizeStart.value = {
    x: e.clientX,
    y: e.clientY,
    width: props.widget.width || 300,
    height: props.widget.height || 200,
  };
  emit('bring-to-front');

  // 记录初始位置
  const initialX = props.widget.x;
  const initialY = props.widget.y;

  const onMove = (moveEvent: MouseEvent) => {
    if (isResizing.value && resizeDirection.value) {
      moveEvent.preventDefault();
      
      let newWidth = resizeStart.value.width;
      let newHeight = resizeStart.value.height;
      let newX = initialX;
      let newY = initialY;

      const deltaX = moveEvent.clientX - resizeStart.value.x;
      const deltaY = moveEvent.clientY - resizeStart.value.y;

      if (resizeDirection.value.includes('e')) newWidth += deltaX;
      if (resizeDirection.value.includes('w')) {
        newWidth = resizeStart.value.width - deltaX;
        newX = initialX + deltaX;
      }
      if (resizeDirection.value.includes('s')) newHeight += deltaY;
      if (resizeDirection.value.includes('n')) {
        newHeight = resizeStart.value.height - deltaY;
        newY = initialY + deltaY;
      }

      // 最小尺寸限制
      const minWidth = 200;
      const minHeight = 100;

      const updates: Partial<WidgetConfig> = {};
      if (newWidth >= minWidth) {
        updates.width = newWidth;
        if (resizeDirection.value.includes('w')) updates.x = newX;
      }
      if (newHeight >= minHeight) {
        updates.height = newHeight;
        if (resizeDirection.value.includes('n')) updates.y = newY;
      }

      emit('update', updates);
    }
  };

  const onUp = () => {
    isResizing.value = false;
    resizeDirection.value = null;
    document.removeEventListener('mousemove', onMove);
    document.removeEventListener('mouseup', onUp);
  };

  document.addEventListener('mousemove', onMove, { passive: false });
  document.addEventListener('mouseup', onUp);
};
</script>

<template>
  <div
    class="widget-container"
    :class="{ 'is-dragging': isDragging, 'is-resizing': isResizing, 'is-hovering': isHovering }"
    :style="style"
    @mousedown="startDrag"
    @mouseenter="isHovering = true"
    @mouseleave="isHovering = false"
  >
    <div class="widget-glass" :class="{ 'hide-header': widget.hideTitle && !isHovering && !isDragging && !isResizing }">
      <div
        class="widget-header"
        :class="{ 'is-hidden': widget.hideTitle && !isHovering && !isDragging && !isResizing }"
      >
        <span class="widget-title">
          <span class="widget-icon">{{ widget.icon }}</span>
          {{ widget.title }}
        </span>
        <div class="widget-actions">
          <button class="widget-action-btn" @click="emit('configure')" title="配置">⚙️</button>
          <button class="widget-action-btn" @click="emit('remove')" title="移除">✕</button>
        </div>
      </div>
      <div class="widget-content-wrapper">
        <div class="widget-content">
          <slot />
        </div>
      </div>
    </div>

    <!-- Resize handles -->
    <div
      v-if="!isDragging && (isHovering || isResizing)"
      class="resize-handle n"
      @mousedown="startResize($event, 'n')"
    ></div>
    <div
      v-if="!isDragging && (isHovering || isResizing)"
      class="resize-handle e"
      @mousedown="startResize($event, 'e')"
    ></div>
    <div
      v-if="!isDragging && (isHovering || isResizing)"
      class="resize-handle s"
      @mousedown="startResize($event, 's')"
    ></div>
    <div
      v-if="!isDragging && (isHovering || isResizing)"
      class="resize-handle w"
      @mousedown="startResize($event, 'w')"
    ></div>
    <div
      v-if="!isDragging && (isHovering || isResizing)"
      class="resize-handle ne"
      @mousedown="startResize($event, 'ne')"
    ></div>
    <div
      v-if="!isDragging && (isHovering || isResizing)"
      class="resize-handle nw"
      @mousedown="startResize($event, 'nw')"
    ></div>
    <div
      v-if="!isDragging && (isHovering || isResizing)"
      class="resize-handle se"
      @mousedown="startResize($event, 'se')"
    ></div>
    <div
      v-if="!isDragging && (isHovering || isResizing)"
      class="resize-handle sw"
      @mousedown="startResize($event, 'sw')"
    ></div>
  </div>
</template>

<style scoped>
.widget-container {
  position: absolute;
  cursor: move;
  user-select: none;
  transition:
    transform 0.15s ease,
    box-shadow 0.15s ease;
}

.widget-container.is-dragging {
  opacity: 0.9;
  transform: scale(1.02);
  z-index: 9999 !important;
  transition: box-shadow 0.15s ease;
}

.widget-container.is-resizing {
  opacity: 0.95;
  transition: box-shadow 0.15s ease;
}

.widget-glass {
  width: 100%;
  height: 100%;
  background: rgba(45, 45, 47, 0.75);
  backdrop-filter: blur(20px) saturate(180%);
  -webkit-backdrop-filter: blur(20px) saturate(180%);
  border: 1px solid rgba(255, 255, 255, 0.08);
  border-radius: 16px;
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.15);
  display: flex;
  flex-direction: column;
  overflow: hidden;
  transition: all 0.2s ease;
}

.widget-container.is-hovering .widget-glass {
  background: rgba(45, 45, 47, 0.85);
  border-color: rgba(255, 255, 255, 0.15);
  box-shadow: 0 8px 32px rgba(0, 0, 0, 0.3);
}

.widget-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 10px 14px;
  border-bottom: 1px solid rgba(255, 255, 255, 0.08);
  background: linear-gradient(180deg, rgba(255, 255, 255, 0.05) 0%, transparent 100%);
  cursor: move;
  -webkit-app-region: drag;
  transition: all 0.2s ease;
  overflow: hidden;
}

.widget-glass {
  position: relative;
}

.widget-header {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  z-index: 10;
}

.widget-content-wrapper {
  height: 100%;
  box-sizing: border-box;
}

.widget-header.is-hidden {
  display: none;
}

.widget-title {
  font-size: 13px;
  font-weight: 600;
  color: #fff;
  display: flex;
  align-items: center;
  gap: 6px;
  pointer-events: none;
  white-space: nowrap;
}

.widget-icon {
  font-size: 16px;
}

.widget-actions {
  display: flex;
  gap: 4px;
  -webkit-app-region: no-drag;
  pointer-events: auto;
}

.widget-action-btn {
  width: 24px;
  height: 24px;
  border: none;
  background: rgba(255, 255, 255, 0.1);
  border-radius: 6px;
  cursor: pointer;
  font-size: 12px;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.15s ease;
  pointer-events: auto;
}

.widget-action-btn:hover {
  background: rgba(255, 255, 255, 0.2);
  transform: scale(1.05);
}

.widget-content {
  height: 100%;
  padding: 12px;
  overflow: auto;
  pointer-events: auto;
  transition: padding 0.2s ease;
}

/* Resize handles */
.resize-handle {
  position: absolute;
  background: transparent;
  z-index: 10;
}

.resize-handle.n,
.resize-handle.s {
  left: 10px;
  right: 10px;
  height: 8px;
}

.resize-handle.n {
  top: -4px;
  cursor: ns-resize;
}

.resize-handle.s {
  bottom: -4px;
  cursor: ns-resize;
}

.resize-handle.e,
.resize-handle.w {
  top: 10px;
  bottom: 10px;
  width: 8px;
}

.resize-handle.e {
  right: -4px;
  cursor: ew-resize;
}

.resize-handle.w {
  left: -4px;
  cursor: ew-resize;
}

.resize-handle.ne,
.resize-handle.nw,
.resize-handle.se,
.resize-handle.sw {
  width: 16px;
  height: 16px;
}

.resize-handle.ne {
  top: -4px;
  right: -4px;
  cursor: nesw-resize;
}

.resize-handle.nw {
  top: -4px;
  left: -4px;
  cursor: nwse-resize;
}

.resize-handle.se {
  bottom: -4px;
  right: -4px;
  cursor: nwse-resize;
}

.resize-handle.sw {
  bottom: -4px;
  left: -4px;
  cursor: nesw-resize;
}
</style>
