<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { SysPluginApi } from '/@/api-services/_system/apis/sys-plugin-api';
import { AddPluginInput, UpdatePluginInput, DeletePluginInput } from '/@/api-services/_system/models';
import { StatusEnum } from '/@/api-services/_system/models/status-enum';
import { getAPI } from '/@/utils/axios-utils';

const plugins = ref<any[]>([]);
const loading = ref(false);

const editPlugin = reactive({ id: 0, name: '', version: '', description: '', status: 'enabled' });
const editVisible = ref(false);

const sysPluginApi = getAPI(SysPluginApi);

// 加载插件列表
async function loadPlugins() {
  loading.value = true;
  try {
    const response = await sysPluginApi.apiSysPluginPagePost({
      page: 1,
      pageSize: 10,
    });
    plugins.value = response.data.result?.items || [];
  } catch (error) {
    console.error('加载插件失败:', error);
    // 使用模拟数据作为 fallback
    plugins.value = [
      { id: 1, name: '数据可视化', version: '1.0.0', status: 'enabled', description: '提供数据可视化功能' },
      { id: 2, name: '文件管理', version: '1.2.0', status: 'enabled', description: '增强文件管理能力' },
      { id: 3, name: '用户认证', version: '2.0.0', status: 'disabled', description: '提供多种认证方式' },
      { id: 4, name: '邮件通知', version: '1.1.0', status: 'enabled', description: '发送系统邮件通知' },
    ];
  } finally {
    loading.value = false;
  }
}

function openEditPlugin(plugin: any) {
  editPlugin.id = plugin.id;
  editPlugin.name = plugin.name;
  editPlugin.version = plugin.version;
  editPlugin.description = plugin.description;
  editPlugin.status = plugin.status;
  editVisible.value = true;
}

async function savePlugin() {
  loading.value = true;
  try {
    if (editPlugin.id) {
      // 更新插件
      const updateInput: UpdatePluginInput = {
        id: editPlugin.id,
        name: editPlugin.name,
        csharpCode: '',
        remark: editPlugin.description,
        status: editPlugin.status === 'enabled' ? StatusEnum.Enable : StatusEnum.Disable,
      };
      await sysPluginApi.apiSysPluginUpdatePost(updateInput);
    } else {
      // 添加插件
      const addInput: AddPluginInput = {
        name: editPlugin.name,
        csharpCode: '',
        remark: editPlugin.description,
        status: StatusEnum.Enable,
      };
      await sysPluginApi.apiSysPluginAddPost(addInput);
    }
    editVisible.value = false;
    await loadPlugins();
    alert('插件已保存');
  } catch (error) {
    console.error('保存插件失败:', error);
    alert('保存失败，请重试');
  } finally {
    loading.value = false;
  }
}

function addPlugin() {
  editPlugin.id = 0;
  editPlugin.name = `新插件${plugins.value.length + 1}`;
  editPlugin.version = '1.0.0';
  editPlugin.description = '';
  editPlugin.status = 'enabled';
  editVisible.value = true;
}

async function deletePlugin(id: number) {
  if (confirm('确定要删除此插件吗？')) {
    loading.value = true;
    try {
      const deleteInput: DeletePluginInput = { id };
      await sysPluginApi.apiSysPluginDeletePost(deleteInput);
      plugins.value = plugins.value.filter((p) => p.id !== id);
      alert('插件已删除');
    } catch (error) {
      console.error('删除插件失败:', error);
      alert('删除失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

async function togglePluginStatus(id: number) {
  const plugin = plugins.value.find((p) => p.id === id);
  if (plugin) {
    loading.value = true;
    try {
      const updateInput: UpdatePluginInput = {
        id,
        name: plugin.name || '',
        csharpCode: plugin.csharpCode || '',
        status: plugin.status === 'enabled' ? StatusEnum.Disable : StatusEnum.Enable,
      };
      await sysPluginApi.apiSysPluginUpdatePost(updateInput);
      plugin.status = plugin.status === 'enabled' ? 'disabled' : 'enabled';
      alert('插件状态已更新');
    } catch (error) {
      console.error('更新插件状态失败:', error);
      alert('更新失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

async function installPlugin() {
  // 这里可以打开文件选择对话框或提供插件安装界面
  alert('插件安装功能开发中');
}

// 组件挂载时加载插件
onMounted(() => {
  loadPlugins();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>插件管理</h2>
        <p class="section-description">管理系统插件</p>
      </div>
      <div class="header-actions">
        <button class="btn-secondary" @click="installPlugin">安装插件</button>
        <button class="btn-primary" @click="addPlugin">添加插件</button>
      </div>
    </div>

    <div class="plugin-list" v-if="!editVisible">
      <div v-for="plugin in plugins" :key="plugin.id" class="plugin-item">
        <div class="plugin-info">
          <h4>{{ plugin.name }}</h4>
          <p class="plugin-version">版本: {{ plugin.version }}</p>
          <p class="plugin-description">{{ plugin.description }}</p>
        </div>
        <div class="plugin-status" :class="plugin.status">
          {{ plugin.status === 'enabled' ? '已启用' : '已禁用' }}
        </div>
        <div class="plugin-actions">
          <button class="btn-secondary" @click="togglePluginStatus(plugin.id)">
            {{ plugin.status === 'enabled' ? '禁用' : '启用' }}
          </button>
          <button class="btn-icon btn-secondary" @click="openEditPlugin(plugin)">编辑</button>
          <button class="btn-icon btn-danger" @click="deletePlugin(plugin.id)">删除</button>
        </div>
      </div>
    </div>

    <!-- 编辑插件弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>{{ editPlugin.id ? '编辑插件' : '添加插件' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>插件名称</label>
            <input v-model="editPlugin.name" class="form-input" placeholder="请输入插件名称" />
          </div>
          <div class="form-item">
            <label>版本</label>
            <input v-model="editPlugin.version" class="form-input" placeholder="请输入版本号" />
          </div>
          <div class="form-item">
            <label>描述</label>
            <textarea v-model="editPlugin.description" class="form-textarea" placeholder="请输入插件描述"></textarea>
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editPlugin.status" class="form-select">
              <option value="enabled">已启用</option>
              <option value="disabled">已禁用</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="savePlugin">保存</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 插件管理样式 */
.header-actions {
  display: flex;
  gap: var(--os-space-sm);
  margin-top: var(--os-space-sm);
}

.plugin-list {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.plugin-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
}

.plugin-info h4 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin-bottom: 2px;
}

.plugin-version {
  font-size: 13px;
  color: var(--os-accent-blue);
  margin-bottom: 2px;
}

.plugin-description {
  font-size: 12px;
  color: var(--os-text-tertiary);
  max-width: 400px;
}

.plugin-status {
  padding: 2px 8px;
  border-radius: var(--os-radius-sm);
  font-size: 12px;
  font-weight: 500;
  margin: 0 var(--os-space-md);
}

.plugin-status.enabled {
  background: rgba(40, 202, 65, 0.2);
  color: #28ca41;
}

.plugin-status.disabled {
  background: rgba(255, 189, 46, 0.2);
  color: #ffbd2e;
}

.plugin-actions {
  display: flex;
  gap: var(--os-space-sm);
}

.form-textarea {
  resize: vertical;
  min-height: 80px;
}
</style>
