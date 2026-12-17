# 文档插件

Admin.NET 文档管理插件，提供文档上传、分类、标签、权限、分享、预览、版本、回收站和统计能力。

## 功能特性

- 文档上传、下载、预览、编辑、删除、恢复和彻底删除。
- 分类树管理、标签管理、标签筛选和分类统计。
- 文档级权限管理，支持按用户、部门、角色授权。
- 分享链接管理，支持分享码、密码、有效期和公开访问校验。
- 版本管理和操作日志。
- 统计报表。

## 目录结构

```text
Admin.NET.Plugin.Document/
├── Configuration/          # Document.json 配置
├── Const/                  # 常量
├── doc/                    # 最终交付文档
├── Entity/                 # 实体
├── Enum/                   # 枚举
├── Option/                 # 配置绑定模型
├── SeedData/               # 菜单和默认分类种子数据
├── Service/                # 动态 API 和 DTO
└── Utils/                  # 文件类型、大小、命名工具
```

对应前端目录：

```text
Web/src/views/document/
Web/src/api-services/document/
```

## 文档

- [文档插件使用说明](./doc/README.md)
- [集成部署指南](./doc/集成部署指南.md)
- [权限机制说明](./doc/权限机制说明.md)

## 快速验证

1. 后端启动后访问 Swagger，确认存在 `Document` 分组。
2. 数据库开启表初始化和增量表更新后，确认文档相关表已创建。
3. 开启种子数据后，确认出现 `文档管理` 菜单。
4. 角色管理中给目标角色分配文档菜单和按钮权限。
5. 前端确认已复制 `views/document` 和 `api-services/document`。

## 配置入口

配置文件：

```text
Configuration/Document.json
```

主要配置：

- `Document.preUrl`：预览服务地址，保留给预览服务扩展。
- `Document.Naming.NumberPrefix`：文档编号前缀，默认 `DOC`。
- `Document.Naming.NumberRule`：文档编号规则。
- `Document.Storage.BasePath`：文档存储基础路径，默认 `document`。
- `Document.Storage.UseCategoryPath`：是否追加分类编码路径。
- `Document.Storage.UseDatePath`：是否追加年月日路径。

详细集成步骤见 [集成部署指南](./doc/集成部署指南.md)。
