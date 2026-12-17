<template>
  <div class="file-tree">
    <el-scrollbar>
      <el-tree
        ref="treeRef"
        :data="folderData"
        node-key="id"
        :props="{ children: 'children', label: 'name' }"
        @node-click="nodeClick"
        default-expand-all
        highlight-current
        :expand-on-click-node="false"
      >
        <template #default="{ node }">
          <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle">
            <ele-Folder />
          </el-icon>
          {{ node.label }}
        </template>
      </el-tree>
    </el-scrollbar>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import type { ElTree } from 'element-plus';
import { SysFileApi } from '/@/api-services/_system/api';
import { getAPI } from '/@/utils/axios-utils';

const treeRef = ref<InstanceType<typeof ElTree>>();
const state = reactive({
  loading: false,
  folderData: [] as any[],
});

onMounted(async () => {
  await fetchTreeData();
});

const fetchTreeData = async () => {
  state.loading = true;
  const res = await getAPI(SysFileApi).apiSysFileFolderGet();
  state.folderData = res.data.result ?? [];
  state.loading = false;
};

const emits = defineEmits(['node-click']);
const nodeClick = (node: any, data: any) => {
  let path = node.name;
  if (data.level == 4) {
    const monthNode = treeRef.value!.getNode(node.pid);
    const yearNode = treeRef.value!.getNode(monthNode.data.pid);
    path = `${yearNode.data.name}/${monthNode.data.name}/${node.name}`;
  } else if (data.level == 3) {
    const yearNode = treeRef.value!.getNode(node.pid);
    path = `${yearNode.data.name}/${node.name}`;
  }
  emits('node-click', { id: node.id, name: node.name, path: path });
};

defineExpose({ fetchTreeData });
</script>

<style scoped>
.file-tree {
  padding: 8px 0;
}
</style>
