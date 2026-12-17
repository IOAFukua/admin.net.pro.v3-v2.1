---
description: 在 Admin.NET Pro v3 中新增完整业务模块的标准流程
---

# 新建业务模块工作流

## 1. 明确范围

开始实现前确认或从现有需求中提取：

- 模块中文名、实体名和模块名。
- 业务边界、状态流转和主要角色。
- 字段、必填性、长度、查询和列表展示要求。
- 是否包含主子表、附件、业务编号、字典、工作流或外部集成。
- 数据属于平台共享、租户隔离还是组织隔离。
- 默认前端是否为 `Web`，是否真的需要同步其他前端。
- 菜单父级和权限命名。

只有缺少会实质改变数据模型、权限或交互的关键信息时才要求用户确认；能从需求、代码或相邻模块可靠判断的内容直接推进并说明依据。

## 2. 阅读现有上下文

按顺序检查：

1. 根 `AGENTS.md`。
2. `docs/agent/guidelines.md`、`backend.md`、`frontend-web.md`。
3. `docs/modules/INDEX.md` 和同业务域模块文档。
4. 最相似的实体、DTO、Service、页面和 API。
5. `Admin.NET.Application/Configuration/CodeGen.json`。
6. `Admin.NET.Web.Entry/wwwroot/template/` 当前代码生成模板。
7. 已有插件，确认没有重复能力。

## 3. 决定模块归属

- 普通业务：`Admin.NET.Application`。
- 系统账号、角色、组织、菜单、字典、文件等基础设施：`Admin.NET.Core`。
- 具有独立领域、依赖或可插拔边界：现有插件或新的 `Admin.NET.Plugin.{Name}`。

不要因为模块较大就自动放入插件，也不要把业务特例放入 Core。

## 4. 选择实现方式

优先评估 v3 代码生成器是否覆盖需求：

- 简单单表、树表、主从表等标准场景可从代码生成器起步。
- 复杂状态机、外部集成、特殊权限或聚合写入需要在生成结果上显式设计。
- 生成后逐项检查硬删除、权限值、API 调用方式、实体基类、DTO 暴露字段和弹窗实现。
- 不直接修改 `src/api-services/` 生成文件。

## 5. 后端交付

普通 CRUD 通常包含：

```text
Admin.NET.Application/
├── Entity/{EntityName}.cs
└── Service/{ModuleName}/
    ├── {ModuleName}Service.cs
    └── Dto/
        ├── {ModuleName}Input.cs
        └── {ModuleName}Output.cs
```

检查项：

- 实体基类符合软删除、租户和组织数据权限要求。
- Service 使用 `IDynamicApiController, ITransient`。
- 仓储通过 `SqlSugarRepository<TEntity>` 构造注入。
- `Page`、`Detail`、`Add`、`Update`、`Delete` 的 HTTP 和路由名明确。
- 分页使用 `WhereIF`、`OrderBuilder`、`ToPagedListAsync`。
- 更新保护状态、租户、组织和审计字段。
- 普通业务删除使用软删除；批量删除同步检查。
- 主子表和状态推进按需使用事务。
- 后端授权和数据权限独立于前端按钮。

## 6. 前端交付

默认 `Web` 结构：

```text
Web/src/
├── api/                         # 需要手写包装时
└── views/{业务目录}/{moduleName}/
    ├── index.vue
    └── component/
        └── edit{EntityName}Dialog.vue
```

检查项：

- 列表沿用 `vxe-grid` 和 `useVxeTable`。
- API 调用方式与相邻模块一致，生成客户端不手改。
- 查询、分页、排序和接口字段一致。
- 字典使用 `g-sys-dict`。
- 权限使用 v3 当前 `module/action` 格式并与菜单精确一致。
- 当前使用 `el-dialog`；没有迁移公共组件前不引用 `AppDialog`。
- 表单校验、loading、防重复提交和取消行为完整。
- 未明确要求时不修改其他前端。

## 7. 数据库、菜单和字典

- 先确认实际数据库类型、命名策略、表结构和主键方式。
- 根据项目部署策略决定使用 CodeFirst、种子数据或 SQL 草案，不混用未经确认的旧项目方案。
- 菜单和权限先查询父级、现有路由和重复权限。
- 字典先查询现有编码；只有需要额外业务字段时才新建独立表。
- SQL 只形成审阅草案，不自动执行；要求见 `docs/sql/README.md`。

## 8. 文档

- 使用 `docs/agent/templates/module-context.md` 新建或更新模块文档。
- 同步维护 `docs/modules/INDEX.md`。
- 只记录代码和配置已经存在的事实；计划能力进入“当前缺口/待办”。

## 9. 最终静态检查

- [ ] 模块边界和实体基类正确。
- [ ] 代码生成结果已检查硬删除和权限格式。
- [ ] API 路由以实际配置或生成客户端为准。
- [ ] 后端权限和数据范围已实现。
- [ ] 前端未手改生成客户端。
- [ ] 菜单、权限、字典和 SQL 口径一致。
- [ ] 模块文档和索引已更新。
- [ ] 未把静态检查描述成构建或联调通过。
- [ ] 构建、启动、数据库等命令仅在用户明确确认后执行。

