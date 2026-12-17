# WebOS

基于 Vue 3 + TypeScript + Element Plus 构建的 Web 桌面操作系统，为 Admin.NET 提供 macOS 风格的桌面交互体验。

## 特性

- **桌面操作系统体验**：macOS 风格的桌面环境，包含菜单栏、Dock 栏、可拖拽窗口
- **系统管理**：用户、角色、组织、菜单、字典、配置等全套系统管理
- **动态应用加载**：支持从后端菜单自动加载应用，按需配置 API 接口
- **插件体系**：审批流、电子标签、工作流三大插件模块
- **实时通信**：基于 SignalR 的实时通知与消息推送
- **国密加密**：集成 SM2 国密公钥加密
- **多语言**：中英文双语支持
- **打印支持**：集成 hiprint 打印模板引擎
- **主题系统**：支持浅色 / 深色主题切换

## 技术栈

| 类别 | 技术 |
|------|------|
| 框架 | Vue 3 (Composition API) + TypeScript |
| UI 库 | Element Plus + VXE Table |
| 状态管理 | Pinia |
| 构建工具 | Vite |
| HTTP | Axios |
| 实时通信 | @microsoft/signalr |
| 加密 | sm-crypto-v2 (SM2) |
| 国际化 | vue-i18n |
| 打印 | vue-plugin-hiprint |
| 工具库 | @vueuse/core |

## 项目结构

```
Web_Desktop/
├── public/                  # 静态资源
│   ├── config.js            # 运行时环境变量（由 Vite 自动生成）
│   └── icons/               # 应用图标
├── src/
│   ├── api-plugins/         # API 插件层
│   │   ├── _approvalFlow/   #   审批流插件
│   │   ├── _electronicTag/  #   电子标签插件
│   │   └── _workflow/       #   工作流插件
│   ├── api-services/        # API 服务定义
│   │   ├── _lab/            #   实验室接口
│   │   └── _system/         #   系统接口
│   ├── assets/              # 静态资源（图片、字体、打印模板）
│   ├── components/          # 组件
│   │   ├── common/          #   通用组件（表格、对话框、搜索栏等）
│   │   ├── os/              #   系统核心组件（桌面、窗口、Dock、登录）
│   │   ├── widgets/         #   桌面挂件（图表、统计、天气）
│   │   └── windows/         #   窗口管理器
│   ├── composables/         # 组合式函数（表格、表单、主题、窗口操作等）
│   ├── i18n/                # 国际化（语言包 / 菜单 / 页面）
│   ├── services/            # 服务层（API、SignalR、工具管理）
│   ├── stores/              # Pinia 状态管理
│   │   ├── os.apps.ts       #   应用管理
│   │   ├── os.auth.ts       #   认证授权
│   │   ├── os.dict.ts       #   数据字典
│   │   ├── os.logs.ts       #   操作日志
│   │   ├── os.settings.ts   #   系统设置
│   │   ├── os.system.ts     #   系统信息
│   │   ├── os.widgets.ts    #   挂件管理
│   │   └── os.windows.ts    #   窗口管理
│   ├── styles/              # 样式模块
│   ├── types/               # TypeScript 类型定义
│   ├── utils/               # 工具函数（Axios、加密、事件总线等）
│   ├── views/               # 页面视图
│   │   ├── apps/            #   应用视图（聊天、动态表单、文件管理、打印、设置、终端）
│   │   └── tools/           #   工具视图（图片查看器、Markdown 编辑器、PDF 查看器）
│   ├── App.vue              # 根组件
│   ├── config.ts            # 应用配置
│   └── main.ts              # 入口文件
├── .env                     # 环境变量
├── .env.development         # 开发环境变量
├── .env.production          # 生产环境变量
├── index.html               # HTML 模板
├── package.json             # 项目依赖
├── tsconfig.json            # TypeScript 配置
└── vite.config.ts           # Vite 配置
```

## 快速开始

### 前置要求

- Node.js >= 18
- pnpm >= 8

### 安装

```bash
cd Web_Desktop
pnpm install
```

### 开发

```bash
pnpm run dev
```

启动后访问 `http://localhost:5173`（端口可通过 `VITE_PORT` 环境变量配置）。

### 构建

```bash
pnpm run build
```

产物输出至 `dist/` 目录。

### 预览构建结果

```bash
pnpm run preview
```

## 环境变量

项目使用 Vite 环境变量，配置文件位于项目根目录：

| 变量 | 说明 | 默认值 |
|------|------|--------|
| `VITE_API_URL` | 后端 API 地址 | `http://localhost:5005` |
| `VITE_PORT` | 开发服务器端口 | `5173` |
| `VITE_OPEN` | 是否自动打开浏览器 | `true` |
| `VITE_PUBLIC_PATH` | 构建资源路径 | `/` |
| `VITE_OPEN_CDN` | 是否启用 CDN 外部化 | `false` |
| `VITE_SM_PUBLIC_KEY` | SM2 加密公钥 | - |

开发环境代理配置（在 `vite.config.ts` 中）：

- `/api` → `VITE_API_URL`
- `/upload`、`/Upload` → `VITE_API_URL`
- `/sse`、`/Sse` → `VITE_API_URL`

## 核心架构

### 应用生命周期

```
登录 → 加载菜单树 → 动态生成应用 → Dock / 桌面展示 → 打开窗口 → 操作
```

1. 用户登录后，系统根据后端菜单树自动生成应用列表
2. 系统预置应用（Finder、系统设置、审批、终端等）始终可用
3. 菜单中的 `type: 1` 生成文件夹，`type: 2` 且带 `component` 的生成动态应用
4. 动态应用通过 `DynamicApp.vue` 渲染，API 调用通过 `ApiService` 统一管理

### 状态管理 (Pinia Stores)

| Store | 职责 |
|-------|------|
| `os.auth` | 认证状态、登录 / 登出、权限检查 |
| `os.windows` | 窗口生命周期（打开、关闭、最大化、最小化、聚焦） |
| `os.apps` | 应用注册、动态加载、菜单转换 |
| `os.settings` | 系统偏好设置（主题、语言、桌面等） |
| `os.dict` | 数据字典缓存 |
| `os.widgets` | 桌面挂件管理 |
| `os.logs` | 操作日志记录 |
| `os.system` | 系统信息（版本、环境等） |

### API 调用模式

所有 API 调用通过 `getAPI()` 创建实例，配合 `ApiService` 统一管理：

```typescript
import { getAPI } from '/@/utils/axios-utils';
import { SysUserApi } from '/@/api-services/_system/api';

// 分页查询
const response = await getAPI(SysUserApi).apiSysUserPagePost({
  page: 1,
  pageSize: 10,
});

// 动态应用使用 ApiService 统一处理
import { ApiService } from '/@/services/apiService';
const apiInstance = ApiService.getApiInstance('sys-user', 'SysUser');
const result = await ApiService.callApi(apiInstance, 'apiSysUserPagePost', params);
```

### 动态应用配置

动态应用的核心数据结构 `DataModuleConfig` 包含：

- `api`：API 方法映射（list / page / add / update / delete）
- `tableColumns`：表格列定义（支持 render、tag、date、array 等显示类型）
- `formFields`：表单字段定义（支持 input、select、number、switch 等类型）
- `searchFields`：搜索字段定义
- `filters`：筛选器定义（支持 select、date 类型）
- `exportConfig`：导出配置（字段映射、文件名）

## 脚本

```bash
# 开发
pnpm run dev

# 构建
pnpm run build

# 代码检查
pnpm run lint

# 代码修复
pnpm run lintFix

# 代码格式化
pnpm run format

# 预览构建
pnpm run preview
```

## 故障排查

| 问题 | 检查项 |
|------|--------|
| API 调用失败 | 检查 `VITE_API_URL` 配置、后端服务状态、网络连通性 |
| 登录失败 | 检查 SM2 公钥配置、用户凭据、认证服务状态 |
| 应用不显示 | 检查菜单数据格式、`appsSettings.loadAppsFromMenu` 配置 |
| 窗口异常 | 清除浏览器 localStorage 中的 `window-state` |
| 构建内存溢出 | 已配置 `--max-old-space-size=8192`，如仍溢出请增大该值 |
