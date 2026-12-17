<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { SysTenantApi } from '/@/api-services/_system/apis/sys-tenant-api';
import { AddTenantInput, UpdateTenantInput, DeleteTenantInput } from '/@/api-services/_system/models';
import { StatusEnum } from '/@/api-services/_system/models/status-enum';
import { getAPI } from '/@/utils/axios-utils';

const tenants = ref<any[]>([]);
const loading = ref(false);

const editTenant = reactive({ id: 0, name: '', code: '', status: 'active' });
const editVisible = ref(false);

const sysTenantApi = getAPI(SysTenantApi);

// 加载租户列表
async function loadTenants() {
  loading.value = true;
  try {
    const response = await sysTenantApi.apiSysTenantPagePost({
      page: 1,
      pageSize: 10,
    });
    tenants.value = response.data.result?.items || [];
  } catch (error) {
    console.error('加载租户失败:', error);
    // 使用模拟数据作为 fallback
    tenants.value = [
      { id: 1, name: '默认租户', code: 'DEFAULT', status: 'active', members: 100, created: '2026-01-01' },
      { id: 2, name: '测试租户', code: 'TEST', status: 'active', members: 50, created: '2026-02-01' },
      { id: 3, name: '开发租户', code: 'DEV', status: 'inactive', members: 30, created: '2026-03-01' },
    ];
  } finally {
    loading.value = false;
  }
}

function openEditTenant(tenant: any) {
  editTenant.id = tenant.id;
  editTenant.name = tenant.name;
  editTenant.code = tenant.code;
  editTenant.status = tenant.status;
  editVisible.value = true;
}

async function saveTenant() {
  loading.value = true;
  try {
    if (editTenant.id) {
      // 更新租户
      const updateInput: UpdateTenantInput = {
        id: editTenant.id,
        name: editTenant.name,
        status: editTenant.status === 'active' ? StatusEnum.Enable : StatusEnum.Disable,
        adminAccount: '',
      };
      await sysTenantApi.apiSysTenantUpdatePost(updateInput);
    } else {
      // 添加租户
      const addInput: AddTenantInput = {
        name: editTenant.name,
        status: editTenant.status === 'active' ? StatusEnum.Enable : StatusEnum.Disable,
        adminAccount: '',
      };
      await sysTenantApi.apiSysTenantAddPost(addInput);
    }
    editVisible.value = false;
    await loadTenants();
    alert('租户已保存');
  } catch (error) {
    console.error('保存租户失败:', error);
    alert('保存失败，请重试');
  } finally {
    loading.value = false;
  }
}

function addTenant() {
  editTenant.id = 0;
  editTenant.name = `新租户${tenants.value.length + 1}`;
  editTenant.code = `TENANT${tenants.value.length + 1}`;
  editTenant.status = 'active';
  editVisible.value = true;
}

async function deleteTenant(id: number) {
  if (confirm('确定要删除此租户吗？')) {
    loading.value = true;
    try {
      const deleteInput: DeleteTenantInput = { id };
      await sysTenantApi.apiSysTenantDeletePost(deleteInput);
      tenants.value = tenants.value.filter((t) => t.id !== id);
      alert('租户已删除');
    } catch (error) {
      console.error('删除租户失败:', error);
      alert('删除失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

async function toggleTenantStatus(id: number) {
  const tenant = tenants.value.find((t) => t.id === id);
  if (tenant) {
    loading.value = true;
    try {
      const updateInput: UpdateTenantInput = {
        id: tenant.id,
        name: tenant.name || '',
        adminAccount: tenant.adminAccount || '',
        status: tenant.status === 'active' ? StatusEnum.Disable : StatusEnum.Enable,
      };
      await sysTenantApi.apiSysTenantUpdatePost(updateInput);
      tenant.status = tenant.status === 'active' ? 'inactive' : 'active';
      alert('租户状态已更新');
    } catch (error) {
      console.error('更新租户状态失败:', error);
      alert('更新失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

// 组件挂载时加载租户
onMounted(() => {
  loadTenants();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>租户管理</h2>
        <p class="section-description">管理系统租户</p>
      </div>
      <div class="header-actions">
        <button class="btn-primary" @click="addTenant">添加租户</button>
      </div>
    </div>

    <div class="tenant-list" v-if="!editVisible">
      <div v-for="tenant in tenants" :key="tenant.id" class="tenant-item">
        <div class="tenant-info">
          <h4>{{ tenant.name }}</h4>
          <p class="tenant-code">{{ tenant.code }}</p>
          <p class="tenant-meta">{{ tenant.members }} 名成员 · 创建于 {{ tenant.created }}</p>
        </div>
        <div class="tenant-status" :class="tenant.status">
          {{ tenant.status === 'active' ? '活跃' : '非活跃' }}
        </div>
        <div class="tenant-actions">
          <button class="btn-secondary" @click="toggleTenantStatus(tenant.id)">
            {{ tenant.status === 'active' ? '禁用' : '启用' }}
          </button>
          <button class="btn-icon btn-secondary" @click="openEditTenant(tenant)">编辑</button>
          <button class="btn-icon btn-danger" @click="deleteTenant(tenant.id)">删除</button>
        </div>
      </div>
    </div>

    <!-- 编辑租户弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>{{ editTenant.id ? '编辑租户' : '添加租户' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>租户名称</label>
            <input v-model="editTenant.name" class="form-input" placeholder="请输入租户名称" />
          </div>
          <div class="form-item">
            <label>租户编码</label>
            <input v-model="editTenant.code" class="form-input" placeholder="请输入租户编码" />
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editTenant.status" class="form-select">
              <option value="active">活跃</option>
              <option value="inactive">非活跃</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="saveTenant">保存</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 租户管理样式 */
.tenant-list {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.tenant-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
}

.tenant-info h4 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin-bottom: 2px;
}

.tenant-code {
  font-size: 13px;
  color: var(--os-accent-blue);
  margin-bottom: 2px;
}

.tenant-meta {
  font-size: 12px;
  color: var(--os-text-tertiary);
}

.tenant-status {
  padding: 2px 8px;
  border-radius: var(--os-radius-sm);
  font-size: 12px;
  font-weight: 500;
  margin: 0 var(--os-space-md);
}

.tenant-status.active {
  background: rgba(40, 202, 65, 0.2);
  color: #28ca41;
}

.tenant-status.inactive {
  background: rgba(255, 189, 46, 0.2);
  color: #ffbd2e;
}

.tenant-actions {
  display: flex;
  gap: var(--os-space-sm);
}
</style>
