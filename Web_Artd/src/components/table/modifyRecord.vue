<template>
  <el-popover placement="bottom" width="330" trigger="hover">
    <template #reference>
      <el-text type="primary" class="cursor-default">
        <el-icon><InfoFilled /></el-icon>详情
      </el-text>
    </template>
    <el-descriptions direction="vertical" :column="2" border>
      <el-descriptions-item width="140" v-if="'createUserName' in props.data">
        <template #label>
          <el-text truncated class="one-line">
            <el-icon><UserFilled /></el-icon>创建者
          </el-text>
        </template>
        <el-tag>{{ props.data.createUserName ?? '无' }}</el-tag>
      </el-descriptions-item>
      <el-descriptions-item v-if="'createTime' in props.data">
        <template #label>
          <el-text truncated class="one-line">
            <el-icon><Calendar /></el-icon>创建时间
          </el-text>
        </template>
        <el-tag>{{ props.data.createTime ?? '无' }}</el-tag>
      </el-descriptions-item>
      <el-descriptions-item v-if="'updateUserName' in props.data">
        <template #label>
          <el-text truncated class="one-line">
            <el-icon><UserFilled /></el-icon>修改者
          </el-text>
        </template>
        <el-tag>{{ props.data.updateUserName ?? '无' }}</el-tag>
      </el-descriptions-item>
      <el-descriptions-item v-if="'updateTime' in props.data">
        <template #label>
          <el-text truncated class="one-line">
            <el-icon><Calendar /></el-icon>修改时间
          </el-text>
        </template>
        <el-tag>{{ props.data.updateTime ?? '无' }}</el-tag>
      </el-descriptions-item>

      <el-descriptions-item v-if="'createOrgName' in props.data">
        <template #label>
          <el-text truncated class="one-line">
            <el-icon><OfficeBuilding /></el-icon>机构名称
          </el-text>
        </template>
        <el-tag>{{ props.data.createOrgName ?? '无' }}</el-tag>
      </el-descriptions-item>
      <el-descriptions-item v-if="'tenantId' in props.data">
        <template #label>
          <el-text truncated class="one-line">
            <el-icon><School /></el-icon>租户名称
          </el-text>
        </template>
        <el-tag>{{ props.data.tenantId ?? '无' }}</el-tag>
      </el-descriptions-item>

      <el-descriptions-item v-if="'remark' in props.data">
        <template #label>
          <el-text truncated class="one-line">
            <el-icon><Tickets /></el-icon>备注
          </el-text>
        </template>
        {{ props.data.remark ?? '无' }}
      </el-descriptions-item>
    </el-descriptions>
  </el-popover>
</template>

<script lang="ts" setup>
  import {
    InfoFilled,
    UserFilled,
    Calendar,
    OfficeBuilding,
    School,
    Tickets
  } from '@element-plus/icons-vue'
  const props = defineProps<{
    data: any
  }>()
</script>

<style scoped lang="scss">
  .one-line {
    width: 120px;
    display: inline-block;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
</style>
