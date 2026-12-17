import { ref, watch, onMounted } from 'vue';

type Theme = 'light' | 'dark' | 'auto';

const STORAGE_KEY = 'webos-theme';

export function useTheme() {
  const currentTheme = ref<Theme>('auto');

  const getInitialTheme = (): Theme => {
    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored && ['light', 'dark', 'auto'].includes(stored)) {
      return stored as Theme;
    }
    return 'auto';
  };

  const applyTheme = (theme: Theme) => {
    const root = window.document.documentElement;

    if (theme === 'auto') {
      const prefersDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
      root.classList.toggle('dark', prefersDark);
      root.classList.toggle('light', !prefersDark);
    } else {
      root.classList.toggle('dark', theme === 'dark');
      root.classList.toggle('light', theme === 'light');
    }
  };

  const setTheme = (theme: Theme) => {
    currentTheme.value = theme;
    localStorage.setItem(STORAGE_KEY, theme);
    applyTheme(theme);
  };

  const toggleTheme = () => {
    if (currentTheme.value === 'light') {
      setTheme('dark');
    } else {
      setTheme('light');
    }
  };

  const isDark = ref(false);

  const updateIsDark = () => {
    if (currentTheme.value === 'auto') {
      isDark.value = window.matchMedia('(prefers-color-scheme: dark)').matches;
    } else {
      isDark.value = currentTheme.value === 'dark';
    }
  };

  const mediaQuery = window.matchMedia('(prefers-color-scheme: dark)');
  const handleThemeChange = (e: MediaQueryListEvent) => {
    if (currentTheme.value === 'auto') {
      applyTheme('auto');
      updateIsDark();
    }
  };

  watch(currentTheme, (newTheme) => {
    applyTheme(newTheme);
    updateIsDark();
  });

  onMounted(() => {
    const initialTheme = getInitialTheme();
    currentTheme.value = initialTheme;
    applyTheme(initialTheme);
    updateIsDark();

    mediaQuery.addEventListener('change', handleThemeChange);
  });

  return {
    currentTheme,
    isDark,
    setTheme,
    toggleTheme,
  };
}
