# Admin.NET 后端 Agent 说明

本目录适用仓库根 `AGENTS.md`，并补充以下后端规则。

## 必读

- `../docs/agent/guidelines.md`
- `../docs/agent/backend.md`
- `../docs/modules/INDEX.md`
- 当前模块文档

## 目录边界

- 普通业务代码默认进入 `Admin.NET.Application`。
- `Admin.NET.Core` 只承载系统级能力和真正的框架基础设施。
- 插件开发先检查 `Plugins/` 中已有 Ai、DataApproval、DingTalk、Document、GoView、K3Cloud、PaddleOCR、ReZero、WorkFlow、WorkWeixin 等插件，避免重复建设。
- 修改公共基类、SqlSugar AOP、过滤器、代码生成器或模板前，先评估所有现有实体和生成代码的兼容性。

## 实施要求

- 新增实体、DTO 或 Service 前先阅读相邻实现和 v3 代码生成模板。
- 常规业务删除默认采用软删除；当前生成模板默认硬删除，使用生成代码时必须逐处复核。
- 数据权限、跨租户和清除过滤器属于安全敏感操作，必须使用最小范围的过滤器清除并说明业务授权依据。
- 不在配置、日志、文档、测试数据中写入真实密钥和连接密码。
- 未经用户当前对话明确确认，不运行 `dotnet build`、服务启动、发布或数据库迁移命令。

