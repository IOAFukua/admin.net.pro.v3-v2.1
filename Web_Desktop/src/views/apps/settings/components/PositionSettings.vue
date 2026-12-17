<script setup lang="ts">
import { ref, onMounted } from 'vue';
import OsPagination from '/@/components/common/OsPagination.vue';
import { useOsToast } from '/@/composables/useOsToast';
import { getAPI } from '/@/utils/axios-utils';
import { SysPosApi } from '/@/api-services/_system/api';

const toast = useOsToast();
const posApi = getAPI(SysPosApi);

// 搜索关键词
const searchKeyword = ref('');

// 职位列表
const positions = ref<any[]>([]);
const loading = ref(false);
const editVisible = ref(false);
const editPosition = ref<any>({});

// 分页信息
const currentPage = ref(1);
const pageSize = ref(10);
const total = ref(0);

// 加载职位列表
async function loadPositions() {
  loading.value = true;
  try {
    const response = await posApi.apiSysPosPagePost({
      page: currentPage.value,
      pageSize: pageSize.value,
      keyword: searchKeyword.value,
    });
    positions.value = response.data.result?.items || [];
    total.value = response.data.result?.total || 0;
    toast.success('职位列表加载成功');
  } catch (error) {
    console.error('加载职位列表失败:', error);
    toast.error('职位列表加载失败');
  } finally {
    loading.value = false;
  }
}

// 分页变化
const handlePageChange = (page: number) => {
  currentPage.value = page;
  loadPositions();
};

// 打开添加职位弹窗
function addPosition() {
  editPosition.value = { id: null, name: '', code: '', description: '', status: 1 };
  editVisible.value = true;
}

// 打开编辑职位弹窗
function editPositionInfo(position: any) {
  editPosition.value = { ...position };
  editVisible.value = true;
}

// 保存职位
async function savePosition() {
  if (!editPosition.value.name || !editPosition.value.code) {
    alert('职位名称和编码不能为空');
    return;
  }

  try {
    if (editPosition.value.id) {
      await posApi.apiSysPosUpdatePost(editPosition.value);
    } else {
      await posApi.apiSysPosAddPost(editPosition.value);
    }
    editVisible.value = false;
    loadPositions();
  } catch (error) {
    console.error('保存职位失败:', error);
    alert('保存失败');
  }
}

// 删除职位
async function deletePosition(positionId: number) {
  if (!confirm('确定要删除该职位吗？')) return;

  try {
    await posApi.apiSysPosDeletePost({ id: positionId });
    loadPositions();
  } catch (error) {
    console.error('删除职位失败:', error);
    alert('删除失败');
  }
}

// 组件挂载时加载职位
onMounted(() => {
  loadPositions();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>职位管理</h2>
        <p class="section-description">管理系统职位</p>
      </div>
      <div class="header-actions">
        <div class="search-box">
          <input
            v-model="searchKeyword"
            @keyup.enter="loadPositions"
            type="text"
            class="search-input"
            placeholder="搜索职位名称或编码"
          />
        </div>
        <button class="btn-primary" @click="addPosition">添加职位</button>
      </div>
    </div>

    <!-- 职位列表 -->
    <div class="table-container" v-if="!editVisible">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!positions.length" class="empty">
        <p>暂无职位数据</p>
      </div>
      <div v-else class="table-wrapper">
        <table class="os-table fixed-header">
          <thead>
            <tr>
              <th>职位名称</th>
              <th>职位编码</th>
              <th>描述</th>
              <th>状态</th>
              <th>操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="position in positions" :key="position.id">
              <td>{{ position.name }}</td>
              <td>{{ position.code }}</td>
              <td>{{ position.description || '-' }}</td>
              <td>
                <span :class="['status-badge', position.status === 1 ? 'active' : 'inactive']">
                  {{ position.status === 1 ? '启用' : '禁用' }}
                </span>
              </td>
              <td>
                <div class="table-actions">
                  <button class="btn-icon" @click="editPositionInfo(position)">编辑</button>
                  <button class="btn-icon btn-danger" @click="deletePosition(position.id)">删除</button>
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

    <!-- 编辑职位弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal modal-lg" @click.stop>
        <div class="modal-header">
          <h3>{{ editPosition.id ? '编辑职位' : '添加职位' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>职位名称</label>
            <input v-model="editPosition.name" class="form-input" placeholder="请输入职位名称" />
          </div>
          <div class="form-item">
            <label>职位编码</label>
            <input v-model="editPosition.code" class="form-input" placeholder="请输入职位编码" />
          </div>
          <div class="form-item">
            <label>描述</label>
            <input v-model="editPosition.description" class="form-input" placeholder="请输入描述" />
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editPosition.status" class="form-select">
              <option :value="1">启用</option>
              <option :value="0">禁用</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="savePosition">确定</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';
</style>
