<script setup lang="ts">
import { onMounted, ref, onUnmounted } from 'vue';
import OsDesktop from '/@/components/os/OsDesktop.vue';
import OsDock from '/@/components/os/OsDock.vue';
import OsMenuBar from '/@/components/os/OsMenuBar.vue';
import OsWindow from '/@/components/os/OsWindow.vue';
import OsLogin from '/@/components/os/OsLogin.vue';
import OsToast from '/@/components/os/OsToast.vue';
import LoadingState from '/@/components/common/LoadingState.vue';
import { useOsAuthStore } from '/@/stores/os.auth';
import { useOsWindowsStore } from '/@/stores/os.windows';
import { useOsDictStore } from '/@/stores/os.dict';
import { initializeEventManager, destroyEventManager, emit } from '/@/utils/eventManager';
import { useSignalRService, destroySignalRService } from '/@/services/signalRService';

const authStore = useOsAuthStore();
const windowsStore = useOsWindowsStore();
const dictStore = useOsDictStore();
const isCheckingAuth = ref(true);

onMounted(async () => {
  initializeEventManager();

  await authStore.checkAuth();
  isCheckingAuth.value = false;

  await dictStore.setDictList();

  useSignalRService();

  emit('system.info', {
    message: 'WebOS application loaded successfully',
    timestamp: Date.now(),
  });
});

onUnmounted(() => {
  destroyEventManager();
  destroySignalRService();
});
</script>

<template>
  <div class="webos-container os-theme">
    <!-- 加载状态 -->
    <LoadingState v-if="isCheckingAuth" message="正在加载系统..." class="loading-screen" />

    <!-- 登录界面 -->
    <OsLogin v-else-if="!authStore.isLoggedIn" />

    <!-- 主界面 -->
    <template v-else>
      <OsMenuBar />
      <OsDesktop>
        <OsWindow v-for="win in windowsStore.windows" :key="win.id" :window="win" />
      </OsDesktop>
      <OsDock />
      <OsToast />
    </template>
  </div>
</template>

<style scoped>
.loading-screen {
  position: fixed;
  inset: 0;
  background: var(--os-bg-primary);
  z-index: 99999;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

.webos-container {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  background: var(--os-bg-primary);
  overflow: hidden;
}
</style>
