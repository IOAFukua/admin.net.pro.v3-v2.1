import * as SignalR from '@microsoft/signalr';
import { ref, onMounted, onUnmounted } from 'vue';
import { getToken } from '/@/utils/axios-utils';
import { ElNotification } from 'element-plus';
import { useOsLogsStore } from '/@/stores/os.logs';

// 日志辅助函数
function logMessage(category: string, action: string, details: string) {
  const logsStore = useOsLogsStore();
  logsStore.addLog(category as any, action, details);
}

interface Message {
  title: string;
  message: string;
  sendUserName: string;
  sendTime: string;
  messageType: string;
}

interface User {
  id: string;
  name: string;
  avatar?: string;
  online: boolean;
}

class SignalRService {
  private connection: SignalR.HubConnection | null = null;
  public messages = ref<Message[]>([]);
  public users = ref<User[]>([]);
  public isConnected = ref(false);

  constructor() {
    const token = getToken();
    if (!token) {
      console.warn('SignalR: token is null, skipping connection');
      return;
    }
    this.initializeConnection(token);
  }

  private initializeConnection(token: string) {
    this.connection = new SignalR.HubConnectionBuilder()
      .configureLogging(SignalR.LogLevel.Warning)
      .withUrl(`${import.meta.env.VITE_API_URL}/hubs/onlineUser?token=${token}`, {
        transport: SignalR.HttpTransportType.WebSockets,
        skipNegotiation: true,
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: () => {
          return 5000; // 每5秒重连一次
        },
      })
      .build();

    // 心跳检测：若15s内没有向服务器发送任何消息，则ping一下服务器端
    if (this.connection) {
      this.connection.keepAliveIntervalInMilliseconds = 15 * 1000;
      // 超时时间：若30s内没有收到服务器端发过来的信息，则认为服务器端异常
      this.connection.serverTimeoutInMilliseconds = 30 * 1000;

      // 启动连接
      this.startConnection();

      // 断开连接
      this.connection.onclose(async () => {
        logMessage('SignalR', '连接断开', 'SignalR 连接已断开');
        this.isConnected.value = false;
      });

      // 重连中
      this.connection.onreconnecting(() => {
        logMessage('SignalR', '正在重连', 'SignalR 正在重连...');
        ElNotification({
          title: '提示',
          message: '消息连接已断开，正在重连...',
          type: 'warning',
          position: 'bottom-right',
        });
      });

      // 重连成功
      this.connection.onreconnected(() => {
        logMessage('SignalR', '重连成功', 'SignalR 重连成功');
        this.isConnected.value = true;
        ElNotification({
          title: '提示',
          message: '消息连接已恢复',
          type: 'success',
          position: 'bottom-right',
        });
      });

      // 用户列表
      this.connection.on('OnlineUserList', (data: any) => {
        logMessage('SignalR', '收到用户列表', '收到用户列表', data);
        if (data && data.userList) {
          this.users.value = data.userList.map((user: any) => ({
            id: user.id || user.userId,
            name: user.name || user.userName,
            online: true,
          }));
        }
      });
      // 接收消息
      this.connection.on('ReceiveMessage', (message: Message) => {
        logMessage('SignalR', '收到消息', '收到消息', message);
        this.messages.value.push(message);
        // 显示消息通知
        this.showMessageNotification(message);
      });
    }
  }

  private async startConnection() {
    try {
      if (this.connection) {
        await this.connection.start();
        logMessage('SignalR', '连接启动', 'SignalR 连接已启动');
        this.isConnected.value = true;
      }
    } catch (error) {
      console.error('SignalR 连接失败:', error);
      this.isConnected.value = false;
    }
  }

  private showMessageNotification(message: Message) {
    var tmpMsg = `<div style="white-space: pre-wrap;">${message.message}<div><br/>`;
    tmpMsg += `<p style="color:#808080; font-size:10px;float:right"> ${message.sendUserName}  ${message.sendTime}<p>`;

    ElNotification({
      title: `${message.title}`,
      message: tmpMsg,
      type: message.messageType.toString().toLowerCase() as any,
      position: 'top-right',
      dangerouslyUseHTMLString: true,
      duration: 5000,
    });
  }

  public stopConnection() {
    if (this.connection) {
      this.connection.stop();
      logMessage('SignalR', '连接停止', 'SignalR 连接已停止');
      this.isConnected.value = false;
    }
  }

  public sendMessage = (message: string) => {
    if (this.connection) {
      console.log(message);
      this.connection.send('ClientsSendMessage', message);
    }
  };

  public clearMessages() {
    this.messages.value = [];
  }
}

// 创建设计模式的单例实例
let signalRServiceInstance: SignalRService | null = null;

export function useSignalRService() {
  if (!signalRServiceInstance) {
    signalRServiceInstance = new SignalRService();
  }
  return signalRServiceInstance;
}

export function destroySignalRService() {
  if (signalRServiceInstance) {
    signalRServiceInstance.stopConnection();
    signalRServiceInstance = null;
  }
}
