<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue';
import { useSignalRService } from '/@/services/signalRService';

const signalRService = useSignalRService();
const messages = signalRService.messages;
const users = signalRService.users;
const isConnected = signalRService.isConnected;

const inputMessage = ref('');

const sendMessage = () => {
  signalRService.sendMessage(inputMessage.value);
  inputMessage.value = '';
};

const clearMessages = () => {
  signalRService.clearMessages();
};

onMounted(() => {});
</script>

<template>
  <div class="chat-app">
    <div class="chat-container">
      <!-- 侧边栏用户列表 -->
      <div class="chat-sidebar">
        <div class="sidebar-header">
          <h3>Users</h3>
        </div>
        <div class="user-list">
          <div v-if="users.length === 0" class="empty-users">No users online</div>
          <div v-else class="user-items">
            <div v-for="(user, index) in users" :key="user.id || index" class="user-item">
              <div class="user-avatar">
                <div class="avatar-circle">{{ user.name.charAt(0).toUpperCase() }}</div>
              </div>
              <div class="user-info">
                <div class="user-name">{{ user.name }}</div>
                <div class="user-status" :class="{ online: user.online }">
                  {{ user.online ? 'Online' : 'Offline' }}
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- 聊天区域 -->
      <div class="chat-main">
        <!-- 顶部导航栏 -->
        <div class="chat-header">
          <div class="chat-title">Messages</div>
          <div class="chat-status" :class="{ connected: isConnected, disconnected: !isConnected }">
            {{ isConnected ? 'Connected' : 'Disconnected' }}
          </div>
        </div>

        <!-- 消息列表 -->
        <div class="chat-messages">
          <div v-if="messages.length === 0" class="empty-messages">No messages yet</div>
          <div v-else class="message-list">
            <div v-for="(message, index) in messages" :key="index" class="message-item">
              <div class="message-bubble">
                <div class="message-header">
                  <span class="message-sender">{{ message.sendUserName }}</span>
                  <span class="message-time">{{ message.sendTime }}</span>
                </div>
                <div class="message-content">{{ message.message }}</div>
              </div>
            </div>
          </div>
        </div>

        <!-- 输入区域 -->
        <div class="chat-input-area">
          <input
            v-model="inputMessage"
            type="text"
            placeholder="Type a message..."
            class="chat-input"
            @keyup.enter="sendMessage"
          />
          <button @click="sendMessage" class="send-button">Send</button>
          <button @click="clearMessages" class="clear-button">Clear</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.chat-app {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  border-radius: 8px;
  overflow: hidden;
  box-shadow: 0 0 10px rgba(0, 0, 0, 0.1);
}

.chat-container {
  display: flex;
  flex: 1;
  overflow: hidden;
}

.chat-sidebar {
  width: 240px;
  background-color: #f5f5f7;
  border-right: 1px solid #e0e0e0;
  display: flex;
  flex-direction: column;
}

.sidebar-header {
  padding: 16px;
  border-bottom: 1px solid #e0e0e0;
}

.sidebar-header h3 {
  margin: 0;
  font-size: 14px;
  font-weight: 600;
  color: #1d1d1f;
}

.user-list {
  flex: 1;
  overflow-y: auto;
  padding: 8px;
}

.empty-users {
  padding: 16px;
  text-align: center;
  color: #86868b;
  font-size: 14px;
}

.user-items {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.user-item {
  display: flex;
  align-items: center;
  padding: 8px 12px;
  border-radius: 8px;
  cursor: pointer;
  transition: background-color 0.2s;
}

.user-item:hover {
  background-color: rgba(0, 113, 227, 0.1);
}

.user-avatar {
  margin-right: 12px;
}

.avatar-circle {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  background-color: #0071e3;
  color: white;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 14px;
  font-weight: 600;
}

.user-info {
  flex: 1;
  min-width: 0;
}

.user-name {
  font-size: 14px;
  font-weight: 500;
  color: #1d1d1f;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.user-status {
  font-size: 12px;
  color: #86868b;
  margin-top: 2px;
}

.user-status.online {
  color: #34c759;
}

.chat-main {
  flex: 1;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.chat-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 16px;
  border-bottom: 1px solid #e0e0e0;
}

.chat-title {
  font-size: 16px;
  font-weight: 600;
  color: #ffffff;
}

.chat-status {
  font-size: 12px;
  padding: 4px 8px;
  border-radius: 12px;
  font-weight: 500;
}

.chat-status.connected {
  background-color: #e6f4ea;
  color: #34c759;
}

.chat-status.disconnected {
  background-color: #fef2f2;
  color: #ff3b30;
}

.chat-messages {
  flex: 1;
  overflow-y: auto;
  padding: 16px;
  display: flex;
  flex-direction: column;
}

.empty-messages {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  color: #86868b;
  font-size: 14px;
}

.message-list {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.message-item {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.message-bubble {
  border-radius: 16px;
  padding: 12px;
  box-shadow: 0 1px 2px rgba(0, 0, 0, 0.05);
  max-width: 80%;
  align-self: flex-start;
}

.message-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 4px;
}

.message-sender {
  font-size: 12px;
  font-weight: 600;
  color: #1d1d1f;
}

.message-time {
  font-size: 10px;
  color: #86868b;
}

.message-content {
  font-size: 14px;
  color: #1d1d1f;
  line-height: 1.4;
}

.chat-input-area {
  display: flex;
  align-items: center;
  padding: 12px;
  border-top: 1px solid #e0e0e0;
  gap: 8px;
}

.chat-input {
  flex: 1;
  padding: 8px 12px;
  border: 1px solid #e0e0e0;
  border-radius: 20px;
  font-size: 14px;
  outline: none;
  transition: border-color 0.2s;
}

.chat-input:focus {
  border-color: #0071e3;
}

.send-button {
  padding: 8px 16px;
  background-color: #0071e3;
  color: white;
  border: none;
  border-radius: 20px;
  font-size: 14px;
  font-weight: 500;
  cursor: pointer;
  transition: background-color 0.2s;
}

.send-button:hover {
  background-color: #0077ed;
}

.clear-button {
  padding: 8px 16px;
  background-color: #f5f5f7;
  color: #1d1d1f;
  border: 1px solid #e0e0e0;
  border-radius: 20px;
  font-size: 14px;
  font-weight: 500;
  cursor: pointer;
  transition: background-color 0.2s;
}

.clear-button:hover {
  background-color: #ebebed;
}

/* 滚动条样式 */
.chat-messages::-webkit-scrollbar {
  width: 6px;
}

.chat-messages::-webkit-scrollbar-track {
  background: #f1f1f1;
  border-radius: 3px;
}

.chat-messages::-webkit-scrollbar-thumb {
  background: #c1c1c1;
  border-radius: 3px;
}

.chat-messages::-webkit-scrollbar-thumb:hover {
  background: #a8a8a8;
}
</style>
