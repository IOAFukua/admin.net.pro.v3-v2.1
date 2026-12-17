import { defineStore } from 'pinia';
import { ref } from 'vue';

// 操作日志接口
export interface OsLogEntry {
  id: string;
  timestamp: string;
  category: 'window' | 'app' | 'system' | 'user';
  action: string;
  details: string;
  data?: any;
}

export const useOsLogsStore = defineStore('os.logs', () => {
  // 日志状态
  const logs = ref<OsLogEntry[]>([]);
  const maxLogs = 1000;

  function addLog(category: OsLogEntry['category'], action: string, details: string, data?: any) {
    const entry: OsLogEntry = {
      id: `log-${Date.now()}-${Math.random().toString(36).slice(2, 11)}`,
      timestamp: new Date().toLocaleTimeString(),
      category,
      action,
      details,
      data,
    };
    logs.value.push(entry);
    console.log(`[WebOS ${category.toUpperCase()}] ${action}: ${details}`);
    if (logs.value.length > maxLogs) {
      logs.value.shift();
    }
  }

  function clearLogs() {
    logs.value = [];
  }

  return {
    logs,
    maxLogs,
    addLog,
    clearLogs,
  };
});
