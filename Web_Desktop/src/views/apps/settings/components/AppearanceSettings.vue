<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue';
import { useOsSettingsStore } from '/@/stores/os.settings';

const settingsStore = useOsSettingsStore();
const appearanceSettings = computed(() => {
  const settings = settingsStore.systemSettings;
  return (
    settings?.appearance || {
      theme: 'auto',
      accentColor: '#0A84FF',
      transparency: true,
      reduceMotion: false,
    }
  );
});

// 主题选项
const themeOptions = [
  { value: 'light', label: '浅色' },
  { value: 'dark', label: '深色' },
  { value: 'auto', label: '跟随系统' },
];

// 强调色预设选项
const accentColorOptions = [
  { value: '#0A84FF', label: '蓝色' },
  { value: '#FF6B6B', label: '红色' },
  { value: '#4ECDC4', label: '青色' },
  { value: '#95E1D3', label: '薄荷绿' },
  { value: '#FFE66D', label: '黄色' },
  { value: '#DDA0DD', label: '梅红' },
  { value: '#9370DB', label: '紫色' },
  { value: '#FF8C00', label: '橙色' },
];

// 当前主题（用于显示）
const currentTheme = ref('auto');

// 初始化主题
function initTheme() {
  const theme = appearanceSettings.value.theme;
  if (theme === 'auto') {
    // 跟随系统主题
    const systemTheme = window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    currentTheme.value = systemTheme;
    document.documentElement.setAttribute('data-theme', systemTheme);
  } else {
    currentTheme.value = theme;
    document.documentElement.setAttribute('data-theme', theme);
  }
}

// 监听系统主题变化
function setupSystemThemeListener() {
  const mediaQuery = window.matchMedia('(prefers-color-scheme: dark)');

  mediaQuery.addEventListener('change', (e) => {
    if (appearanceSettings.value.theme === 'auto') {
      const newTheme = e.matches ? 'dark' : 'light';
      currentTheme.value = newTheme;
      document.documentElement.setAttribute('data-theme', newTheme);
    }
  });
}

// 更新主题
function updateTheme(theme: 'light' | 'dark' | 'auto') {
  settingsStore.updateAppearanceSettings({ theme });

  if (theme === 'auto') {
    const systemTheme = window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    currentTheme.value = systemTheme;
    document.documentElement.setAttribute('data-theme', systemTheme);
  } else {
    currentTheme.value = theme;
    document.documentElement.setAttribute('data-theme', theme);
  }
}

// 更新强调色
function updateAccentColor(color: string) {
  settingsStore.updateAppearanceSettings({ accentColor: color });
  // 应用强调色到文档
  document.documentElement.style.setProperty('--os-accent-blue', color);
  document.documentElement.style.setProperty('--os-accent-color', color);
}

// 更新透明度设置
function updateTransparency(enabled: boolean) {
  settingsStore.updateAppearanceSettings({ transparency: enabled });
  if (enabled) {
    document.documentElement.classList.remove('no-transparency');
    document.documentElement.classList.add('transparency');
  } else {
    document.documentElement.classList.remove('transparency');
    document.documentElement.classList.add('no-transparency');
  }
}

// 更新减少动画设置
function updateReduceMotion(enabled: boolean) {
  settingsStore.updateAppearanceSettings({ reduceMotion: enabled });
  if (enabled) {
    document.documentElement.classList.add('reduce-motion');
  } else {
    document.documentElement.classList.remove('reduce-motion');
  }
}

// 监听外观设置变化
watch(
  appearanceSettings,
  (newSettings) => {
    // 主题变化已经在 updateTheme 中处理
    // 强调色变化已经在 updateAccentColor 中处理
  },
  { deep: true }
);

// 组件挂载时初始化
onMounted(() => {
  initTheme();
  setupSystemThemeListener();

  // 应用透明度设置
  if (!appearanceSettings.value.transparency) {
    document.documentElement.classList.add('no-transparency');
  } else {
    document.documentElement.classList.add('transparency');
  }

  // 应用减少动画设置
  if (appearanceSettings.value.reduceMotion) {
    document.documentElement.classList.add('reduce-motion');
  }
});
</script>

<template>
  <div class="settings-section">
    <!-- 主题设置 -->
    <div class="setting-group">
      <h3>主题</h3>

      <div class="setting-item">
        <div class="setting-info">
          <h4>主题模式</h4>
          <p>选择应用的显示主题</p>
        </div>
        <div class="theme-selector">
          <button
            v-for="option in themeOptions"
            :key="option.value"
            class="theme-option"
            :class="{ active: appearanceSettings.theme === option.value }"
            @click="updateTheme(option.value as 'light' | 'dark' | 'auto')"
          >
            {{ option.label }}
          </button>
        </div>
      </div>

      <div class="setting-item">
        <div class="setting-info">
          <h4>强调色</h4>
          <p>选择应用的强调色</p>
        </div>
        <div class="accent-color-selector">
          <div class="color-picker-wrapper">
            <input
              type="color"
              :value="appearanceSettings.accentColor || '#0A84FF'"
              @input="updateAccentColor(($event.target as HTMLInputElement).value)"
              class="color-picker-input"
            />
          </div>
          <div class="color-presets">
            <button
              v-for="color in accentColorOptions"
              :key="color.value"
              class="color-preset"
              :style="{ backgroundColor: color.value }"
              :class="{ active: appearanceSettings.accentColor === color.value }"
              :title="color.label"
              @click="updateAccentColor(color.value)"
            ></button>
          </div>
        </div>
      </div>
    </div>

    <!-- 视觉效果设置 -->
    <div class="setting-group">
      <h3>视觉效果</h3>

      <div class="setting-item">
        <div class="setting-info">
          <h4>透明度效果</h4>
          <p>启用毛玻璃和半透明效果</p>
        </div>
        <button
          class="toggle-switch"
          :class="{ 'is-on': appearanceSettings.transparency }"
          @click="updateTransparency(!appearanceSettings.transparency)"
        >
          <span class="toggle-knob"></span>
        </button>
      </div>

      <div class="setting-item">
        <div class="setting-info">
          <h4>减少动画</h4>
          <p>减少或禁用动画效果以提高性能</p>
        </div>
        <button
          class="toggle-switch"
          :class="{ 'is-on': appearanceSettings.reduceMotion }"
          @click="updateReduceMotion(!appearanceSettings.reduceMotion)"
        >
          <span class="toggle-knob"></span>
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

.accent-color-selector {
  display: flex;
  align-items: center;
  gap: 12px;
}

.color-picker-wrapper {
  position: relative;
  width: 40px;
  height: 40px;
}

.color-picker-input {
  width: 100%;
  height: 100%;
  border: none;
  border-radius: 8px;
  cursor: pointer;
  overflow: hidden;
}

.color-picker-input::-webkit-color-swatch-wrapper {
  padding: 0;
}

.color-picker-input::-webkit-color-swatch {
  border: 2px solid rgba(255, 255, 255, 0.3);
  border-radius: 6px;
}

.color-presets {
  display: flex;
  gap: 8px;
}

.color-preset {
  width: 32px;
  height: 32px;
  border-radius: 8px;
  border: 2px solid transparent;
  cursor: pointer;
  transition: all 0.2s ease;
}

.color-preset:hover {
  transform: scale(1.1);
}

.color-preset.active {
  border-color: rgba(255, 255, 255, 0.8);
  box-shadow: 0 0 0 2px rgba(10, 132, 255, 0.5);
}

/* Toggle Switch Styles */
.toggle-switch {
  position: relative;
  width: 52px;
  height: 28px;
  background: rgba(255, 255, 255, 0.2);
  border-radius: 14px;
  cursor: pointer;
  border: none;
  padding: 0;
  transition: background-color 0.3s ease;
}

.toggle-switch.is-on {
  background: var(--os-accent-blue);
}

.toggle-knob {
  position: absolute;
  top: 2px;
  left: 2px;
  width: 24px;
  height: 24px;
  background: white;
  border-radius: 50%;
  transition: transform 0.3s ease;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.2);
}

.toggle-switch.is-on .toggle-knob {
  transform: translateX(24px);
}

.theme-selector {
  display: flex;
  gap: 8px;
}

.theme-option {
  padding: 8px 16px;
  border-radius: 8px;
  border: 1px solid rgba(255, 255, 255, 0.2);
  background: rgba(255, 255, 255, 0.1);
  color: inherit;
  cursor: pointer;
  transition: all 0.2s ease;
}

.theme-option:hover {
  background: rgba(255, 255, 255, 0.2);
}

.theme-option.active {
  background: var(--os-accent-blue);
  border-color: var(--os-accent-blue);
}
</style>
