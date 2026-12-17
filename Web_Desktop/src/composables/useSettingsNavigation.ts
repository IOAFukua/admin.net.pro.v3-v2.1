import { ref, computed } from 'vue';
import { usePermission } from './usePermission';
const { hasPermission } = usePermission();

interface SettingsItem {
  id: string;
  name: string;
  icon: string;
  perm?: string;
}

interface UseSettingsNavigationOptions {
  enablePermissionCheck?: boolean;
}

export function useSettingsNavigation(
  items: SettingsItem[],
  options: UseSettingsNavigationOptions = { enablePermissionCheck: true }
) {
  const activeTab = ref<string>(items[0]?.id || '');

  const filteredItems = computed(() => {
    if (!options.enablePermissionCheck) {
      return items;
    }
    return items.filter((item) => {
      if (!item.perm) return true;
      let perm = item.perm.indexOf('/') === -1 ? `${item.perm}/page` : item.perm;
      return hasPermission(perm);
    });
  });

  function setActiveTab(tabId: string) {
    activeTab.value = tabId;
  }

  return {
    activeTab,
    filteredItems,
    setActiveTab,
  };
}
