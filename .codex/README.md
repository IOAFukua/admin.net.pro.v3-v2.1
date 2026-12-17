# 项目 Codex 配置边界

- 持久的仓库开发规范放在根 `AGENTS.md` 和 `docs/agent/`。
- `.codex/config.toml` 属于受信任仓库的 Codex 项目设置，可包含本机 MCP、Hook、模型或执行环境配置；当前仓库不提交实际配置。
- 本机绝对路径、数据库连接串、Token、密码和其他密钥不得提交到 Git。
- 不从旧仓库复制 `.codex/config.toml`、备份、日志或页面截图。
- 如未来需要共享项目配置，应单独审阅并保证无密钥、无个人目录、无环境专属连接信息，再调整 `.gitignore`。

当前 `.gitignore` 仅保留本说明文件，其余 `.codex` 内容均视为本机私有文件。

