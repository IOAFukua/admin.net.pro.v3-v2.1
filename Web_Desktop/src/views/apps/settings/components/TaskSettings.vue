<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { SysJobApi } from '/@/api-services/_system/apis/sys-job-api';
import { AddJobDetailInput, UpdateJobDetailInput, DeleteJobDetailInput } from '/@/api-services/_system/models';
import { getAPI } from '/@/utils/axios-utils';

const tasks = ref<any[]>([]);
const loading = ref(false);

const editTask = reactive({ id: 0, name: '', cron: '', status: 'running' });
const editVisible = ref(false);

const sysJobApi = getAPI(SysJobApi);

// 加载任务列表
async function loadTasks() {
  loading.value = true;
  try {
    const response = await sysJobApi.a();
    tasks.value = response.data.result || [];
  } catch (error) {
    console.error('加载任务失败:', error);
    // 使用模拟数据作为 fallback
    tasks.value = [
      {
        id: 1,
        name: '系统备份',
        cron: '0 0 * * *',
        status: 'running',
        lastRun: '2026-03-31 00:00:00',
        nextRun: '2026-04-01 00:00:00',
      },
      {
        id: 2,
        name: '数据清理',
        cron: '0 12 * * *',
        status: 'running',
        lastRun: '2026-03-31 12:00:00',
        nextRun: '2026-04-01 12:00:00',
      },
      {
        id: 3,
        name: '日志归档',
        cron: '0 0 * * 0',
        status: 'running',
        lastRun: '2026-03-29 00:00:00',
        nextRun: '2026-04-05 00:00:00',
      },
      {
        id: 4,
        name: '系统检查',
        cron: '0 0 * * *',
        status: 'stopped',
        lastRun: '2026-03-30 00:00:00',
        nextRun: '2026-04-01 00:00:00',
      },
    ];
  } finally {
    loading.value = false;
  }
}

function openEditTask(task: any) {
  editTask.id = task.id;
  editTask.name = task.name;
  editTask.cron = task.cron;
  editTask.status = task.status;
  editVisible.value = true;
}

async function saveTask() {
  loading.value = true;
  try {
    if (editTask.id) {
      // 更新任务
      const updateInput: UpdateJobDetailInput = {
        id: editTask.id,
        cron: editTask.cron,
        status: editTask.status === 'running' ? 1 : 0,
      };
      await sysJobApi.apiSysJobUpdateJobDetailPost(updateInput);
    } else {
      // 添加任务
      const addInput: AddJobDetailInput = {
        cron: editTask.cron,
        status: 1,
      };
      await sysJobApi.apiSysJobAddJobDetailPost(addInput);
    }
    editVisible.value = false;
    await loadTasks();
    alert('任务已保存');
  } catch (error) {
    console.error('保存任务失败:', error);
    alert('保存失败，请重试');
  } finally {
    loading.value = false;
  }
}

function addTask() {
  editTask.id = 0;
  editTask.name = `新任务${tasks.value.length + 1}`;
  editTask.cron = '0 0 * * *';
  editTask.status = 'running';
  editVisible.value = true;
}

async function deleteTask(id: number) {
  if (confirm('确定要删除此任务吗？')) {
    loading.value = true;
    try {
      const deleteInput: DeleteJobDetailInput = { id };
      await sysJobApi.apiSysJobDeleteJobDetailPost(deleteInput);
      await loadTasks();
      alert('任务已删除');
    } catch (error) {
      console.error('删除任务失败:', error);
      alert('删除失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

async function toggleTaskStatus(id: number) {
  const task = tasks.value.find((t) => t.id === id);
  if (task) {
    loading.value = true;
    try {
      const updateInput: UpdateJobDetailInput = {
        id: task.id,
        status: task.status === 'running' ? 0 : 1,
      };
      await sysJobApi.apiSysJobUpdateJobDetailPost(updateInput);
      task.status = task.status === 'running' ? 'stopped' : 'running';
      alert('任务状态已更新');
    } catch (error) {
      console.error('更新任务状态失败:', error);
      alert('更新失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

async function runTask(id: number) {
  const task = tasks.value.find((t) => t.id === id);
  if (task) {
    loading.value = true;
    try {
      await sysJobApi.apiSysJobRunJobPost({ id });
      task.lastRun = new Date().toISOString().slice(0, 19).replace('T', ' ');
      alert('任务已执行');
    } catch (error) {
      console.error('执行任务失败:', error);
      alert('执行失败，请重试');
    } finally {
      loading.value = false;
    }
  }
}

// 组件挂载时加载任务
onMounted(() => {
  loadTasks();
});
</script>

<template>
  <div class="settings-section">
    <div class="section-header" v-if="!editVisible">
      <div class="section-header-info">
        <h2>定时任务</h2>
        <p class="section-description">管理系统定时任务</p>
      </div>
      <div class="header-actions">
        <button class="btn-primary" @click="addTask">添加任务</button>
      </div>
    </div>

    <div class="task-list" v-if="!editVisible">
      <div v-for="task in tasks" :key="task.id" class="task-item">
        <div class="task-info">
          <h4>{{ task.name }}</h4>
          <p class="task-cron">{{ task.cron }}</p>
          <div class="task-status" :class="task.status">
            {{ task.status === 'running' ? '运行中' : '已停止' }}
          </div>
        </div>
        <div class="task-times">
          <p class="task-last-run">上次执行: {{ task.lastRun }}</p>
          <p class="task-next-run">下次执行: {{ task.nextRun }}</p>
        </div>
        <div class="task-actions">
          <button class="btn-icon btn-secondary" @click="runTask(task.id)">执行</button>
          <button class="btn-icon btn-secondary" @click="toggleTaskStatus(task.id)">
            {{ task.status === 'running' ? '停止' : '启动' }}
          </button>
          <button class="btn-icon btn-secondary" @click="openEditTask(task)">编辑</button>
          <button class="btn-icon btn-danger" @click="deleteTask(task.id)">删除</button>
        </div>
      </div>
    </div>

    <!-- 编辑任务弹窗 -->
    <div v-if="editVisible" class="modal-overlay" @click="editVisible = false">
      <div class="modal" @click.stop>
        <div class="modal-header">
          <h3>{{ editTask.id ? '编辑任务' : '添加任务' }}</h3>
          <button class="modal-close" @click="editVisible = false">×</button>
        </div>
        <div class="modal-body">
          <div class="form-item">
            <label>任务名称</label>
            <input v-model="editTask.name" class="form-input" placeholder="请输入任务名称" />
          </div>
          <div class="form-item">
            <label>Cron表达式</label>
            <input v-model="editTask.cron" class="form-input" placeholder="请输入Cron表达式" />
          </div>
          <div class="form-item">
            <label>状态</label>
            <select v-model="editTask.status" class="form-select">
              <option value="running">运行中</option>
              <option value="stopped">已停止</option>
            </select>
          </div>
        </div>
        <div class="modal-footer">
          <button class="btn-secondary" @click="editVisible = false">取消</button>
          <button class="btn-primary" @click="saveTask">保存</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
@import '/@/styles/shared.css';

/* 任务管理样式 */
.task-list {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-sm);
}

.task-item {
  display: flex;
  flex-direction: column;
  gap: var(--os-space-md);
  padding: var(--os-space-md);
  background: var(--os-glass-bg);
  border-radius: var(--os-radius-md);
}

.task-info {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.task-info h4 {
  font-size: 14px;
  font-weight: 500;
  color: var(--os-text-primary);
  margin-bottom: 2px;
}

.task-cron {
  font-size: 13px;
  color: var(--os-accent-blue);
  margin-bottom: 2px;
}

.task-status {
  padding: 2px 8px;
  border-radius: var(--os-radius-sm);
  font-size: 12px;
  font-weight: 500;
}

.task-status.running {
  background: rgba(40, 202, 65, 0.2);
  color: #28ca41;
}

.task-status.stopped {
  background: rgba(255, 189, 46, 0.2);
  color: #ffbd2e;
}

.task-times {
  display: flex;
  gap: var(--os-space-lg);
  font-size: 12px;
  color: var(--os-text-tertiary);
}

.task-actions {
  display: flex;
  gap: var(--os-space-sm);
  justify-content: flex-end;
}
</style>
