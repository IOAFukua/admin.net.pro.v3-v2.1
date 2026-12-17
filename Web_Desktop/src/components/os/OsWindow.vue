<script setup lang="ts">
import { ref, computed } from 'vue';
import { useOsWindowsStore } from '/@/stores/os.windows';
import type { OsWindow } from '/@/types';
import { useWindowDrag } from '/@/composables/useWindowDrag';
import { useWindowResize } from '/@/composables/useWindowResize';
import { useWindowOperations } from '/@/composables/useWindowOperations';
import { useWindowComponent } from '/@/composables/useWindowComponent';
import ErrorBoundary from '/@/components/common/ErrorBoundary.vue';

const props = defineProps<{ window: OsWindow }>();

const windowsStore = useOsWindowsStore();
const windowRef = ref<HTMLElement | null>(null);

// 使用组合式函数
const { isDragging, startDrag, stopDrag, windowStyle } = useWindowDrag(props.window);
const { isResizing, startResize, stopResize } = useWindowResize(props.window);
const { closeWindow, minimizeWindow, maximizeWindow, handleFocus } = useWindowOperations(props.window, windowRef);
const { currentComponent } = useWindowComponent(props.window);

const isActive = computed(() => windowsStore.activeWindowId === props.window.id);
</script>

<template>
  <div
    ref="windowRef"
    class="os-window glass-panel"
    :class="{
      'is-active': isActive,
      'is-maximized': window.isMaximized,
      'is-minimized': window.isMinimized,
      'is-dragging': isDragging,
    }"
    :style="windowStyle"
    @mousedown="handleFocus"
  >
    <!-- Title Bar -->
    <div ref="titleBarRef" class="window-titlebar" @mousedown="startDrag">
      <div class="titlebar-left">
        <div class="window-controls">
          <button class="control-btn close" @click.stop="closeWindow">
            <svg width="12" height="12" viewBox="0 0 12 12">
              <path d="M1 1l10 10M11 1L1 11" stroke="currentColor" stroke-width="1.5" fill="none" />
            </svg>
          </button>
          <button class="control-btn minimize" @click.stop="minimizeWindow">
            <svg width="12" height="12" viewBox="0 0 12 12">
              <path d="M2 6h8" stroke="currentColor" stroke-width="1.5" fill="none" />
            </svg>
          </button>
          <button class="control-btn maximize" @click.stop="maximizeWindow">
            <svg v-if="!window.isMaximized" width="12" height="12" viewBox="0 0 12 12">
              <rect x="2" y="2" width="8" height="8" stroke="currentColor" stroke-width="1.2" fill="none" />
            </svg>
            <svg v-else width="12" height="12" viewBox="0 0 12 12">
              <rect x="3" y="1" width="7" height="7" stroke="currentColor" stroke-width="1.2" fill="none" />
              <path d="M1 4v6h7" stroke="currentColor" stroke-width="1.2" fill="none" />
            </svg>
          </button>
        </div>
        <span class="window-title">{{ window.title }}</span>
      </div>
      <div class="titlebar-right">
        <div class="window-icon">
          <img :src="`/icons/${window.icon}.svg`" alt="" />
        </div>
      </div>
    </div>

    <!-- Window Content -->
    <div class="window-content">
      <ErrorBoundary v-if="currentComponent">
        <component
          :is="currentComponent"
          :app-id="window.appId"
          :app-name="window.appName"
          v-bind="window.windowParams || {}"
          @close="closeWindow"
        />
      </ErrorBoundary>
    </div>

    <!-- Resize Handles -->
    <div v-if="!window.isMaximized" class="resize-handle n" @mousedown="startResize($event, 'n')"></div>
    <div v-if="!window.isMaximized" class="resize-handle e" @mousedown="startResize($event, 'e')"></div>
    <div v-if="!window.isMaximized" class="resize-handle s" @mousedown="startResize($event, 's')"></div>
    <div v-if="!window.isMaximized" class="resize-handle w" @mousedown="startResize($event, 'w')"></div>
    <div v-if="!window.isMaximized" class="resize-handle ne" @mousedown="startResize($event, 'ne')"></div>
    <div v-if="!window.isMaximized" class="resize-handle nw" @mousedown="startResize($event, 'nw')"></div>
    <div v-if="!window.isMaximized" class="resize-handle se" @mousedown="startResize($event, 'se')"></div>
    <div v-if="!window.isMaximized" class="resize-handle sw" @mousedown="startResize($event, 'sw')"></div>
  </div>
</template>

<style scoped>
.os-window {
  position: absolute;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  border-radius: 12px;
  box-shadow:
    0 22px 70px rgba(0, 0, 0, 0.56),
    0 0 0 1px rgba(255, 255, 255, 0.1);
  opacity: 0;
  animation: window-appear 0.25s ease forwards;
}

@keyframes window-appear {
  from {
    opacity: 0;
    transform: scale(0.98);
  }
  to {
    opacity: 1;
    transform: scale(1);
  }
}

.os-window.is-minimized {
  display: none;
}

.os-window.is-active {
  box-shadow:
    0 22px 70px rgba(0, 0, 0, 0.56),
    0 0 0 1px rgba(255, 255, 255, 0.15),
    0 0 0 2px rgba(10, 132, 255, 0.3);
}

.os-window.is-dragging {
  cursor: grabbing;
}

.window-titlebar {
  height: 38px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 12px;
  background: linear-gradient(to bottom, rgba(255, 255, 255, 0.08) 0%, rgba(255, 255, 255, 0.03) 100%);
  border-bottom: 1px solid rgba(255, 255, 255, 0.05);
  border-radius: 12px 12px 0 0;
  cursor: grab;
  flex-shrink: 0;
  -webkit-app-region: drag;
}

.titlebar-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.window-controls {
  display: flex;
  gap: 8px;
  -webkit-app-region: no-drag;
}

.control-btn {
  width: 12px;
  height: 12px;
  border-radius: 50%;
  border: none;
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  background: rgba(255, 255, 255, 0.15);
  transition: all 0.15s ease;
}

.control-btn svg {
  opacity: 0;
  transition: opacity 0.15s ease;
}

.control-btn:hover svg {
  opacity: 1;
}

.control-btn.close:hover {
  background: #ff5f57;
}

.control-btn.minimize:hover {
  background: #ffbd2e;
}

.control-btn.maximize:hover {
  background: #28ca41;
}

.window-title {
  font-size: 13px;
  font-weight: 400;
  color: rgba(255, 255, 255, 0.85);
  letter-spacing: 0.3px;
}

.titlebar-right {
  display: flex;
  align-items: center;
}

.window-icon {
  width: 18px;
  height: 18px;
  opacity: 0.7;
}

.window-icon img {
  width: 100%;
  height: 100%;
  object-fit: contain;
}

.window-content {
  flex: 1;
  overflow: auto;
  border-radius: 0 0 12px 12px;
}

/* Resize Handles */
.resize-handle {
  position: absolute;
  z-index: 10;
}

.resize-handle.n,
.resize-handle.s {
  left: 10px;
  right: 10px;
  height: 6px;
  cursor: ns-resize;
}

.resize-handle.n {
  top: -3px;
}
.resize-handle.s {
  bottom: -3px;
}

.resize-handle.e,
.resize-handle.w {
  top: 10px;
  bottom: 10px;
  width: 6px;
  cursor: ew-resize;
}

.resize-handle.e {
  right: -3px;
}
.resize-handle.w {
  left: -3px;
}

.resize-handle.ne,
.resize-handle.nw,
.resize-handle.se,
.resize-handle.sw {
  width: 12px;
  height: 12px;
}

.resize-handle.ne {
  top: -3px;
  right: -3px;
  cursor: nesw-resize;
}
.resize-handle.nw {
  top: -3px;
  left: -3px;
  cursor: nwse-resize;
}
.resize-handle.se {
  bottom: -3px;
  right: -3px;
  cursor: nwse-resize;
}
.resize-handle.sw {
  bottom: -3px;
  left: -3px;
  cursor: nesw-resize;
}
</style>
