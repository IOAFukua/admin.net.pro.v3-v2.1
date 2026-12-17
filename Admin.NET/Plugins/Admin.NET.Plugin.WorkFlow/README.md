# Admin.NET 工作流插件

Admin.NET.Plugin.WorkFlow 是一个面向业务审批场景的 Admin.NET 插件，提供流程设计、流程发布、实例启动、审批流转、待办/抄送、执行日志、业务模块联动和流程结束通知能力。

插件目录：`Admin.NET/Plugins/Admin.NET.Plugin.WorkFlow`

前端目录：`Web/src/views/workFlow`

文档入口：`doc/README.md`

## 当前能力

- 流程建模：基于 LogicFlow 的流程设计器，支持自定义表单和业务模块表单。
- 流程发布：将设计稿转换为 WorkflowCore DSL，注册到 WorkflowCore，并保存定义版本。
- 实例运行：支持发起、审批、驳回、撤回、终止、暂停、恢复和删除实例。
- 任务中心：支持我的待办、已办、抄送、我发起的流程、实例详情和审批日志。
- 业务接入：通过 `BusinessModule` + `BusinessId` 绑定业务单据，流程结束后按依赖注入处理器或 HTTP 回调通知业务模块。
- 多数据库：WorkflowCore 持久化随 Admin.NET 主库配置自动选择 Provider。
- 生产防护：条件表达式默认失败关闭，WorkflowCore 关键操作失败不再被吞掉，测试接口仅 Debug 构建可用。

## 技术架构

```text
LogicFlow 设计稿
  -> WorkFlowFlow / WorkFlowForm 保存草稿
  -> WorkflowDefinitionService 发布版本
  -> WorkflowCore DSL 注册到引擎
  -> WorkFlowInstance / WorkFlowStepInstance / WorkFlowTodo 跟踪运行态
  -> WorkFlowExecutionLog / WorkFlowFormRecord / WorkFlowFlowRecord 审计和归档
```

插件表使用 `WorkFlow*` 前缀；WorkflowCore 引擎表使用 `Workflow`、`ExecutionPointer`、`Event`、`Subscription`、`ExtensionAttribute`、`ExecutionError` 等名称。

## 多数据库支持

插件从 Admin.NET 的 `Database.json` 主库配置读取连接信息，并按 `SqlSugar.DbType` 配置 WorkflowCore 持久化：

| 数据库 | WorkflowCore Provider |
| --- | --- |
| MySql / MySqlConnector | `WorkflowCore.Persistence.MySQL` |
| SqlServer | `WorkflowCore.Persistence.SqlServer` |
| PostgreSQL | `WorkflowCore.Persistence.PostgreSQL` |
| Sqlite | `WorkflowCore.Persistence.Sqlite` |
| Oracle | `WorkflowCore.Persistence.Oracle` |

插件启动时会对 MySQL/MySqlConnector、SQLite、SQLServer、PostgreSQL、Oracle 预检查并幂等创建 WorkflowCore 必需表。`WorkFlow*` 业务表由 Admin.NET/SqlSugar 初始化；`Workflow`、`ExecutionPointer`、`Event`、`Subscription`、`ExtensionAttribute`、`ExecutionError` 属于 WorkflowCore 引擎表，不参与业务表 CodeFirst 初始化。

SQLServer 的 WorkflowCore 表位于 `wfc` schema，例如 `[wfc].[Workflow]`。这与插件业务表的默认 schema 不同。
PostgreSQL 的 WorkflowCore 表同样位于 `wfc` schema，例如 `wfc."Workflow"`。如果历史版本误建了 `public."Workflow"` 等表，WorkflowCore 不会读写这些 `public` 表。

上线前仍建议对目标数据库做一次完整 smoke test：启动系统、发布流程、发起实例、审批通过、驳回、终止、删除实例。

## 关键配置

配置文件：`Configuration/WorkFlow.json`

- `BusinessModuleCallbackRouteTemplate`：业务模块流程结束回调地址模板，支持 `{businessModule}` 和 `{businessModuleLower}`。
- `BusinessModuleAssemblyPrefix` / `BusinessModuleEntityNamespaceSuffix`：业务实体反射扫描范围。
- `ConditionExpression.DefaultWhenEmpty`：空条件默认通过，用于无条件连线。
- `ConditionExpression.DefaultWhenFormDataEmpty`：有条件但无表单数据时默认拒绝。
- `ConditionExpression.DefaultWhenFieldNotFound`：条件字段不存在时默认拒绝。
- `ConditionExpression.DefaultWhenParseFailed`：条件解析失败时默认拒绝。
- `Callback.IgnoreFailure`：节点回调失败是否忽略；设为 `false` 时审批会失败并抛出错误。

## 主要后端模块

| 模块 | 说明 |
| --- | --- |
| `WorkflowFlowService` | 流程草稿、设计稿、状态和强制删除 |
| `WorkflowDefinitionService` | 流程发布、版本查询、WorkflowCore 注册 |
| `WorkflowInstanceService` | 发起实例、首节点处理、失败补偿 |
| `WorkflowApprovalService` | 审批、会签/或签推进、回调和完成通知 |
| `WorkflowTodoService` | 待办、已办、抄送、历史任务查询 |
| `WorkflowRejectService` | 驳回、撤回、退回节点状态修正 |
| `WorkflowInstanceControlService` | 终止、暂停、恢复实例 |
| `WorkflowInstanceDeleteService` | 实例及 WorkflowCore 持久化数据清理 |
| `ConditionExpressionEvaluator` | 条件表达式解析和执行 |

## 业务模块完成回调

工作流完成或拒绝时，`WorkflowApprovalService` 会按以下优先级通知业务模块：

1. **依赖注入处理器（优先）**：从 DI 容器查找所有 `IWorkflowCompletedHandler` 实现，匹配 `BusinessModule` 后调用 `HandleAsync`。
2. **HTTP 回调（兜底）**：按 `BusinessModuleCallbackRouteTemplate` 配置的地址发起 HTTP 请求。

### IWorkflowCompletedHandler 接口

路径：`Service/IWorkflowCompletedHandler.cs`

业务模块实现此接口后注册到 DI 容器，可避免暴露 HTTP 回调接口：

```csharp
public interface IWorkflowCompletedHandler
{
    string BusinessModule { get; }
    Task HandleAsync(WorkflowCompletedContext context);
}

public class WorkflowCompletedContext
{
    public string InstanceCode { get; set; }
    public string BusinessModule { get; set; }
    public long BusinessId { get; set; }
    public bool Approved { get; set; }
    public string? Comment { get; set; }
}
```

实现示例：

```csharp
public class LeaveWorkflowHandler : IWorkflowCompletedHandler, ITransient
{
    public string BusinessModule => BusinessModuleConst.Leave;

    public async Task HandleAsync(WorkflowCompletedContext context)
    {
        // 根据 context.Approved 更新业务状态
    }
}
```

## 前端模块

| 目录 | 说明 |
| --- | --- |
| `processDesign` | 流程设计、节点属性、条件配置 |
| `initiateProcess` | 发起自定义表单流程 |
| `pendingTasks` | 我的待办 |
| `completedTasks` | 我的已办 |
| `ccTasks` | 我的抄送 |
| `myInitiatedTasks` | 我发起的流程 |
| `components` | 业务模块详情、审批弹窗、发起弹窗等复用组件 |
| `workflowForm` | 业务模块表单注册和适配层 |

业务模块前端接入以 `Web/src/views/workFlow/workflowForm/README.md` 为准，不再通过散落的硬编码配置维护模块清单。

## 生产约束

- 业务实例编码 `InstanceCode` 已加唯一索引；如果旧环境存在重复数据，需要先清理再执行索引迁移。
- 条件表达式使用失败关闭策略，避免字段缺失、表单为空、表达式错误时误入分支。
- WorkflowCore 启动、注册、审批推进、终止/暂停/恢复失败会向上抛错，避免业务侧看到“假成功”。
- 流程测试接口 `WorkflowTestService` 仅在 Debug 构建中编译；Release 不会暴露匿名测试 API。
- 生产回调接口不建议裸露 `[AllowAnonymous]`；若必须跨服务调用，应增加内部鉴权、签名、网段限制或网关注入凭证。
- 邮件、短信结束通知目前只有策略占位和告警日志；站内消息已实现。

## 验证命令

后端：

```powershell
dotnet build Admin.NET.Plugin.WorkFlow\Admin.NET.Plugin.WorkFlow.csproj -f net8.0 --no-restore
dotnet build Admin.NET.Plugin.WorkFlow\Admin.NET.Plugin.WorkFlow.csproj -f net10.0 --no-restore
```

前端：

```powershell
pnpm -C Web build
```

当前仓库未安装 `vue-tsc`，如需单独类型检查，需要先补齐前端依赖脚本或安装对应开发依赖。
