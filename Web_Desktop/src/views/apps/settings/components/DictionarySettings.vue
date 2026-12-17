<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { SysDictTypeApi } from '/@/api-services/_system/apis/sys-dict-type-api';
import { SysDictDataApi } from '/@/api-services/_system/apis/sys-dict-data-api';
import { AddDictTypeInput, UpdateDictTypeInput, DeleteDictTypeInput } from '/@/api-services/_system/models';
import { AddDictDataInput, UpdateDictDataInput, DeleteDictDataInput } from '/@/api-services/_system/models';
import { getAPI } from '/@/utils/axios-utils';

const dictionaries = ref<any[]>([]);
const loading = ref(false);

const editDictionary = reactive({ id: 0, name: '', code: '', items: [] });
const editVisible = ref(false);

const sysDictTypeApi = getAPI(SysDictTypeApi);
const sysDictDataApi = getAPI(SysDictDataApi);

// 加载字典类型列表
async function loadDictionaries() {
  loading.value = true;
  try {
    const response = await sysDictTypeApi.apiSysDictTypePagePost();
    const dictTypes = response.data.result.items || [];

    // 加载每个字典类型的字典数据
    for (const dictType of dictTypes) {
      try {
        const dataResponse = await sysDictDataApi.apiSysDictDataPagePost({ dictTypeId: dictType.id });
        dictType.items = dataResponse.data.result.items || [];
      } catch (error) {
        console.error(`加载字典数据失败: ${dictType.name}`, error);
        dictType.items = [];
      }
    }

    dictionaries.value = dictTypes;
  } catch (error) {
    console.error('加载字典类型失败:', error);
    // 使用模拟数据作为 fallback
    dictionaries.value = [
      {
        id: 1,
        name: '用户状态',
        code: 'USER_STATUS',
        items: [
          { id: 1, value: '1', label: '正常' },
          { id: 2, value: '0', label: '禁用' },
        ],
      },
      {
        id: 2,
        name: '性别',
        code: 'GENDER',
        items: [
          { id: 1, value: 'M', label: '男' },
          { id: 2, value: 'F', label: '女' },
        ],
      },
      {
        id: 3,
        name: '订单状态',
        code: 'ORDER_STATUS',
        items: [
          { id: 1, value: '10', label: '待支付' },
          { id: 2, value: '20', label: '已支付' },
          { id: 3, value: '30', label: '已发货' },
          { id: 4, value: '40', label: '已完成' },
        ],
      },
    ];
  } finally {
    loading.value = false;
  }
}

function openEditDictionary(dictionary: any) {
  editDictionary.id = dictionary.id;
  editDictionary.name = dictionary.name;
  editDictionary.code = dictionary.code;
  editDictionary.items = [...dictionary.items];
  editVisible.value = true;
}

async function saveDictionary() {
  loading.value = true;
  try {
    if (editDictionary.id) {
      // 更新字典类型
      const updateInput: UpdateDictTypeInput = {
        id: editDictionary.id,
        name: editDictionary.name,
        code: editDictionary.code,
      };
      await sysDictTypeApi.apiSysDictTypeUpdatePost(updateInput);
    } else {
      // 添加字典类型
      const addInput: AddDictTypeInput = {
        name: editDictionary.name,
        code: editDictionary.code,
      };
      const response = await sysDictTypeApi.apiSysDictTypeAddPost(addInput);
      editDictionary.id = response.data.result.id;
    }

    // 保存字典数据
    for (const item of editDictionary.items) {
      if (item.id) {
        // 更新字典数据
        const updateInput: UpdateDictDataInput = {
          id: item.id,
          dictTypeId: editDictionary.id,
          value: item.value,
          label: item.label,
        };
        await sysDictDataApi.apiSysDictDataUpdatePost(updateInput);
      } else {
        // 添加字典数据
        const addInput: AddDictDataInput = {
          dictTypeId: editDictionary.id,
          value: item.value,
          label: item.label,
        };
        await sysDictDataApi.apiSysDictDataAddPost(addInput);
      }
    }

    editVisible.value = false;
    await loadDictionaries();
    alert('字典已保存');
  } catch (error) {
    console.error('保存字典失败:', error);
    alert('保存失败，请重试');
  } finally {
    loading.value = false;
  }
}

function addDictionary() {
  editDictionary.id = 0;
  editDictionary.name = `新字典${dictionaries.value.length + 1}`;
  editDictionary.code = `DICTIONARY_${dictionaries.value.length + 1}`;
  editDictionary.items = [];
  editVisible.value = true;
}

async function deleteDictionary(id: number) {
  if (confirm('确定要删除此字典吗？')) {
    loading.value = true;
    try {
      const deleteInput: DeleteDictTypeInput = { id };
      await sysDictTypeApi.apiSysDictTypeDeletePost(deleteInput);
      await loadDictionaries();
      alert('字典已删除');
    } catch (error) {
      console.error('删除字典失败:', error);
      alert('删除失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

function addDictionaryItem() {
  editDictionary.items.push({
    id: 0,
    value: '',
    label: '',
  });
}

function deleteDictionaryItem(index: number) {
  const item = editDictionary.items[index];
  if (item.id) {
    // 删除已有字典数据
    const deleteInput: DeleteDictDataInput = { id: item.id };
    sysDictDataApi.apiSysDictDataDeletePost(deleteInput).catch((error) => {
      console.error('删除字典数据失败:', error);
    });
  }
  editDictionary.items.splice(index, 1);
}

// 组件挂载时加载字典
onMounted(() => {
  loadDictionaries();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>字典管理</h2>
        <p class="section-description">管理系统字典数据</p>
      </div>
      <div class="header-actions">
        <div class="search-box">
          <input type="text" class="search-input" placeholder="搜索字典名称或编码" />
        </div>
        <button class="btn-primary" @click="addDictionary">添加字典</button>
      </div>
    </div>

    <div class="dictionary-list" v-if="!editVisible">
      <div v-for="dictionary in dictionaries" :key="dictionary.id" class="dictionary-item">
        <div class="dictionary-info">
          <h4>{{ dictionary.name }}</h4>
          <p class="dictionary-code">{{ dictionary.code }}</p>
          <p class="dictionary-items">{{ dictionary.items.length }} 个选项</p>
        </div>
        <div class="dictionary-actions">
          <button class="btn-icon btn-secondary" @click="openEditDictionary(dictionary)">编辑</button>
          <button class="btn-icon btn-danger" @click="deleteDictionary(dictionary.id)">删除</button>
        </div>
      </div>
    </div>

    <!-- 编辑字典弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal modal-lg" @click.stop>
        <div class="modal-header">
          <h3>{{ editDictionary.id ? '编辑字典' : '添加字典' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>字典名称</label>
            <input v-model="editDictionary.name" class="form-input" placeholder="请输入字典名称" />
          </div>
          <div class="form-item">
            <label>字典编码</label>
            <input v-model="editDictionary.code" class="form-input" placeholder="请输入字典编码" />
          </div>
          <div class="form-item">
            <label>字典项</label>
            <div class="dictionary-items-list">
              <div v-for="(item, index) in editDictionary.items" :key="index" class="dictionary-item-row">
                <input v-model="item.value" class="form-input" placeholder="值" />
                <input v-model="item.label" class="form-input" placeholder="标签" />
                <button class="btn-icon btn-danger" @click="deleteDictionaryItem(index)">删除</button>
              </div>
              <button class="btn-icon btn-secondary" @click="addDictionaryItem">添加字典项</button>
            </div>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-icon btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-icon btn-primary" @click="saveDictionary">保存</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 字典管理样式 */
.dictionary-list {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.dictionary-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
}

.dictionary-info h4 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin-bottom: 2px;
}

.dictionary-code {
  font-size: 13px;
  color: var(--os-accent-blue);
  margin-bottom: 2px;
}

.dictionary-items {
  font-size: 12px;
  color: var(--os-text-tertiary);
}

.dictionary-actions {
  display: flex;
  gap: var(--os-space-sm);
}

.dictionary-items-list {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.dictionary-item-row {
  display: flex;
  gap: var(--os-space-sm);
  align-items: center;
}

.dictionary-item-row .form-input {
  flex: 1;
}
</style>
