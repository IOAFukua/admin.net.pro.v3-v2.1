# 模块开发上下文索引

本文档是 v3 仓库模块状态、核心文件、数据边界和已知缺口的索引。模块是否完成以代码事实和对应模块文档为准。

> 最后更新：2026-07-16

## 一、当前模块文档

| 模块 | 文档 | 状态 | 说明 |
|---|---|---|---|
| 平台支撑能力 | `docs/modules/平台支撑能力.md` | 基线已盘点 | 记录 v3 框架能力、代码生成现状和旧仓库候选能力 |

当前尚未登记正式业务模块。新增业务模块时使用 `docs/agent/templates/module-context.md` 创建文档并更新本索引，不提前为计划模块编造文件和完成状态。

## 二、项目边界速查

| 范围 | 核心路径 | 说明 |
|---|---|---|
| 普通业务 | `Admin.NET/Admin.NET.Application` | 默认业务实体、Service、DTO、配置和种子数据 |
| 系统核心 | `Admin.NET/Admin.NET.Core` | 系统实体、服务、SqlSugar、过滤器、基础设施 |
| 插件 | `Admin.NET/Plugins` | 独立领域或可插拔能力 |
| 默认管理端 | `Web` | v3 代码生成器默认前端根目录 |
| 其他前端 | `Web_Artd`、`Web_Desktop`、`App`、`GoView` | 按任务明确范围独立维护 |
| Agent 规范 | `docs/agent` | 通用规范、后端/前端规则和工作流 |
| 数据库草案 | `docs/sql` | 表、菜单、权限、字典等可审阅脚本 |

## 三、插件基线

`Admin.NET/Plugins` 当前包含：

- `Admin.NET.Plugin.Ai`
- `Admin.NET.Plugin.DataApproval`
- `Admin.NET.Plugin.DingTalk`
- `Admin.NET.Plugin.Document`
- `Admin.NET.Plugin.GoView`
- `Admin.NET.Plugin.K3Cloud`
- `Admin.NET.Plugin.PaddleOCR`
- `Admin.NET.Plugin.ReZero`
- `Admin.NET.Plugin.WorkFlow`
- `Admin.NET.Plugin.WorkWeixin`

目录存在不代表某启动项目已经引用或启用。开发前还要检查 `.csproj`、`Startup.cs`、配置和前端是否实际接入。

## 四、当前统一决策

| 主题 | 当前口径 |
|---|---|
| 后端目标框架 | `net8.0;net10.0` |
| ORM | SqlSugar |
| 普通业务归属 | `Admin.NET.Application` |
| 默认前端 | `Web` |
| 前端包管理 | pnpm |
| 新业务权限格式 | 延续 v3 代码生成器的 `module/action` |
| 普通业务删除 | 默认软删除，但当前代码生成模板需人工复核 |
| 标准弹窗 | 当前为 `el-dialog`，未迁移旧项目 `AppDialog` |
| 数据库方言 | 不固定；按实际环境配置判断 |
| 数据库执行 | 未经用户明确确认不执行写库和迁移 |

## 五、数据库与 SQL

- 基础 `Database.json` 默认示例为 SQLite，且 `EnableUnderLine=false`；实际部署可能被环境配置覆盖。
- `Database.Development.json` 属于本地配置且已被 Git 忽略，不作为共享事实源，也不得记录真实密码。
- SQL 草案要求见 `docs/sql/README.md`。
- 新模块文档必须记录使用 CodeFirst、种子数据还是人工 SQL，不得只写“已建表”而没有证据。

## 六、当前关键缺口

- 代码生成器默认生成硬删除，与普通业务软删除规则不一致。
- 实体基类已经增加 `EntityBaseUpdateData`、`EntityTenantOrgId`、`EntityTenantOrg`，但 `CodeGen.json` 尚未登记，现有基类字段清单也未包含 `DeleteTime` 等全部字段。
- 旧仓库的 `AppDialog`、文件 `data_id + file_type` 细分绑定、通用业务操作日志、级联数据、用户名称格式化工具等尚未迁入。
- `.codex` 当前没有可共享的无密钥项目配置；本轮只建立本地配置边界。

## 七、模块登记要求

新增或迭代模块时，在索引中维护：

- 当前状态和模块文档。
- 后端、前端和插件归属。
- 数据库表、SQL 和数据权限。
- 菜单、按钮权限和字典依赖。
- 外部集成的真实接入状态。
- 已完成的静态、构建、接口、页面和数据库验证。
- 当前缺口、禁止事项和后续待办。
