<script setup lang="ts">
import { ref, onMounted, reactive } from 'vue';
import { SysOrgApi } from '/@/api-services/_system/apis/sys-org-api';
import { getAPI } from '/@/utils/axios-utils';
import { AddOrgInput, UpdateOrgInput, DeleteOrgInput } from '/@/api-services/_system/models';

const organizations = ref<any[]>([]);
const loading = ref(false);
const editVisible = ref(false);

const currentNode = ref<any>(null);

const editForm = reactive({
  id: 0,
  name: '',
  code: '',
  parentId: 0,
  description: '',
  orderNo: 100,
  status: 1,
});

const sysOrgApi = getAPI(SysOrgApi);

const loadOrganizations = async () => {
  loading.value = true;
  try {
    const response = await sysOrgApi.apiSysOrgUserChildTreeLevelGet(10);
    // console.log('组织列表API响应:', response);
    if (response.data.code === 200) {
      organizations.value = response.data.result || [];
      // console.log('组织数据:', organizations.value);
    } else {
      // console.error('API返回错误:', response.data.msg);
    }
  } catch (error) {
    // console.error('加载组织列表失败:', error);
  } finally {
    loading.value = false;
  }
};

const openAddDialog = (parentId: number = 0) => {
  editForm.id = 0;
  editForm.name = '';
  editForm.code = '';
  editForm.parentId = parentId;
  editForm.description = '';
  editForm.orderNo = 100;
  editForm.status = 1;
  editVisible.value = true;
};

const openEditDialog = (org: any) => {
  editForm.id = org.id;
  editForm.name = org.name;
  editForm.code = org.code;
  editForm.parentId = org.parentId || 0;
  editForm.description = org.description || '';
  editForm.orderNo = org.orderNo || 100;
  editForm.status = org.status || 1;
  editVisible.value = true;
};

const saveOrganization = async () => {
  loading.value = true;
  try {
    let response;
    if (editForm.id) {
      const updateInput: UpdateOrgInput = {
        id: editForm.id,
        name: editForm.name,
        code: editForm.code,
        parentId: editForm.parentId,
        description: editForm.description,
        orderNo: editForm.orderNo,
        status: editForm.status,
      };
      response = await sysOrgApi.apiSysOrgUpdatePost(updateInput);
    } else {
      const addInput: AddOrgInput = {
        name: editForm.name,
        code: editForm.code,
        parentId: editForm.parentId,
        description: editForm.description,
        orderNo: editForm.orderNo,
        status: editForm.status,
      };
      response = await sysOrgApi.apiSysOrgAddPost(addInput);
    }
    console.log('保存组织API响应:', response);
    if (response.data.code === 200) {
      alert(editForm.id ? '更新成功' : '添加成功');
      editVisible.value = false;
      loadOrganizations();
    } else {
      alert(editForm.id ? '更新失败' : '添加失败');
    }
  } catch (error) {
    console.error('保存组织失败:', error);
    alert(editForm.id ? '更新失败' : '添加失败');
  } finally {
    loading.value = false;
  }
};

const deleteOrganization = async (id: number) => {
  if (confirm('确定要删除这个组织吗？')) {
    loading.value = true;
    try {
      const deleteInput: DeleteOrgInput = { id };
      const response = await sysOrgApi.apiSysOrgDeletePost(deleteInput);
      console.log('删除组织API响应:', response);
      if (response.data.code === 200) {
        alert('删除成功');
        loadOrganizations();
      } else {
        alert('删除失败');
      }
    } catch (error) {
      console.error('删除组织失败:', error);
      alert('删除失败');
    } finally {
      loading.value = false;
    }
  }
};

const toggleExpand = (node: any) => {
  node.expanded = !node.expanded;
};

onMounted(() => {
  loadOrganizations();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>组织管理</h2>
        <p class="section-description">管理系统组织架构</p>
      </div>
      <div class="header-actions">
        <div class="search-box">
          <input type="text" class="search-input" placeholder="搜索组织名称或编码" />
        </div>
        <button class="btn-primary" @click="openAddDialog">
          <span>添加组织</span>
        </button>
      </div>
    </div>

    <div class="organization-tree" v-if="!editVisible">
      <div v-if="loading" class="loading">
        <div class="loading-indicator">加载中...</div>
      </div>
      <div v-else-if="!organizations.length" class="empty">
        <p>暂无组织数据</p>
      </div>
      <div v-else class="tree-container">
        <div v-for="org in organizations" :key="org.id" class="tree-node">
          <div class="node-header" @click="toggleExpand(org)">
            <span class="node-icon">{{ org.expanded ? '▼' : '▶' }}</span>
            <span class="node-name">{{ org.name }}</span>
            <div class="node-actions">
              <button class="btn-icon" @click.stop="openAddDialog(org.id)">
                <span>添加子组织</span>
              </button>
              <button class="btn-icon" @click.stop="openEditDialog(org)">
                <span>编辑</span>
              </button>
              <button class="btn-icon btn-danger" @click.stop="deleteOrganization(org.id)">
                <span>删除</span>
              </button>
            </div>
          </div>
          <div v-if="org.expanded && org.children && org.children.length > 0" class="tree-children">
            <div v-for="child in org.children" :key="child.id" class="tree-node child-node">
              <div class="node-header" @click="toggleExpand(child)">
                <span class="node-icon">{{ child.expanded ? '▼' : '▶' }}</span>
                <span class="node-name">{{ child.name }}</span>
                <div class="node-actions">
                  <button class="btn-icon" @click.stop="openAddDialog(child.id)">
                    <span>添加子组织</span>
                  </button>
                  <button class="btn-icon" @click.stop="openEditDialog(child)">
                    <span>编辑</span>
                  </button>
                  <button class="btn-icon btn-danger" @click.stop="deleteOrganization(child.id)">
                    <span>删除</span>
                  </button>
                </div>
              </div>
              <!-- 递归显示子组织 -->
              <div v-if="child.expanded && child.children && child.children.length > 0" class="tree-children">
                <!-- 这里可以添加更深层次的子组织 -->
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- 编辑组织弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal modal-lg" @click.stop>
        <div class="modal-header">
          <h3>{{ editForm.id ? '编辑组织' : '添加组织' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>组织名称</label>
            <input v-model="editForm.name" class="form-input" placeholder="请输入组织名称" />
          </div>
          <div class="form-item">
            <label>组织编码</label>
            <input v-model="editForm.code" class="form-input" placeholder="请输入组织编码" />
          </div>
          <div class="form-item">
            <label>上级组织</label>
            <select v-model="editForm.parentId" class="form-select">
              <option value="0">无上级组织</option>
              <!-- 这里可以添加组织下拉列表 -->
            </select>
          </div>
          <div class="form-item">
            <label>描述</label>
            <input v-model="editForm.description" class="form-input" placeholder="请输入组织描述" />
          </div>
          <div class="form-item">
            <label>排序</label>
            <input type="number" v-model="editForm.orderNo" class="form-input" placeholder="请输入排序号" />
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editForm.status" class="form-select">
              <option value="1">启用</option>
              <option value="0">禁用</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="saveOrganization">保存</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 组织树样式 */
.organization-tree {
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
  padding: var(--os-space-md);
}

.tree-node {
  margin-bottom: 2px;
}

.child-node {
  margin-left: 20px;
}

.node-header {
  display: flex;
  align-items: center;
  padding: 10px 12px;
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
  margin-right: 10px;
  width: 12px;
  text-align: center;
}

.node-name {
  flex: 1;
  font-size: 14px;
  color: var(--os-text-primary);
}

.node-actions {
  display: flex;
  align-items: center;
  gap: 6px;
  opacity: 0;
  transition: opacity var(--os-transition-fast);
}

.tree-node:hover .node-actions {
  opacity: 1;
}

.tree-children {
  margin-left: 20px;
  margin-top: 2px;
  display: flex;
  flex-direction: column;
  gap: 2px;
}
</style>
