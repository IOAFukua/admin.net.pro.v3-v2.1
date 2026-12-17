<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import OsPagination from '/@/components/common/OsPagination.vue';
import { useOsToast } from '/@/composables/useOsToast';
import { SysConfigApi } from '/@/api-services/_system/apis/sys-config-api';
import { getAPI } from '/@/utils/axios-utils';
import { PageConfigInput, AddConfigInput, UpdateConfigInput, DeleteConfigInput } from '/@/api-services/_system/models';

const toast = useOsToast();
const sysConfigApi = getAPI(SysConfigApi);

const configs = ref<any[]>([]);
const loading = ref(false);
const searchKeyword = ref('');
const editVisible = ref(false);

const currentPage = ref(1);
const pageSize = ref(10);
const total = ref(0);

const totalPages = computed(() => {
  return Math.ceil(total.value / pageSize.value);
});

const editConfigForm = ref({
  id: 0,
  name: '',
  code: '',
  value: '',
  description: '',
  groupCode: '',
  orderNo: 100,
  status: 1,
  isSystem: false,
});

const loadConfigs = async () => {
  loading.value = true;
  try {
    const pageInput: PageConfigInput = {
      page: currentPage.value,
      pageSize: pageSize.value,
      where: {
        name: searchKeyword.value,
        code: searchKeyword.value,
      },
    };
    const response = await sysConfigApi.apiSysConfigPagePost(pageInput);
    // console.log('配置列表API响应:', response);
    if (response.data.code === 200) {
      configs.value = response.data.result?.items || [];
      total.value = response.data.result?.total || 0;
      // console.log('配置数据:', configs.value);
    } else {
      // console.error('API返回错误:', response.data.msg);
    }
  } catch (error) {
    // console.error('加载配置失败:', error);
  } finally {
    loading.value = false;
  }
};

const openAddDialog = () => {
  editConfigForm.value = {
    id: 0,
    name: '',
    code: '',
    value: '',
    description: '',
    groupCode: '',
    orderNo: 100,
    status: 1,
    isSystem: false,
  };
  editVisible.value = true;
};

const saveConfig = async () => {
  loading.value = true;
  try {
    let response;
    if (editConfigForm.value.id) {
      const updateInput: UpdateConfigInput = {
        id: editConfigForm.value.id,
        name: editConfigForm.value.name,
        code: editConfigForm.value.code,
        value: editConfigForm.value.value,
        description: editConfigForm.value.description,
        groupCode: editConfigForm.value.groupCode,
        orderNo: editConfigForm.value.orderNo,
        status: editConfigForm.value.status,
      };
      response = await sysConfigApi.apiSysConfigUpdatePost(updateInput);
    } else {
      const addInput: AddConfigInput = {
        name: editConfigForm.value.name,
        code: editConfigForm.value.code,
        value: editConfigForm.value.value,
        description: editConfigForm.value.description,
        groupCode: editConfigForm.value.groupCode,
        orderNo: editConfigForm.value.orderNo,
        status: editConfigForm.value.status,
      };
      response = await sysConfigApi.apiSysConfigAddPost(addInput);
    }
    console.log('保存配置API响应:', response);
    if (response.data.code === 200) {
      alert(editConfigForm.value.id ? '更新成功' : '添加成功');
      editVisible.value = false;
      loadConfigs();
    } else {
      alert(editConfigForm.value.id ? '更新失败' : '添加失败');
    }
  } catch (error) {
    console.error('保存配置失败:', error);
    alert(editConfigForm.value.id ? '更新失败' : '添加失败');
  } finally {
    loading.value = false;
  }
};

const deleteConfig = async (id: number) => {
  if (confirm('确定要删除这个配置吗？')) {
    loading.value = true;
    try {
      const deleteInput: DeleteConfigInput = { id };
      const response = await sysConfigApi.apiSysConfigDeletePost(deleteInput);
      console.log('删除配置API响应:', response);
      if (response.data.code === 200) {
        alert('删除成功');
        loadConfigs();
      } else {
        alert('删除失败');
      }
    } catch (error) {
      console.error('删除配置失败:', error);
      alert('删除失败');
    } finally {
      loading.value = false;
    }
  }
};

const editConfig = (config: any) => {
  editConfigForm.value = { ...config };
  editVisible.value = true;
};

const changePage = (page: number) => {
  if (page >= 1 && page <= totalPages.value) {
    currentPage.value = page;
    loadConfigs();
  }
};

onMounted(() => {
  loadConfigs();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>配置管理</h2>
        <p class="section-description">管理系统配置项</p>
      </div>
      <div class="header-actions">
        <div class="search-box">
          <input v-model="searchKeyword" type="text" class="search-input" placeholder="搜索配置名称或编码" />
        </div>
        <button class="btn-primary" @click="openAddDialog">
          <span>添加配置</span>
        </button>
      </div>
    </div>

    <div class="config-table" v-if="!editVisible">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!configs.length" class="empty">
        <p>暂无配置数据</p>
      </div>
      <div v-else class="table-wrapper">
        <table class="os-table fixed-header">
          <thead>
            <tr>
              <th>配置名称</th>
              <th>配置编码</th>
              <th>配置值</th>
              <th>状态</th>
              <th>操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="config in configs" :key="config.id">
              <td>{{ config.name }}</td>
              <td>{{ config.code }}</td>
              <td>{{ config.value }}</td>
              <td>
                <span :class="['status-badge', config.status === 1 ? 'active' : 'inactive']">
                  {{ config.status === 1 ? '启用' : '禁用' }}
                </span>
              </td>
              <td>
                <div class="table-actions">
                  <button class="btn-icon" @click="editConfig(config)">
                    <span>编辑</span>
                  </button>
                  <button class="btn-icon btn-danger" @click="deleteConfig(config.id)" :disabled="config.isSystem">
                    <span>删除</span>
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
        <!-- 分页 -->
        <OsPagination :total="total" :pageSize="pageSize" :currentPage="currentPage" @update:currentPage="changePage" />
      </div>
    </div>

    <!-- 编辑配置弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal modal-lg" @click.stop>
        <div class="modal-header">
          <h3>{{ editConfigForm.id ? '编辑配置' : '添加配置' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>配置名称</label>
            <input v-model="editConfigForm.name" class="form-input" placeholder="请输入配置名称" />
          </div>
          <div class="form-item">
            <label>配置编码</label>
            <input v-model="editConfigForm.code" class="form-input" placeholder="请输入配置编码" />
          </div>
          <div class="form-item">
            <label>配置值</label>
            <input v-model="editConfigForm.value" class="form-input" placeholder="请输入配置值" />
          </div>
          <div class="form-item">
            <label>描述</label>
            <input v-model="editConfigForm.description" class="form-input" placeholder="请输入配置描述" />
          </div>
          <div class="form-item">
            <label>分组编码</label>
            <input v-model="editConfigForm.groupCode" class="form-input" placeholder="请输入分组编码" />
          </div>
          <div class="form-item">
            <label>排序</label>
            <input type="number" v-model="editConfigForm.orderNo" class="form-input" placeholder="请输入排序号" />
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editConfigForm.status" class="form-select">
              <option value="1">启用</option>
              <option value="0">禁用</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="saveConfig">保存</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

.config-table {
  flex: 1;
  display: flex;
  flex-direction: column;
  min-height: 0;
}

.table-wrapper {
  flex: 1;
  display: flex;
  flex-direction: column;
  min-height: 0;
  height: 100%;
}

.table-wrapper table {
  flex: 1;
  min-height: 0;
}
</style>
