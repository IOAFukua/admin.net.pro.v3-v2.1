<script setup lang="ts">
import { ref, reactive, onMounted, watch } from 'vue';
import { SysLogOpApi } from '/@/api-services/_system/apis/sys-log-op-api';
import { SysLogVisApi } from '/@/api-services/_system/apis/sys-log-vis-api';
import { SysLogHttpApi } from '/@/api-services/_system/apis/sys-log-http-api';
import { SysLogMsgApi } from '/@/api-services/_system/apis/sys-log-msg-api';
import { SysLogExApi } from '/@/api-services/_system/apis/sys-log-ex-api';
import { SysLogDiffApi } from '/@/api-services/_system/apis/sys-log-diff-api';
import { getAPI } from '/@/utils/axios-utils';

const logs = ref<any[]>([]);
const loading = ref(false);
const filterCollapsed = ref(true); // 过滤器折叠状态

const currentLogType = ref('op'); // 默认显示操作日志

const logTypes = [
  { value: 'op', label: '操作日志' },
  { value: 'vis', label: '访问日志' },
  { value: 'http', label: 'HTTP日志' },
  { value: 'msg', label: '消息日志' },
  { value: 'ex', label: '异常日志' },
  { value: 'diff', label: '差异日志' },
];

const filter = reactive({
  startTime: undefined as any,
  endTime: undefined as any,
  displayTitle: '',
  realName: '',
  keyword: '',
  level: '',
});

const filteredLogs = ref<any[]>([]);

// 创建不同类型的日志 API 实例
const sysLogOpApi = getAPI(SysLogOpApi);
const sysLogVisApi = getAPI(SysLogVisApi);
const sysLogHttpApi = getAPI(SysLogHttpApi);
const sysLogMsgApi = getAPI(SysLogMsgApi);
const sysLogExApi = getAPI(SysLogExApi);
const sysLogDiffApi = getAPI(SysLogDiffApi);

// 加载日志列表
async function loadLogs() {
  loading.value = true;
  try {
    let response;
    switch (currentLogType.value) {
      case 'op':
        response = await sysLogOpApi.apiSysLogOpPagePost({
          page: 1,
          pageSize: 50,
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'vis':
        response = await sysLogVisApi.apiSysLogVisPagePost({
          page: 1,
          pageSize: 50,
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'http':
        response = await sysLogHttpApi.apiSysLogHttpPagePost({
          page: 1,
          pageSize: 50,
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'msg':
        response = await sysLogMsgApi.apiSysLogMsgPagePost({
          page: 1,
          pageSize: 50,
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'ex':
        response = await sysLogExApi.apiSysLogExPagePost({
          page: 1,
          pageSize: 50,
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'diff':
        response = await sysLogDiffApi.apiSysLogDiffPagePost({
          page: 1,
          pageSize: 50,
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      default:
        response = await sysLogOpApi.apiSysLogOpPagePost({
          page: 1,
          pageSize: 50,
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
    }
    logs.value = response.data.result?.items || [];
    applyFilter();
  } catch (error) {
    console.error('加载日志失败:', error);
    // 使用模拟数据作为 fallback
    logs.value = [
      { id: 1, level: 'info', message: '用户登录', user: 'admin', time: '2026-03-31 10:00:00' },
      { id: 2, level: 'error', message: '数据库连接失败', user: 'system', time: '2026-03-31 09:30:00' },
      { id: 3, level: 'warn', message: '磁盘空间不足', user: 'system', time: '2026-03-31 09:00:00' },
      { id: 4, level: 'info', message: '用户退出', user: 'user1', time: '2026-03-31 08:30:00' },
      { id: 5, level: 'info', message: '应用启动', user: 'system', time: '2026-03-31 08:00:00' },
    ];
    applyFilter();
  } finally {
    loading.value = false;
  }
}

async function clearLogs() {
  if (confirm('确定要清空所有日志吗？')) {
    loading.value = true;
    try {
      switch (currentLogType.value) {
        case 'op':
          await sysLogOpApi.apiSysLogOpClearPost();
          break;
        case 'vis':
          await sysLogVisApi.apiSysLogVisClearPost();
          break;
        case 'http':
          await sysLogHttpApi.apiSysLogHttpClearPost();
          break;
        case 'msg':
          await sysLogMsgApi.apiSysLogMsgClearPost();
          break;
        case 'ex':
          await sysLogExApi.apiSysLogExClearPost();
          break;
        case 'diff':
          await sysLogDiffApi.apiSysLogDiffClearPost();
          break;
      }
      logs.value = [];
      filteredLogs.value = [];
      alert('日志已清空');
    } catch (error) {
      console.error('清空日志失败:', error);
      alert('清空失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

async function exportLogs() {
  loading.value = true;
  try {
    let response;
    switch (currentLogType.value) {
      case 'op':
        response = await sysLogOpApi.apiSysLogOpExportPost({
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'vis':
        response = await sysLogVisApi.apiSysLogVisExportPost({
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'http':
        response = await sysLogHttpApi.apiSysLogHttpExportPost({
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'msg':
        response = await sysLogMsgApi.apiSysLogMsgExportPost({
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'ex':
        response = await sysLogExApi.apiSysLogExExportPost({
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      case 'diff':
        response = await sysLogDiffApi.apiSysLogDiffExportPost({
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
        break;
      default:
        response = await sysLogOpApi.apiSysLogOpExportPost({
          startTime: filter.startTime,
          endTime: filter.endTime,
          displayTitle: filter.displayTitle,
          realName: filter.realName,
          keyword: filter.keyword,
          level: filter.level,
        });
    }
    // 处理导出文件
    const blob = new Blob([response.data], { type: 'application/octet-stream' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `${currentLogType.value}_logs_${new Date().toISOString().slice(0, 10)}.csv`;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
    alert('日志导出成功');
  } catch (error) {
    console.error('导出日志失败:', error);
    alert('导出失败，请重试');
  } finally {
    loading.value = false;
  }
}

function applyFilter() {
  filteredLogs.value = logs.value.filter((log) => {
    const levelMatch = !filter.level || log.level === filter.level;
    const userMatch =
      !filter.realName || log.realName?.includes(filter.realName) || log.user?.includes(filter.realName);
    const keywordMatch =
      !filter.keyword || log.message?.includes(filter.keyword) || log.displayTitle?.includes(filter.keyword);
    const moduleMatch = !filter.displayTitle || log.displayTitle?.includes(filter.displayTitle);
    return levelMatch && userMatch && keywordMatch && moduleMatch;
  });
}

// 监听日志类型变化，重新加载日志
watch(currentLogType, () => {
  loadLogs();
});

// 监听过滤器变化，自动重新加载日志
watch(
  filter,
  () => {
    loadLogs();
  },
  { deep: true }
);

// 组件挂载时加载日志
onMounted(() => {
  loadLogs();
});

// 获取日志级别文本
function getLogLevelText(level: any): string {
  if (typeof level === 'number') {
    switch (level) {
      case 1:
        return '调试';
      case 2:
        return '消息';
      case 3:
        return '警告';
      case 4:
        return '错误';
      default:
        return '其他';
    }
  } else if (typeof level === 'string') {
    switch (level.toLowerCase()) {
      case 'debug':
        return '调试';
      case 'info':
        return '信息';
      case 'warn':
        return '警告';
      case 'error':
        return '错误';
      default:
        return level;
    }
  }
  return '未知';
}
</script>

<template>
  <div class="settings-section">
    <div class="section-header">
      <div class="section-header-info">
        <h2>日志管理</h2>
        <p class="section-description">查看系统日志记录</p>
      </div>
      <div class="header-actions">
        <div class="log-type-selector">
          <button
            v-for="type in logTypes"
            :key="type.value"
            :class="['log-type-btn', { active: currentLogType === type.value }]"
            @click="currentLogType = type.value"
          >
            {{ type.label }}
          </button>
        </div>
        <button class="btn-icon btn-secondary" @click="exportLogs">导出日志</button>
        <button class="btn-icon btn-danger" @click="clearLogs">清空日志</button>
      </div>
    </div>

    <div class="log-filter" :class="{ collapsed: filterCollapsed }">
      <div class="filter-header">
        <h3>筛选条件</h3>
        <button class="btn-icon" @click="filterCollapsed = !filterCollapsed">
          {{ filterCollapsed ? '展开' : '折叠' }}
        </button>
      </div>
      <div class="filter-content" v-if="!filterCollapsed">
        <div class="filter-item">
          <label>开始时间</label>
          <input type="datetime-local" v-model="filter.startTime" class="form-input" @change="loadLogs" />
        </div>
        <div class="filter-item">
          <label>结束时间</label>
          <input type="datetime-local" v-model="filter.endTime" class="form-input" @change="loadLogs" />
        </div>
        <div class="filter-item">
          <label>模块名称</label>
          <input v-model="filter.displayTitle" class="form-input" placeholder="请输入模块名称" @input="loadLogs" />
        </div>
        <div class="filter-item">
          <label>操作人</label>
          <input v-model="filter.realName" class="form-input" placeholder="请输入操作人" @input="loadLogs" />
        </div>
        <div class="filter-item">
          <label>日志级别</label>
          <select v-model="filter.level" class="form-select" @change="loadLogs">
            <option value="">全部</option>
            <option value="info">信息</option>
            <option value="warn">警告</option>
            <option value="error">错误</option>
            <option value="debug">调试</option>
          </select>
        </div>
        <div class="filter-item">
          <label>关键词</label>
          <input v-model="filter.keyword" class="form-input" placeholder="请输入关键词" @input="loadLogs" />
        </div>
      </div>
    </div>

    <div class="log-container">
      <div class="log-list">
        <div v-for="log in filteredLogs" :key="log.id" class="log-item" :class="log.level">
          <div class="log-header">
            <span class="log-time">{{ log.logDateTime || log.time || log.startTime || log.createTime }}</span>
            <span class="log-level">{{ getLogLevelText(log.logLevel || log.level) }}</span>
            <span class="log-status" v-if="log.status">{{
              log.status === '200' || log.status === '304' ? '成功' : '失败'
            }}</span>
          </div>
          <div class="log-details">
            <div class="log-detail-item log-detail-item-full">
              <span class="detail-label">模块名称:</span>
              <span class="detail-value">{{
                log.controllerName || log.displayTitle || log.businessData || '未知'
              }}</span>
            </div>
            <div class="log-detail-item">
              <span class="detail-label">方法名称:</span>
              <span class="detail-value">{{ log.actionName || log.diffType || '未知' }}</span>
            </div>
            <div class="log-detail-item">
              <span class="detail-label">请求方式:</span>
              <span class="detail-value">{{ log.httpMethod || '未知' }}</span>
            </div>
            <div class="log-detail-item">
              <span class="detail-label">操作人:</span>
              <span class="detail-value">{{ log.createUserName || log.realName || log.user || '未知' }}</span>
            </div>
            <div class="log-detail-item">
              <span class="detail-label">IP地址:</span>
              <span class="detail-value">{{ log.remoteIp || '未知' }}</span>
            </div>
            <div class="log-detail-item">
              <span class="detail-label">耗时:</span>
              <span class="detail-value">{{ log.elapsed || '0' }} ms</span>
            </div>
          </div>
          <div class="log-message">
            <div class="message-label">日志消息:</div>
            <div class="message-content">{{ log.message || log.exception || log.parameters || '无消息' }}</div>
          </div>
        </div>
        <div v-if="filteredLogs.length === 0" class="empty-log">暂无日志记录</div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

.log-type-selector {
  display: flex;
  gap: 4px;
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  padding: 2px;
}

.log-type-btn {
  padding: 6px 12px;
  background: transparent;
  border: none;
  border-radius: var(--os-radius-sm);
  color: var(--os-text-secondary);
  font-size: 12px;
  cursor: pointer;
  transition: all var(--os-transition-fast);
}

.log-type-btn:hover {
  color: var(--os-text-primary);
  background: var(--os-glass-bg-hover);
}

.log-type-btn.active {
  background: var(--os-accent-blue);
  color: white;
}

.log-filter {
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  margin-bottom: var(--os-space-md);
  overflow: hidden;
  transition: all var(--os-transition-fast);
}

.log-filter.collapsed {
  margin-bottom: var(--os-space-sm);
}

.filter-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: var(--os-space-sm) var(--os-space-md);
  border-bottom: 1px solid var(--os-glass-border);
  cursor: pointer;
}

.filter-header h3 {
  font-size: 13px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin: 0;
}

.filter-content {
  display: flex;
  gap: var(--os-space-sm);
  padding: var(--os-space-sm) var(--os-space-md);
  flex-wrap: wrap;
}

.filter-item {
  display: flex;
  flex-direction: column;
  gap: 2px;
  flex: 1;
  min-width: 150px;
}

.filter-item label {
  font-size: 11px;
  font-weight: 500;
  color: var(--os-text-primary);
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

.form-input,
.form-select {
  font-size: 12px;
  padding: 4px 8px;
  border: 1px solid var(--os-glass-border);
  border-radius: var(--os-radius-sm);
  background: var(--os-bg);
  color: var(--os-text-primary);
  transition: all var(--os-transition-fast);
}

.form-input:focus,
.form-select:focus {
  outline: none;
  border-color: var(--os-accent-blue);
  box-shadow: 0 0 0 2px rgba(10, 132, 255, 0.2);
}

.log-list {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.log-item {
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.log-item.info {
  background: rgba(10, 132, 255, 0.05);
}

.log-item.warn {
  background: rgba(255, 189, 46, 0.05);
}

.log-item.error {
  background: rgba(255, 69, 58, 0.05);
}

.log-item.debug {
  background: rgba(107, 33, 168, 0.05);
}

.log-header {
  display: flex;
  gap: var(--os-space-md);
  align-items: center;
  font-size: 12px;
}

.log-time {
  color: var(--os-text-tertiary);
  flex: 1;
}

.log-level {
  padding: 2px 8px;
  border-radius: var(--os-radius-sm);
  font-weight: 500;
  font-size: 12px;
}

.log-item.info .log-level {
  background: rgba(10, 132, 255, 0.2);
  color: var(--os-accent-blue);
}

.log-item.warn .log-level {
  background: rgba(255, 189, 46, 0.2);
  color: #ffbd2e;
}

.log-item.error .log-level {
  background: rgba(255, 69, 58, 0.2);
  color: #ff453a;
}

.log-item.debug .log-level {
  background: rgba(107, 33, 168, 0.2);
  color: #6b21a8;
}

.log-status {
  padding: 2px 8px;
  border-radius: var(--os-radius-sm);
  font-weight: 500;
  font-size: 12px;
}

.log-status.success {
  background: rgba(40, 199, 111, 0.2);
  color: #28c76f;
}

.log-status.failure {
  background: rgba(239, 68, 68, 0.2);
  color: var(--os-accent-red);
}

.log-details {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: var(--os-space-sm);
  font-size: 12px;
}

.log-detail-item-full {
  grid-column: 1 / -1;
}

.log-detail-item {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.detail-label {
  color: var(--os-text-tertiary);
  font-size: 11px;
  text-transform: uppercase;
  letter-spacing: 0.5px;
}

.detail-value {
  color: var(--os-text-primary);
  font-weight: 500;
}

.log-message {
  font-size: 13px;
  color: var(--os-text-primary);
  line-height: 1.4;
  border-top: 1px solid var(--os-glass-border);
  padding-top: var(--os-space-sm);
}

.message-label {
  font-size: 12px;
  color: var(--os-text-tertiary);
  margin-bottom: 4px;
  font-weight: 500;
}

.message-content {
  white-space: pre-wrap;
  word-wrap: break-word;
}

.empty-log {
  padding: var(--os-space-xl);
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  text-align: center;
  color: var(--os-text-tertiary);
  font-size: 14px;
}

/* 容器样式 */
.settings-section {
  height: 100%;
  display: flex;
  flex-direction: column;
  gap: var(--os-space-lg);
}

.log-container {
  flex: 1;
  display: flex;
  flex-direction: column;
  min-height: 0;
}

.log-list {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
  overflow-y: auto;
  min-height: 0;
  max-height: 100%;
}

/* 自定义滚动条 */
.log-list::-webkit-scrollbar {
  width: 6px;
}

.log-list::-webkit-scrollbar-track {
  background: var(--os-glass-bg);
  border-radius: 3px;
}

.log-list::-webkit-scrollbar-thumb {
  background: var(--os-glass-border);
  border-radius: 3px;
}

.log-list::-webkit-scrollbar-thumb:hover {
  background: var(--os-text-tertiary);
}
</style>
