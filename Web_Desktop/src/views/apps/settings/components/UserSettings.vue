<script setup lang="ts">
import { ref, onMounted } from 'vue';
import OsPagination from '/@/components/common/OsPagination.vue';
import { useOsToast } from '/@/composables/useOsToast';
import { getAPI } from '/@/utils/axios-utils';
import { SysUserApi } from '/@/api-services/_system/api';

const toast = useOsToast();
const userApi = getAPI(SysUserApi);

// 用户列表
const users = ref<any[]>([]);
const loading = ref(false);
const editVisible = ref(false);
const editUser = ref<any>({});

// 搜索关键词
const searchKeyword = ref('');

// 分页信息
const currentPage = ref(1);
const pageSize = ref(10);
const total = ref(0);

// 加载用户列表
async function loadUsers() {
  loading.value = true;
  try {
    const response = await userApi.apiSysUserPagePost({
      page: currentPage.value,
      pageSize: pageSize.value,
      keyword: searchKeyword.value,
    });
    users.value = response.data.result?.items || [];
    total.value = response.data.result?.total || 0;
    toast.success('用户列表加载成功');
  } catch (error) {
    toast.error('用户列表加载失败');
  } finally {
    loading.value = false;
  }
}

// 打开添加用户弹窗
function addUser() {
  editUser.value = { id: null, account: '', name: '', email: '', phone: '', status: 1 };
  editVisible.value = true;
}

// 打开编辑用户弹窗
function editUserInfo(user: any) {
  editUser.value = { ...user };
  editVisible.value = true;
}

// 保存用户
async function saveUser() {
  if (!editUser.value.account || !editUser.value.name) {
    alert('账号和名称不能为空');
    return;
  }

  try {
    if (editUser.value.id) {
      await userApi.apiSysUserUpdatePost(editUser.value);
    } else {
      await userApi.apiSysUserAddPost(editUser.value);
    }
    editVisible.value = false;
    loadUsers();
  } catch (error) {
    console.error('保存用户失败:', error);
    alert('保存失败');
  }
}

// 删除用户
async function deleteUser(userId: number) {
  if (!confirm('确定要删除该用户吗？')) return;

  try {
    await userApi.apiSysUserDeletePost({ id: userId });
    loadUsers();
  } catch (error) {
    console.error('删除用户失败:', error);
    alert('删除失败');
  }
}

// 分页变化
const handlePageChange = (page: number) => {
  currentPage.value = page;
  loadUsers();
};

// 组件挂载时加载用户
onMounted(() => {
  loadUsers();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>账号管理</h2>
        <p class="section-description">管理系统用户账号</p>
      </div>
      <div class="header-actions">
        <div class="search-box">
          <input
            v-model="searchKeyword"
            @keyup.enter="loadUsers"
            type="text"
            class="search-input"
            placeholder="搜索用户账号或姓名"
          />
        </div>
        <button class="btn-primary" @click="addUser">添加用户</button>
      </div>
    </div>

    <!-- 用户列表 -->
    <div class="table-container" v-if="!editVisible">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!users.length" class="empty">
        <p>暂无用户数据</p>
      </div>
      <div v-else class="table-wrapper">
        <table class="os-table fixed-header">
          <thead>
            <tr>
              <th>账号</th>
              <th>姓名</th>
              <th>邮箱</th>
              <th>状态</th>
              <th>操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="user in users" :key="user.id">
              <td>{{ user.account }}</td>
              <td>{{ user.name }}</td>
              <td>{{ user.email || '-' }}</td>
              <td>
                <span :class="['status-badge', user.status === 1 ? 'active' : 'inactive']">
                  {{ user.status === 1 ? '启用' : '禁用' }}
                </span>
              </td>
              <td>
                <div class="table-actions">
                  <button class="btn-icon" @click="editUserInfo(user)">编辑</button>
                  <button class="btn-icon btn-danger" @click="deleteUser(user.id)">删除</button>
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

    <!-- 编辑用户弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal modal-lg" @click.stop>
        <div class="modal-header">
          <h3>{{ editUser.id ? '编辑用户' : '添加用户' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>账号</label>
            <input v-model="editUser.account" class="form-input" placeholder="请输入账号" />
          </div>
          <div class="form-item">
            <label>姓名</label>
            <input v-model="editUser.name" class="form-input" placeholder="请输入姓名" />
          </div>
          <div class="form-item">
            <label>邮箱</label>
            <input v-model="editUser.email" class="form-input" placeholder="请输入邮箱" />
          </div>
          <div class="form-item">
            <label>手机号</label>
            <input v-model="editUser.phone" class="form-input" placeholder="请输入手机号" />
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editUser.status" class="form-select">
              <option :value="1">启用</option>
              <option :value="0">禁用</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="saveUser">确定</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
</style>
