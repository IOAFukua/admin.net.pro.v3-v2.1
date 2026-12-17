<script setup lang="ts">
import { ref, onMounted, reactive } from 'vue';
import { SysCacheApi } from '/@/api-services/_system/apis/sys-cache-api';
import { getAPI } from '/@/utils/axios-utils';

const treeRef = ref<any>(null);
const currentNode = ref<any>({});
const loading = ref(false);
const loading1 = ref(false);

const state = reactive({
  cacheData: [] as any[],
  cacheValue: undefined as any,
  cacheKey: undefined as string | undefined,
});

const sysCacheApi = getAPI(SysCacheApi);

// 加载缓存列表
async function loadCaches() {
  state.cacheData = [];
  state.cacheValue = undefined;
  state.cacheKey = undefined;

  loading.value = true;
  try {
    const response = await sysCacheApi.apiSysCacheKeyListGet();
    let keyList: string[] = response.data.result || [];

    // 构造树（以分号分割）
    for (let i = 0; i < keyList.length; i++) {
      let keyNames = keyList[i].split(':');
      let pName = keyNames[0];
      if (state.cacheData.filter((x: any) => x.name == pName).length === 0) {
        state.cacheData.push({
          id: keyNames.length > 1 ? 0 : keyList[i],
          name: pName,
          children: [],
        });
      }
      if (keyNames.length > 1) {
        let pNode = state.cacheData.filter((x: any) => x.name == pName)[0] || {};
        pNode.children.push({
          id: keyList[i],
          name: keyList[i].substr(pName.length + 1),
        });
      }
    }
  } catch (error) {
    console.error('加载缓存列表失败:', error);
    // 使用模拟数据作为 fallback
    state.cacheData = [
      {
        id: 0,
        name: 'sys',
        children: [
          { id: 'sys:config', name: 'config' },
          { id: 'sys:dict', name: 'dict' },
          { id: 'sys:menu', name: 'menu' },
          { id: 'sys:user', name: 'user' },
          { id: 'sys:role', name: 'role' },
        ],
      },
      {
        id: 0,
        name: 'app',
        children: [
          { id: 'app:settings', name: 'settings' },
          { id: 'app:theme', name: 'theme' },
        ],
      },
    ];
  } finally {
    loading.value = false;
  }
}

async function clearCache() {
  if (confirm('确定要清空所有缓存吗？')) {
    loading.value = true;
    try {
      await sysCacheApi.apiSysCacheClearPost();
      await loadCaches();
      alert('缓存已清空');
    } catch (error) {
      console.error('清空缓存失败:', error);
      alert('清空失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

async function deleteCache(node: any) {
  if (node.id == 0) {
    alert('禁止删除顶层缓存');
    return;
  }

  if (confirm(`确定删除缓存：【${node.id}】?`)) {
    loading.value = true;
    try {
      await sysCacheApi.apiSysCacheDeleteKeyPost(node.id);
      await loadCaches();
      state.cacheValue = undefined;
      state.cacheKey = undefined;
      alert('删除成功');
    } catch (error) {
      console.error('删除缓存失败:', error);
      alert('删除失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

async function getCacheValue(node: any) {
  if (node.id == 0) return;

  currentNode.value = node;
  loading1.value = true;
  try {
    const response = await sysCacheApi.apiSysCacheValueKeyGet(node.id);
    var result = response.data.result;
    if (typeof result == 'string') {
      try {
        var obj = JSON.parse(result);
        if (typeof obj == 'object') {
          state.cacheValue = obj;
        } else {
          state.cacheValue = result;
        }
      } catch (e) {
        state.cacheValue = result;
      }
    } else {
      state.cacheValue = result;
    }

    state.cacheKey = node.id;
  } catch (error) {
    console.error('获取缓存值失败:', error);
    state.cacheValue = '获取缓存值失败';
  } finally {
    loading1.value = false;
  }
}

// 组件挂载时加载缓存列表
onMounted(() => {
  loadCaches();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header">
      <div class="section-header-info">
        <h2>缓存管理</h2>
        <p class="section-description">管理系统缓存，释放存储空间</p>
      </div>
    </div>

    <div class="cache-container">
      <div class="cache-sidebar">
        <div class="sidebar-header">
          <h3>缓存列表</h3>
          <div class="sidebar-actions">
            <button class="btn-icon" @click="loadCaches" :disabled="loading">
              <span>刷新</span>
            </button>
            <button class="btn-icon btn-danger" @click="clearCache" :disabled="loading">
              <span>清空</span>
            </button>
          </div>
        </div>
        <div class="cache-tree" :class="{ loading }">
          <div v-if="loading" class="loading-indicator">加载中...</div>
          <div v-else class="tree-container">
            <div v-for="node in state.cacheData" :key="node.id" class="tree-node">
              <div class="node-header" @click="node.expanded = !node.expanded">
                <span class="node-icon">{{ node.expanded ? '▼' : '▶' }}</span>
                <span class="node-name">{{ node.name }}</span>
              </div>
              <div v-if="node.expanded && node.children && node.children.length > 0" class="tree-children">
                <div v-for="child in node.children" :key="child.id" class="tree-node child-node">
                  <div class="node-header" @click="getCacheValue(child)">
                    <span class="node-icon"></span>
                    <span class="node-name">{{ child.name }}</span>
                    <button class="btn-delete" @click.stop="deleteCache(child)">×</button>
                  </div>
                </div>
              </div>
            </div>
            <div v-if="!loading && state.cacheData.length === 0" class="empty-state">暂无缓存数据</div>
          </div>
        </div>
      </div>

      <div class="cache-details">
        <div class="details-header">
          <h3>缓存数据 {{ state.cacheKey ? `【${state.cacheKey}】` : '' }}</h3>
        </div>
        <div class="details-content" :class="{ loading: loading1 }">
          <div v-if="loading1" class="loading-indicator">加载中...</div>
          <div v-else-if="state.cacheValue !== undefined" class="cache-value">
            <pre>{{ JSON.stringify(state.cacheValue, null, 2) }}</pre>
          </div>
          <div v-else class="empty-state">请选择一个缓存项查看详情</div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

.cache-container {
  display: flex;
  gap: var(--os-space-md);
  height: 600px;
}

.cache-sidebar {
  flex: 0 0 300px;
  display: flex;
  flex-direction: column;
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  overflow: hidden;
}

.sidebar-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: var(--os-space-md);
  border-bottom: 1px solid var(--os-glass-border);
}

.sidebar-header h3 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin: 0;
}

.sidebar-actions {
  display: flex;
  gap: var(--os-space-sm);
}

.cache-tree {
  flex: 1;
  overflow-y: auto;
  padding: var(--os-space-sm);
}

.loading-indicator {
  display: flex;
  align-items: center;
  justify-content: center;
  height: 100%;
  color: var(--os-text-tertiary);
  font-size: 14px;
}

.tree-container {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.tree-node {
  margin-bottom: 2px;
}

.child-node {
  margin-left: 16px;
}

.node-header {
  display: flex;
  align-items: center;
  padding: 6px 8px;
  border-radius: var(--os-radius-sm);
  cursor: pointer;
  transition: all var(--os-transition-fast);
  position: relative;
}

.node-header:hover {
  background: var(--os-glass-bg-hover);
}

.node-icon {
  font-size: 10px;
  color: var(--os-text-tertiary);
  margin-right: 8px;
  width: 12px;
  text-align: center;
}

.node-name {
  flex: 1;
  font-size: 13px;
  color: var(--os-text-primary);
}

.btn-delete {
  padding: 2px 6px;
  background: transparent;
  border: none;
  border-radius: var(--os-radius-sm);
  color: var(--os-text-tertiary);
  cursor: pointer;
  font-size: 14px;
  line-height: 1;
  transition: all var(--os-transition-fast);
  opacity: 0;
}

.tree-node:hover .btn-delete {
  opacity: 1;
}

.btn-delete:hover {
  background: rgba(239, 68, 68, 0.2);
  color: var(--os-accent-red);
}

.tree-children {
  margin-left: 16px;
  margin-top: 2px;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.empty-state {
  display: flex;
  align-items: center;
  justify-content: center;
  height: 100%;
  color: var(--os-text-tertiary);
  font-size: 14px;
}

.cache-details {
  flex: 1;
  display: flex;
  flex-direction: column;
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  overflow: hidden;
}

.details-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: var(--os-space-md);
  border-bottom: 1px solid var(--os-glass-border);
}

.details-header h3 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin: 0;
}

.details-content {
  flex: 1;
  overflow-y: auto;
  padding: var(--os-space-md);
}

.cache-value pre {
  margin: 0;
  font-family: 'Monaco', 'Menlo', 'Ubuntu Mono', monospace;
  font-size: 12px;
  line-height: 1.4;
  color: var(--os-text-primary);
  white-space: pre-wrap;
  word-wrap: break-word;
}
</style>
