---
description: 在 Admin.NET Pro v3 中新增实体的基类、字段、数据权限和数据库检查流程
---

# 新建实体工作流

## 1. 确认数据边界

明确实体是否需要：

- 审计字段和软删除。
- 租户隔离。
- 创建机构数据权限。
- 修改机构记录。
- 仅作为父表管理的关联或明细。

不要仅按表名或相邻实体猜测数据权限。

## 2. 选择基类

| 场景 | 常用基类 |
|---|---|
| 纯主键关联，无审计 | `EntityBaseId` |
| 共享配置或普通配置 | `EntityBase` |
| 按创建机构控制的业务数据 | `EntityBaseData` |
| 还需记录修改机构 | `EntityBaseUpdateData` |
| 租户级配置或业务数据 | `EntityTenant` |
| 轻量租户关联 | `EntityTenantId` |
| 租户机构实体 | `EntityTenantOrgId` / `EntityTenantOrg` |
| 租户与组织双重隔离 | `EntityTenantBaseData` |

具体字段和过滤器见 `docs/agent/backend.md`。

注意：当前 `CodeGen.json` 尚未登记全部 v3 新基类。选择 `EntityBaseUpdateData`、`EntityTenantOrgId` 或 `EntityTenantOrg` 时，不得假设代码生成器能正确排除全部基类字段。

## 3. 定义实体

普通业务实体默认位于：

```text
Admin.NET/Admin.NET.Application/Entity/{EntityName}.cs
```

基本模板：

```csharp
namespace Admin.NET.Application;

/// <summary>
/// 实体中文说明
/// </summary>
[SugarTable(null, "实体中文说明")]
public class Example : EntityBase
{
    /// <summary>
    /// 名称
    /// </summary>
    [SugarColumn(ColumnDescription = "名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }
}
```

检查：

- [ ] 未重复定义 `Id`、审计、软删除、租户或机构字段。
- [ ] 表和字段具有准确中文说明。
- [ ] 字符串长度与 DTO 校验一致。
- [ ] 可空性符合业务与数据库要求。
- [ ] 大文本、精度、索引、唯一性和导航关系有明确依据。
- [ ] 敏感字段不会通过默认 DTO、日志或序列化意外暴露。

## 4. 无用户上下文

如果实体会在回调、Job 或系统间调用中写入：

- 明确审计身份、租户和机构从哪里获得。
- 手动赋值依赖用户 Claims 的字段。
- 读取跨组织或跨租户数据前完成业务授权，并只清除需要的过滤器。
- 不因没有 `App.User` 就清除全部过滤器。

## 5. 数据库交付

- 检查实际 `DbType`、`EnableUnderLine`、`EnableInitTable` 和现有表结构。
- 不自动执行 CodeFirst、DDL 或迁移。
- 需要 SQL 时，按 `docs/sql/README.md` 提供检查、变更、验证和回滚草案。
- 实体加入代码生成流程时，同步确认 `CodeGen.json` 的程序集、基类和基类字段配置。

## 6. 后续文件

如果用户需要完整 CRUD，继续执行 `new-module.md`，创建 DTO、Service、页面、API、菜单权限、字典与模块文档；不要为了“完整示例”生成没有真实需求的文件。
