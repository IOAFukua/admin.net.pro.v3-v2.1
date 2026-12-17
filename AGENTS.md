# Admin.NET Pro v3 Agent 开发说明

本仓库是基于 Admin.NET Pro v3 的业务开发基线。后端采用 .NET、Furion、SqlSugar，默认管理端采用 Vue 3、Element Plus、Vite 和 vxe-table。本文件是 Codex 及其他通用编码 Agent 的仓库级入口。

## 必读上下文

修改代码前按任务范围读取：

1. `docs/agent/guidelines.md`：跨目录通用规范和事实裁决规则。
2. 后端任务读取 `docs/agent/backend.md`；`Admin.NET/` 下任务还会应用 `Admin.NET/AGENTS.md`。
3. 默认 Web 前端任务读取 `docs/agent/frontend-web.md`；`Web/` 下任务还会应用 `Web/AGENTS.md`。
4. `docs/modules/INDEX.md`：已登记模块、核心文件、集成边界和待办。
5. 当前模块对应的 `docs/modules/{模块名}.md`；没有模块文档时先核对代码事实，再按模板补建。

新增完整模块或实体时，还要读取：

- `docs/agent/workflows/new-module.md`
- `docs/agent/workflows/new-entity.md`
- `docs/agent/templates/module-context.md`

## v3 基线事实

- 后端目标框架为 `net8.0;net10.0`。
- ORM 使用 SqlSugar，不引入 EF Core。
- 默认代码生成前端根目录为 `Web`；`Web_Artd`、`Web_Desktop`、`App`、`GoView` 是独立前端，只有任务明确涉及时才修改。
- `Web` 使用 pnpm，当前要求 Node.js 22 及以上。
- 普通业务默认放在 `Admin.NET/Admin.NET.Application`。
- 系统级实体、服务和基础设施放在 `Admin.NET/Admin.NET.Core`。
- 只有存在清晰的独立部署、依赖或领域边界时，才放入 `Admin.NET/Plugins/Admin.NET.Plugin.{Name}`；新增前先检查现有插件是否已有同类能力。
- 模块事实文档放在 `docs/modules/`，数据库变更草案放在 `docs/sql/`。

## 开发边界

- 业务 Service 使用 `IDynamicApiController` 和 Furion 生命周期接口，例如 `ITransient`。
- 普通仓储通过构造函数注入 `SqlSugarRepository<TEntity>`，不为常规 CRUD 新增传统 Controller、通用 `BaseService<T>` 或空壳 Repository 接口。
- v3 动态 API、代码生成、权限、前端组件等细节以仓库当前代码和模板为准，不照搬旧版本经验。
- 修改框架核心、代码生成模板或公共组件时，必须说明对现有模块和后续生成代码的影响。
- 不把需求目标、示例代码或旧仓库能力写成当前已完成功能。

## 文档维护

- 功能变更完成后同步更新对应模块文档。
- 模块状态、核心文件、SQL、权限、字典、集成边界或待办变化时，同步更新 `docs/modules/INDEX.md`。
- 不新建零散的“开发完成说明”；优先更新模块事实文档。
- 能被两个以上模块复用的新约定，维护到 `docs/agent/`，不要只写在单一模块文档中。

## 操作与验证限制

- 默认使用中文沟通、文档、页面提示和新增注释；代码标识符、API、配置键和错误原文保持原样。
- 未经用户在当前对话明确确认，不执行构建、打包、发布、部署、启动服务、运行容器或数据库迁移命令。
- 包括但不限于 `dotnet build`、`pnpm build`、`pnpm dev`、`npm run build`、`docker build`、`docker compose up`、`publish`、`deploy` 和迁移脚本。
- 默认只做静态检查、差异检查和针对性代码审阅；需要运行命令验证时，先说明具体命令、必要性和影响并等待确认。
- 不自动执行数据库写操作。DDL、菜单、权限和字典变更先形成可审阅草案。
- 无法完成验证时，必须说明原因、未覆盖范围和剩余风险。

