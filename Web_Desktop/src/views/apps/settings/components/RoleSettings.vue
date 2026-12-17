<script setup lang="ts">
import { ref, onMounted } from 'vue';
import OsPagination from '/@/components/common/OsPagination.vue';
import { useOsToast } from '/@/composables/useOsToast';
import { getAPI } from '/@/utils/axios-utils';
import { SysRoleApi } from '/@/api-services/_system/api';

const toast = useOsToast();
const roleApi = getAPI(SysRoleApi);

// 角色列表
const roles = ref<any[]>([]);
const loading = ref(false);
const editVisible = ref(false);
const editRole = ref<any>({});

// 搜索关键词
const searchKeyword = ref('');

// 分页信息
const currentPage = ref(1);
const pageSize = ref(10);
const total = ref(0);

// 加载角色列表
async function loadRoles() {
  loading.value = true;
  try {
    const response = await roleApi.apiSysRolePagePost({
      page: currentPage.value,
      pageSize: pageSize.value,
      keyword: searchKeyword.value,
    });
    roles.value = response.data.result?.items || [];
    total.value = response.data.result?.total || 0;
    toast.success('角色列表加载成功');
  } catch (error) {
    toast.error('角色列表加载失败');
  } finally {
    loading.value = false;
  }
}

// 打开添加角色弹窗
function addRole() {
  editRole.value = { id: null, name: '', code: '', description: '', status: 1 };
  editVisible.value = true;
}

// 打开编辑角色弹窗
function editRoleInfo(role: any) {
  editRole.value = { ...role };
  editVisible.value = true;
}

// 保存角色
async function saveRole() {
  if (!editRole.value.name || !editRole.value.code) {
    alert('角色名称和编码不能为空');
    return;
  }

  try {
    if (editRole.value.id) {
      await roleApi.apiSysRoleUpdatePost(editRole.value);
    } else {
      await roleApi.apiSysRoleAddPost(editRole.value);
    }
    editVisible.value = false;
    loadRoles();
  } catch (error) {
    console.error('保存角色失败:', error);
    alert('保存失败');
  }
}

// 删除角色
async function deleteRole(roleId: number) {
  if (!confirm('确定要删除该角色吗？')) return;

  try {
    await roleApi.apiSysRoleDeletePost({ id: roleId });
    loadRoles();
  } catch (error) {
    console.error('删除角色失败:', error);
    alert('删除失败');
  }
}

// 分页变化
const handlePageChange = (page: number) => {
  currentPage.value = page;
  loadRoles();
};

// 组件挂载时加载角色
onMounted(() => {
  loadRoles();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>角色管理</h2>
        <p class="section-description">管理系统角色</p>
      </div>
      <div class="header-actions">
        <div class="search-box">
          <input
            v-model="searchKeyword"
            @keyup.enter="loadRoles"
            type="text"
            class="search-input"
            placeholder="搜索角色名称或编码"
          />
        </div>
        <button class="btn-primary" @click="addRole">添加角色</button>
      </div>
    </div>

    <!-- 角色列表 -->
    <div class="table-container" v-if="!editVisible">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!roles.length" class="empty">
        <p>暂无角色数据</p>
      </div>
      <div v-else class="table-wrapper">
        <table class="os-table fixed-header">
          <thead>
            <tr>
              <th>角色名称</th>
              <th>角色编码</th>
              <th>角色类型</th>
              <th>状态</th>
              <th>操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="role in roles" :key="role.id">
              <td>{{ role.name }}</td>
              <td>{{ role.code }}</td>
              <td>{{ role.sysFlag === 1 ? '系统角色' : '自定义角色' }}</td>
              <td>
                <span :class="['status-badge', role.status === 1 ? 'active' : 'inactive']">
                  {{ role.status === 1 ? '启用' : '禁用' }}
                </span>
              </td>
              <td>
                <div class="table-actions">
                  <button class="btn-icon" @click="editRoleInfo(role)">编辑</button>
                  <button class="btn-icon btn-danger" @click="deleteRole(role.id)">删除</button>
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

    <!-- 编辑角色弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal modal-lg" @click.stop>
        <div class="modal-header">
          <h3>{{ editRole.id ? '编辑角色' : '添加角色' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>角色名称</label>
            <input v-model="editRole.name" class="form-input" placeholder="请输入角色名称" />
          </div>
          <div class="form-item">
            <label>角色编码</label>
            <input v-model="editRole.code" class="form-input" placeholder="请输入角色编码" />
          </div>
          <div class="form-item">
            <label>描述</label>
            <input v-model="editRole.description" class="form-input" placeholder="请输入描述" />
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editRole.status" class="form-select">
              <option :value="1">启用</option>
              <option :value="0">禁用</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="saveRole">确定</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
</style>
