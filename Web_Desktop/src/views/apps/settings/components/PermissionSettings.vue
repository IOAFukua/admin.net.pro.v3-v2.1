<script setup lang="ts">
import { ref, onMounted } from 'vue';
import OsPagination from '/@/components/common/OsPagination.vue';
import { useOsToast } from '/@/composables/useOsToast';
import { getAPI } from '/@/utils/axios-utils';
import { SysMenuApi } from '/@/api-services/_system/api';

const toast = useOsToast();
const menuApi = getAPI(SysMenuApi);

// 权限列表
const permissions = ref<any[]>([]);
const loading = ref(false);
const editVisible = ref(false);
const editPermission = ref<any>({});

// 搜索关键词
const searchKeyword = ref('');

// 分页信息
const currentPage = ref(1);
const pageSize = ref(10);
const total = ref(0);

// 加载权限列表
async function loadPermissions() {
  loading.value = true;
  try {
    const response = await menuApi.apiSysMenuListGet();
    permissions.value = response.data.result || [];
  } catch (error) {
    console.error('加载权限列表失败:', error);
  } finally {
    loading.value = false;
  }
}

// 打开添加权限弹窗
function addPermission() {
  editPermission.value = { id: null, name: '', code: '', description: '', status: 1 };
  editVisible.value = true;
}

// 打开编辑权限弹窗
function editPermissionInfo(permission: any) {
  editPermission.value = { ...permission };
  editVisible.value = true;
}

// 保存权限
async function savePermission() {
  if (!editPermission.value.name || !editPermission.value.code) {
    alert('权限名称和编码不能为空');
    return;
  }

  try {
    if (editPermission.value.id) {
      await menuApi.apiSysMenuUpdatePost(editPermission.value);
    } else {
      await menuApi.apiSysMenuAddPost(editPermission.value);
    }
    editVisible.value = false;
    loadPermissions();
  } catch (error) {
    console.error('保存权限失败:', error);
    alert('保存失败');
  }
}

// 删除权限
async function deletePermission(permissionId: number) {
  if (!confirm('确定要删除该权限吗？')) return;

  try {
    await menuApi.apiSysMenuDeletePost({ id: permissionId });
    loadPermissions();
  } catch (error) {
    console.error('删除权限失败:', error);
    alert('删除失败');
  }
}

// 分页变化
const handlePageChange = (page: number) => {
  currentPage.value = page;
  loadPermissions();
};

// 组件挂载时加载权限
onMounted(() => {
  loadPermissions();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>权限管理</h2>
        <p class="section-description">管理系统权限</p>
      </div>
      <div class="header-actions">
        <div class="search-box">
          <input type="text" class="search-input" placeholder="搜索权限名称或编码" />
        </div>
        <button class="btn-primary" @click="addPermission">添加权限</button>
      </div>
    </div>

    <!-- 权限列表 -->
    <div class="table-container" v-if="!editVisible">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!permissions.length" class="empty">
        <p>暂无权限数据</p>
      </div>
      <div v-else class="table-wrapper">
        <table class="os-table fixed-header">
          <thead>
            <tr>
              <th>权限名称</th>
              <th>权限编码</th>
              <th>权限地址</th>
              <th>状态</th>
              <th>操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="permission in permissions" :key="permission.id">
              <td>{{ permission.i18nName }}</td>
              <td>{{ permission.name }}</td>
              <td>{{ permission.path }}</td>
              <td>
                <span :class="['status-badge', permission.status === 1 ? 'active' : 'inactive']">
                  {{ permission.status === 1 ? '启用' : '禁用' }}
                </span>
              </td>
              <td>
                <div class="table-actions">
                  <button class="btn-icon" @click="editPermissionInfo(permission)">编辑</button>
                  <button class="btn-icon btn-danger" @click="deletePermission(permission.id)">删除</button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
        <!-- 分页 -->
        <OsPagination
          :total="total"
          :pageSize="pageSize"
          :currentPage="currentPage"
          @update:currentPage="handlePageChange"
        />
      </div>
    </div>

    <!-- 编辑权限弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal modal-lg" @click.stop>
        <div class="modal-header">
          <h3>{{ editPermission.id ? '编辑权限' : '添加权限' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>权限名称</label>
            <input v-model="editPermission.name" class="form-input" placeholder="请输入权限名称" />
          </div>
          <div class="form-item">
            <label>权限编码</label>
            <input v-model="editPermission.code" class="form-input" placeholder="请输入权限编码" />
          </div>
          <div class="form-item">
            <label>描述</label>
            <input v-model="editPermission.description" class="form-input" placeholder="请输入描述" />
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editPermission.status" class="form-select">
              <option :value="1">启用</option>
              <option :value="0">禁用</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="savePermission">确定</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
</style>
