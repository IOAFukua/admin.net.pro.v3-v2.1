<script setup lang="ts">
import { ref, onMounted, nextTick, onUnmounted, watch } from 'vue';
import { useAppMenu } from '/@/composables/useAppMenu';
import { useOsLogsStore } from '/@/stores/os.logs';
import { useOsAppsStore } from '/@/stores/os.apps';
import { useOsWindowsStore } from '/@/stores/os.windows';
import type { OsLogEntry } from '/@/stores/os.logs';

// 获取各子模块
const logsStore = useOsLogsStore();
const appsStore = useOsAppsStore();
const windowsStore = useOsWindowsStore();

// 监听日志变化
watch(
  () => logsStore.logs,
  (newLogs, oldLogs) => {
    if (debugMode.value && newLogs.length > oldLogs?.length) {
      const newLog = newLogs[newLogs.length - 1];
      const categoryColors: Record<string, string> = {
        window: '\x1b[35m',
        app: '\x1b[34m',
        system: '\x1b[36m',
        user: '\x1b[32m',
      };
      const color = categoryColors[newLog.category] || '\x1b[37m';
      const logContent = `${color}[${newLog.timestamp}] [${newLog.category.toUpperCase()}] ${newLog.action}\x1b[0m ${newLog.details}`;
      history.value.push({ type: 'log', content: logContent });

      nextTick(() => {
        if (outputRef.value) {
          outputRef.value.scrollTop = outputRef.value.scrollHeight;
        }
      });
    }
  },
  { deep: true }
);

// 全局日志收集
interface LogEntry {
  type: 'log' | 'warn' | 'error' | 'info';
  message: string;
  timestamp: string;
  source?: string;
}

const globalLogs = ref<LogEntry[]>([]);
const debugMode = ref(false);
let originalConsole: {
  log: typeof console.log;
  warn: typeof console.warn;
  error: typeof console.error;
  info: typeof console.info;
} | null = null;

// 拦截 console 方法
function interceptConsole() {
  originalConsole = {
    log: console.log,
    warn: console.warn,
    error: console.error,
    info: console.info,
  };

  const formatArgs = (args: any[]): string => {
    return args
      .map((arg) => {
        if (typeof arg === 'object') {
          try {
            return JSON.stringify(arg, null, 2);
          } catch {
            return String(arg);
          }
        }
        return String(arg);
      })
      .join(' ');
  };

  const addLog = (type: LogEntry['type'], args: any[]) => {
    const entry: LogEntry = {
      type,
      message: formatArgs(args),
      timestamp: new Date().toLocaleTimeString(),
    };
    globalLogs.value.push(entry);

    // 限制日志数量
    if (globalLogs.value.length > 500) {
      globalLogs.value.shift();
    }

    // 实时显示日志
    if (debugMode.value) {
      const colorMap = {
        log: '\x1b[37m',
        warn: '\x1b[33m',
        error: '\x1b[31m',
        info: '\x1b[36m',
      };
      const prefixMap = {
        log: '[LOG]',
        warn: '[WARN]',
        error: '[ERROR]',
        info: '[INFO]',
      };
      const logContent = `${colorMap[type]}${entry.timestamp} ${prefixMap[type]}\x1b[0m ${entry.message}`;
      history.value.push({ type: 'log', content: logContent });

      nextTick(() => {
        if (outputRef.value) {
          outputRef.value.scrollTop = outputRef.value.scrollHeight;
        }
      });
    }
  };

  console.log = (...args) => {
    originalConsole!.log(...args);
    addLog('log', args);
  };

  console.warn = (...args) => {
    originalConsole!.warn(...args);
    addLog('warn', args);
  };

  console.error = (...args) => {
    originalConsole!.error(...args);
    addLog('error', args);
  };

  console.info = (...args) => {
    originalConsole!.info(...args);
    addLog('info', args);
  };
}

// 恢复原始 console
function restoreConsole() {
  if (originalConsole) {
    console.log = originalConsole.log;
    console.warn = originalConsole.warn;
    console.error = originalConsole.error;
    console.info = originalConsole.info;
    originalConsole = null;
  }
}

// App 内部菜单
const menus = [
  {
    id: 'terminal',
    label: '终端',
    items: [
      { label: '关于终端', shortcut: '' },
      { type: 'separator' },
      { label: '设置...', shortcut: '⌘,' },
      { type: 'separator' },
      { label: '退出终端', shortcut: '⌘Q', action: 'close-window' },
    ],
  },
  {
    id: 'edit',
    label: '编辑',
    items: [
      { label: '撤销', shortcut: '⌘Z' },
      { type: 'separator' },
      { label: '拷贝', shortcut: '⌘C' },
      { label: '粘贴', shortcut: '⌘V' },
      { type: 'separator' },
      { label: '全选', shortcut: '⌘A' },
      { label: '清除', shortcut: '⌘K' },
    ],
  },
  {
    id: 'view',
    label: '视图',
    items: [{ label: '清除滚动back', shortcut: '⌘K' }, { type: 'separator' }, { label: '进入全屏幕', shortcut: '⌃⌘F' }],
  },
  {
    id: 'window',
    label: '窗口',
    items: [
      { label: '最小化', shortcut: '⌘M' },
      { label: '缩放', shortcut: '' },
    ],
  },
  { id: 'help', label: '帮助', items: [{ label: '终端帮助', shortcut: '?' }] },
];

useAppMenu(menus);

const outputRef = ref<HTMLElement | null>(null);
const inputRef = ref<HTMLInputElement | null>(null);
const command = ref('');

interface HistoryItem {
  type: 'command' | 'output' | 'log';
  content: string;
}

const history = ref<HistoryItem[]>([
  { type: 'output', content: '\x1b[1;32mWebOS Terminal v1.0.0\x1b[0m' },
  { type: 'output', content: 'Type "help" for available commands.\n' },
  { type: 'output', content: 'Type "debug on" to enable real-time console logs.\n' },
]);

const commandHistory = ref<string[]>([]);
const historyIndex = ref(-1);

const commands: Record<string, (args: string[]) => string> = {
  help: () => `Available commands:
  help     - Show this help message
  ls       - List directory contents
  pwd      - Print working directory
  whoami   - Display current user
  date     - Display current date
  clear    - Clear terminal
  echo     - Print text
  neofetch - System information
  debug    - Toggle debug mode (show console logs)
  logs     - Show collected console logs
  sysinfo  - Show WebOS system information
  top      - Show system resource usage
  ps       - Show running applications
  kill     - Close specified application
  history  - Show command history
  clearlogs - Clear collected logs
  env      - Show environment variables`,

  ls: () => `Documents  Downloads  Desktop  Pictures  Music  Public`,

  pwd: () => '/Users/admin',

  whoami: () => 'admin',

  date: () => new Date().toString(),

  clear: () => {
    history.value = [];
    return '';
  },

  echo: (args) => args.join(' '),

  neofetch: () => `
        .--.        admin@webos
      .-(    ).     ------------
    .__.(___(__).   OS: WebOS 1.0
     _     _        Host: Browser
    (_)---(_))      Kernel: Vue3
                  Shell: TypeScript
                  Terminal: WebOS
                  CPU: Virtual
                  Memory: Unlimited
  `,

  debug: (args) => {
    if (args[0] === 'on') {
      debugMode.value = true;
      return '\x1b[1;32mDebug mode enabled\x1b[0m - Console logs will be captured in real-time';
    } else if (args[0] === 'off') {
      debugMode.value = false;
      return '\x1b[33mDebug mode disabled\x1b[0m';
    } else {
      debugMode.value = !debugMode.value;
      return debugMode.value
        ? '\x1b[1;32mDebug mode enabled\x1b[0m - Console logs will be captured in real-time'
        : '\x1b[33mDebug mode disabled\x1b[0m';
    }
  },

  logs: () => {
    let output = '';

    // 窗口操作日志
    const storeLogs = logsStore.logs;

    if (storeLogs && storeLogs.length > 0) {
      const categoryColors: Record<string, string> = {
        window: '\x1b[35m',
        app: '\x1b[34m',
        system: '\x1b[36m',
        user: '\x1b[32m',
      };
      const windowLogs = storeLogs.map((log) => {
        const color = categoryColors[log.category] || '\x1b[37m';
        return `${color}[${log.timestamp}] [${log.category.toUpperCase()}] ${log.action}\x1b[0m ${log.details}`;
      });
      output += `\x1b[1;36m=== Window/System Logs (${storeLogs.length} entries) ===\x1b[0m\n${windowLogs.join('\n')}\n\n`;
    } else {
      output += '\x1b[33mNo window/system logs yet.\x1b[0m\n\n';
    }

    // Console 日志
    if (globalLogs.value.length > 0) {
      const lines = globalLogs.value.map((log) => {
        const colorMap = {
          log: '\x1b[37m',
          warn: '\x1b[33m',
          error: '\x1b[31m',
          info: '\x1b[36m',
        };
        const prefixMap = {
          log: '[LOG]',
          warn: '[WARN]',
          error: '[ERROR]',
          info: '[INFO]',
        };
        return `${colorMap[log.type]}${log.timestamp} ${prefixMap[log.type]}\x1b[0m ${log.message}`;
      });
      output += `\x1b[1;36m=== Console Logs (${globalLogs.value.length} entries) ===\x1b[0m\n${lines.join('\n')}`;
    } else {
      output += '\x1b[33mNo console logs captured yet.\x1b[0m\nUse "debug" to enable log capture.';
    }

    return output + '\n\x1b[90mUse "clear" to clear terminal\x1b[0m';
  },

  sysinfo: () => {
    return `
\x1b[1;36m=== WebOS System Information ===\x1b[0m

\x1b[1;37mApps:\x1b[0m ${appsStore.apps.length} installed
${appsStore.apps.map((app) => `  - ${app.name} (${app.id})`).join('\n')}

\x1b[1;37mWindows:\x1b[0m ${windowsStore.windows.length} open
${windowsStore.windows.length > 0 ? windowsStore.windows.map((w) => `  - ${w.title} (z-index: ${w.zIndex})`).join('\n') : '  (none)'}

\x1b[1;37mActive Window:\x1b[0m ${windowsStore.activeWindow?.title || 'none'}

\x1b[1;37mDesktop Icons:\x1b[0m ${windowsStore.desktopIcons.length}
${windowsStore.desktopIcons.map((icon) => `  - ${icon.name}`).join('\n')}

\x1b[1;37mDebug Mode:\x1b[0m ${debugMode.value ? '\x1b[32mEnabled\x1b[0m' : '\x1b[31mDisabled\x1b[0m'}
\x1b[1;37mCaptured Logs:\x1b[0m ${globalLogs.value.length} entries
`;
  },

  top: () => {
    const memory = (performance as any).memory;
    const memoryUsage = Math.round((memory?.usedJSHeapSize / memory?.totalJSHeapSize || 0) * 100);
    return `\x1b[1;36m=== System Resource Usage ===\x1b[0m
\x1b[1;37mMemory Usage:\x1b[0m ${memoryUsage}%
\x1b[1;37mCPU Usage:\x1b[0m Virtual (Browser)
\x1b[1;37mWindow Count:\x1b[0m ${windowsStore.windows.length}
\x1b[1;37mApp Count:\x1b[0m ${appsStore.apps.length}
\x1b[1;37mTerminal History:\x1b[0m ${commandHistory.value.length} commands`;
  },

  ps: () => {
    if (windowsStore.windows.length > 0) {
      return `\x1b[1;36m=== Running Applications ===\x1b[0m
${windowsStore.windows.map((w, index) => `\x1b[32m${index + 1}\x1b[0m: ${w.title} (${w.appId}) [z-index: ${w.zIndex}]`).join('\n')}`;
    } else {
      return '\x1b[33mNo running applications.\x1b[0m';
    }
  },

  kill: (args) => {
    const appId = args[0];
    if (!appId) {
      return '\x1b[31mError: Please specify an application ID.\x1b[0m';
    }

    const windows = windowsStore.windows.filter((w) => w.appId === appId);
    if (windows.length === 0) {
      return `\x1b[31mError: Application ${appId} not found.\x1b[0m`;
    }

    windows.forEach((window) => {
      windowsStore.closeWindow(window.id);
    });

    return `\x1b[32mSuccessfully closed ${windows.length} window(s) for application ${appId}.\x1b[0m`;
  },

  history: () => {
    if (commandHistory.value.length > 0) {
      return `\x1b[1;36m=== Command History ===\x1b[0m
${commandHistory.value.map((cmd, index) => `\x1b[32m${index + 1}\x1b[0m: ${cmd}`).join('\n')}`;
    } else {
      return '\x1b[33mNo command history.\x1b[0m';
    }
  },

  clearlogs: () => {
    globalLogs.value = [];
    return '\x1b[32mSuccessfully cleared all collected logs.\x1b[0m';
  },

  env: () => {
    return `\x1b[1;36m=== Environment Variables ===\x1b[0m
\x1b[1;37mAPI URL:\x1b[0m ${import.meta.env.VITE_API_URL || 'Not set'}
\x1b[1;37mNODE_ENV:\x1b[0m ${import.meta.env.MODE || 'development'}
\x1b[1;37mVersion:\x1b[0m 1.0.0
\x1b[1;37mBrowser:\x1b[0m ${navigator.userAgent}
\x1b[1;37mScreen Size:\x1b[0m ${window.screen.width}x${window.screen.height}
`;
  },
};

function executeCommand() {
  if (!command.value.trim()) return;

  const cmd = command.value.trim();
  history.value.push({ type: 'command', content: `$ ${cmd}` });
  commandHistory.value.push(cmd);
  historyIndex.value = -1;

  const [cmdName, ...args] = cmd.split(' ');

  if (commands[cmdName]) {
    const output = commands[cmdName](args);
    if (output) {
      history.value.push({ type: 'output', content: output });
    }
  } else if (cmdName) {
    history.value.push({ type: 'output', content: `\x1b[31mCommand not found: ${cmdName}\x1b[0m` });
  }

  command.value = '';

  nextTick(() => {
    if (outputRef.value) {
      outputRef.value.scrollTop = outputRef.value.scrollHeight;
    }
  });
}

function focusInput() {
  inputRef.value?.focus();
}

// ANSI 颜色代码解析
const ansiColors: Record<string, string> = {
  '30': 'ansi-black',
  '31': 'ansi-red',
  '32': 'ansi-green',
  '33': 'ansi-yellow',
  '34': 'ansi-blue',
  '35': 'ansi-magenta',
  '36': 'ansi-cyan',
  '37': 'ansi-white',
  '90': 'ansi-bright-black',
  '91': 'ansi-bright-red',
  '92': 'ansi-bright-green',
  '93': 'ansi-bright-yellow',
  '94': 'ansi-bright-blue',
  '95': 'ansi-bright-magenta',
  '96': 'ansi-bright-cyan',
  '97': 'ansi-bright-white',
};

function parseAnsi(text: string): string {
  let result = text;

  // 转义 HTML
  result = result.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

  // 处理 ANSI 转义序列
  const ansiRegex = /\x1b\[([0-9;]+)m/g;
  const openTags: string[] = [];

  result = result.replace(ansiRegex, (_match, codes) => {
    const codeList = codes.split(';');
    let cssClasses: string[] = [];

    for (const code of codeList) {
      if (code === '0') {
        // 重置
        cssClasses = [];
        while (openTags.length > 0) {
          openTags.pop();
        }
      } else if (code === '1') {
        cssClasses.push('ansi-bold');
      } else if (ansiColors[code]) {
        cssClasses.push(ansiColors[code]);
      }
    }

    if (cssClasses.length > 0) {
      return `<span class="${cssClasses.join(' ')}">`;
    } else {
      // 重置或关闭标签
      return '</span>';
    }
  });

  // 关闭未闭合的标签
  const unclosedTags = (result.match(/<span[^>]*>/g) || []).length - (result.match(/<\/span>/g) || []).length;
  for (let i = 0; i < unclosedTags; i++) {
    result += '</span>';
  }

  return result;
}

onMounted(() => {
  focusInput();
  interceptConsole();
});

onUnmounted(() => {
  restoreConsole();
});
</script>

<template>
  <div class="terminal-app" @click="focusInput">
    <div ref="outputRef" class="terminal-output">
      <div v-for="(item, index) in history" :key="index" class="output-line" :class="item.type">
        <pre v-html="parseAnsi(item.content)"></pre>
      </div>
    </div>

    <div class="terminal-input">
      <span class="prompt">$</span>
      <input
        ref="inputRef"
        v-model="command"
        type="text"
        @keydown.enter="executeCommand"
        @keydown.up="
          () => {
            if (commandHistory.length > 0 && historyIndex < commandHistory.length - 1) {
              historyIndex++;
              command = commandHistory[commandHistory.length - 1 - historyIndex];
            }
          }
        "
        @keydown.down="
          () => {
            if (historyIndex > 0) {
              historyIndex--;
              command = commandHistory[commandHistory.length - 1 - historyIndex];
            } else if (historyIndex === 0) {
              historyIndex = -1;
              command = '';
            }
          }
        "
        spellcheck="false"
        autocomplete="off"
      />
    </div>
  </div>
</template>

<style scoped>
.terminal-app {
  height: 100%;
  background: rgba(0, 0, 0, 0.9);
  padding: var(--os-space-md);
  font-family: var(--os-font-mono);
  font-size: 13px;
  line-height: 1.5;
  cursor: text;
  overflow: hidden;
  display: flex;
  flex-direction: column;
}

.terminal-output {
  flex: 1;
  overflow-y: auto;
  color: var(--os-text-primary);
}

.output-line pre {
  margin: 0;
  white-space: pre-wrap;
  word-break: break-all;
}

.output-line.command {
  color: var(--os-accent-green);
}

.output-line.output {
  color: var(--os-text-primary);
}

.output-line.log {
  color: var(--os-text-secondary);
  font-style: italic;
}

.terminal-input {
  display: flex;
  align-items: center;
  gap: var(--os-space-sm);
  margin-top: var(--os-space-sm);
}

.prompt {
  color: var(--os-accent-green);
  font-weight: 600;
}

.terminal-input input {
  flex: 1;
  background: transparent;
  border: none;
  outline: none;
  color: var(--os-text-primary);
  font-family: inherit;
  font-size: inherit;
  caret-color: var(--os-accent-green);
}

/* ANSI Colors */
.ansi-black {
  color: #1a1a1a;
}
.ansi-red {
  color: #e74c3c;
}
.ansi-green {
  color: #2ecc71;
}
.ansi-yellow {
  color: #f39c12;
}
.ansi-blue {
  color: #3498db;
}
.ansi-magenta {
  color: #9b59b6;
}
.ansi-cyan {
  color: #1abc9c;
}
.ansi-white {
  color: #ecf0f1;
}
.ansi-bright-black {
  color: #636e72;
}
.ansi-bright-red {
  color: #ff7675;
}
.ansi-bright-green {
  color: #55efc4;
}
.ansi-bright-yellow {
  color: #ffeaa7;
}
.ansi-bright-blue {
  color: #74b9ff;
}
.ansi-bright-magenta {
  color: #a29bfe;
}
.ansi-bright-cyan {
  color: #81ecec;
}
.ansi-bright-white {
  color: #ffffff;
}
.ansi-bold {
  font-weight: bold;
}
</style>
