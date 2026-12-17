# Web 前端 Agent 说明

本目录是 v3 默认管理端，适用仓库根 `AGENTS.md`，并补充以下规则。

## 必读

- `../docs/agent/guidelines.md`
- `../docs/agent/frontend-web.md`
- `../docs/modules/INDEX.md`
- 当前模块文档

## 实施要求

- 使用 pnpm；不要在本目录生成或提交 npm 的 `package-lock.json`。
- 主列表优先沿用当前代码生成模板的 `vxe-grid` 和 `useVxeTable`。
- `src/api-services/` 是生成客户端目录，不直接手工修改；根据模块现有模式使用生成客户端或 `src/api/` 包装层。
- 权限值与菜单/API 返回值精确一致；v3 当前生成约定为 `module/action`。
- 当前标准弹窗仍为 `el-dialog`；不得在未迁移公共组件的情况下引用旧仓库 `AppDialog`。
- 默认只修改 `Web`。除非任务明确要求，不同步修改 `Web_Artd`、`Web_Desktop`、`App` 或 `GoView`。
- 未经用户当前对话明确确认，不运行 `pnpm dev`、`pnpm build`、部署或前端服务启动命令。

