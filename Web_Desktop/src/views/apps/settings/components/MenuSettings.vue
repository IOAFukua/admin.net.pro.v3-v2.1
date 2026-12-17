<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { SysMenuApi } from '/@/api-services/_system/apis/sys-menu-api';
import { AddMenuInput, UpdateMenuInput, DeleteMenuInput } from '/@/api-services/_system/models';
import { getAPI } from '/@/utils/axios-utils';

const menus = ref<any[]>([]);
const loading = ref(false);

const editMenu = reactive({ id: 0, name: '', icon: '', path: '', children: [] });
const editVisible = ref(false);

const sysMenuApi = getAPI(SysMenuApi);

// 加载菜单列表
async function loadMenus() {
  loading.value = true;
  try {
    const response = await sysMenuApi.apiSysMenuListGet();
    menus.value = response.data.result || [];
  } catch (error) {
    console.error('加载菜单失败:', error);
    // 使用模拟数据作为 fallback
    menus.value = [
      {
        id: 1,
        name: '系统管理',
        icon: 'settings',
        path: '/system',
        children: [
          { id: 2, name: '用户管理', icon: 'users', path: '/system/users' },
          { id: 3, name: '角色管理', icon: 'user-tag', path: '/system/roles' },
          { id: 4, name: '权限管理', icon: 'shield', path: '/system/permissions' },
        ],
      },
      {
        id: 5,
        name: '应用管理',
        icon: 'apps',
        path: '/apps',
        children: [
          { id: 6, name: '应用列表', icon: 'list', path: '/apps/list' },
          { id: 7, name: '应用分类', icon: 'layers', path: '/apps/categories' },
        ],
      },
      {
        id: 8,
        name: '数据分析',
        icon: 'bar-chart',
        path: '/analytics',
        children: [
          { id: 9, name: '用户分析', icon: 'user-chart', path: '/analytics/users' },
          { id: 10, name: '应用分析', icon: 'app-chart', path: '/analytics/apps' },
        ],
      },
    ];
  } finally {
    loading.value = false;
  }
}

function openEditMenu(menu: any) {
  editMenu.id = menu.id;
  editMenu.name = menu.name;
  editMenu.icon = menu.icon;
  editMenu.path = menu.path;
  editMenu.children = menu.children ? [...menu.children] : [];
  editVisible.value = true;
}

async function saveMenu() {
  loading.value = true;
  try {
    if (editMenu.id) {
      // 更新菜单
      const updateInput: UpdateMenuInput = {
        id: editMenu.id,
        name: editMenu.name,
        icon: editMenu.icon,
        path: editMenu.path,
      };
      await sysMenuApi.apiSysMenuUpdatePost(updateInput);
    } else {
      // 添加菜单
      const addInput: AddMenuInput = {
        name: editMenu.name,
        icon: editMenu.icon,
        path: editMenu.path,
      };
      const response = await sysMenuApi.apiSysMenuAddPost(addInput);
      editMenu.id = response.data.result.id;
    }

    // 保存子菜单
    for (const item of editMenu.children) {
      if (item.id) {
        // 更新子菜单
        const updateInput: UpdateMenuInput = {
          id: item.id,
          name: item.name,
          icon: item.icon,
          path: item.path,
          parentId: editMenu.id,
        };
        await sysMenuApi.apiSysMenuUpdatePost(updateInput);
      } else {
        // 添加子菜单
        const addInput: AddMenuInput = {
          name: item.name,
          icon: item.icon,
          path: item.path,
          parentId: editMenu.id,
        };
        await sysMenuApi.apiSysMenuAddPost(addInput);
      }
    }

    editVisible.value = false;
    await loadMenus();
    alert('菜单已保存');
  } catch (error) {
    console.error('保存菜单失败:', error);
    alert('保存失败，请重试');
  } finally {
    loading.value = false;
  }
}

function addMenu() {
  editMenu.id = 0;
  editMenu.name = `新菜单${menus.value.length + 1}`;
  editMenu.icon = 'menu';
  editMenu.path = `/menu${menus.value.length + 1}`;
  editMenu.children = [];
  editVisible.value = true;
}

async function deleteMenu(id: number) {
  if (confirm('确定要删除此菜单吗？')) {
    loading.value = true;
    try {
      const deleteInput: DeleteMenuInput = { id };
      await sysMenuApi.apiSysMenuDeletePost(deleteInput);
      await loadMenus();
      alert('菜单已删除');
    } catch (error) {
      console.error('删除菜单失败:', error);
      alert('删除失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

function addMenuItem() {
  editMenu.children.push({
    id: 0,
    name: `子菜单${editMenu.children.length + 1}`,
    icon: 'menu',
    path: `${editMenu.path}/item${editMenu.children.length + 1}`,
  });
}

function deleteMenuItem(index: number) {
  const item = editMenu.children[index];
  if (item.id) {
    // 删除已有子菜单
    const deleteInput: DeleteMenuInput = { id: item.id };
    sysMenuApi.apiSysMenuDeletePost(deleteInput).catch((error) => {
      console.error('删除子菜单失败:', error);
    });
  }
  editMenu.children.splice(index, 1);
}

// 组件挂载时加载菜单
onMounted(() => {
  loadMenus();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>菜单管理</h2>
        <p class="section-description">管理系统菜单结构</p>
      </div>
      <div class="header-actions">
        <button class="btn-primary" @click="addMenu">添加菜单</button>
      </div>
    </div>

    <div class="menu-list" v-if="!editVisible">
      <div v-for="menu in menus" :key="menu.id" class="menu-item">
        <div class="menu-info">
          <h4>{{ menu.i18nName }}</h4>
          <p class="menu-path">{{ menu.path }}</p>
          <p class="menu-children" v-if="menu.children && menu.children.length > 0">
            {{ menu.children.length }} 个子菜单
          </p>
        </div>
        <div class="menu-actions">
          <button class="btn-icon btn-secondary" @click="openEditMenu(menu)">编辑</button>
          <button class="btn-icon btn-danger" @click="deleteMenu(menu.id)">删除</button>
        </div>
      </div>
    </div>

    <!-- 编辑菜单弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal modal-lg" @click.stop>
        <div class="modal-header">
          <h3>{{ editMenu.id ? '编辑菜单' : '添加菜单' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>菜单名称</label>
            <input v-model="editMenu.name" class="form-input" placeholder="请输入菜单名称" />
          </div>
          <div class="form-item">
            <label>菜单图标</label>
            <input v-model="editMenu.icon" class="form-input" placeholder="请输入图标名称" />
          </div>
          <div class="form-item">
            <label>菜单路径</label>
            <input v-model="editMenu.path" class="form-input" placeholder="请输入菜单路径" />
          </div>
          <div class="form-item">
            <label>子菜单</label>
            <div class="menu-items-list">
              <div v-for="(item, index) in editMenu.children" :key="index" class="menu-item-row">
                <input v-model="item.name" class="form-input" placeholder="子菜单名称" />
                <input v-model="item.icon" class="form-input" placeholder="图标" />
                <input v-model="item.path" class="form-input" placeholder="路径" />
                <button class="btn-icon btn-danger" @click="deleteMenuItem(index)">删除</button>
              </div>
              <button class="btn-icon btn-secondary" @click="addMenuItem">添加子菜单</button>
            </div>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-icon btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-icon btn-primary" @click="saveMenu">保存</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 菜单管理样式 */
.menu-list {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.menu-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
}

.menu-info h4 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin-bottom: 2px;
}

.menu-path {
  font-size: 13px;
  color: var(--os-accent-blue);
  margin-bottom: 2px;
}

.menu-children {
  font-size: 12px;
  color: var(--os-text-tertiary);
}

.menu-actions {
  display: flex;
  gap: var(--os-space-sm);
}

.menu-items-list {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.menu-item-row {
  display: flex;
  gap: var(--os-space-sm);
  align-items: center;
}

.menu-item-row .form-input {
  flex: 1;
}
</style>
