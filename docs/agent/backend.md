# Admin.NET Pro v3 后端开发规范

本文档以 v3 当前代码为事实基线，适用于 `Admin.NET/` 下的后端开发。

## 一、技术与目录基线

- 目标框架：`net8.0;net10.0`。
- Web 框架：Furion 动态 WebAPI。
- ORM：SqlSugar。
- 普通业务项目：`Admin.NET.Application`。
- 系统基础设施：`Admin.NET.Core`。
- 插件目录：`Admin.NET/Plugins/Admin.NET.Plugin.{Name}`。

普通业务默认结构：

```text
Admin.NET.Application/
├── Entity/{EntityName}.cs
└── Service/{ModuleName}/
    ├── {ModuleName}Service.cs
    └── Dto/
        ├── {ModuleName}Input.cs
        └── {ModuleName}Output.cs
```

使用代码生成器时，以 `Admin.NET.Application/Configuration/CodeGen.json` 和 `Admin.NET.Web.Entry/wwwroot/template/` 的当前配置为准。

## 二、实体基类

v3 当前基类定义在 `Admin.NET.Core/Entity/EntityBase.cs`：

| 基类 | 主要能力 | 常见场景 |
|---|---|---|
| `EntityBaseId` | 雪花 `Id` | 无审计需求的纯关联或特殊实体 |
| `EntityBase` | 审计、软删除、`DeleteTime` | 全局业务配置、普通配置表 |
| `EntityBaseData` | `EntityBase` + 创建机构数据权限 | 按组织范围隔离的业务数据 |
| `EntityBaseUpdateData` | `EntityBaseData` + 修改机构信息 | 需要记录修改机构的数据 |
| `EntityTenant` | `EntityBase` + 租户过滤 | 租户级配置或业务数据 |
| `EntityTenantId` | `EntityBaseId` + 租户过滤 | 轻量租户关联表 |
| `EntityTenantOrgId` | `EntityBaseId` + `TenantOrgId` | 轻量租户机构关联实体 |
| `EntityTenantOrg` | `EntityBase` + `TenantOrgId` | 带审计的租户机构实体 |
| `EntityTenantBaseData` | `EntityBaseData` + 租户过滤 | 同时需要组织与租户隔离的业务数据 |

选择基类前确认：

- 是否需要软删除和审计。
- 数据是平台共享、租户隔离还是组织隔离。
- 是否需要记录创建机构或修改机构。
- 是否属于父表管理的纯关联数据。

不要重复定义基类已有字段。

### 代码生成限制

当前 `CodeGen.json` 的 `BaseEntityNames` 尚未登记 `EntityBaseUpdateData`、`EntityTenantOrgId`、`EntityTenantOrg`，其 `EntityBaseColumn` 也未包含 `DeleteTime` 等全部基类字段。使用这些基类前，应先决定是手工维护实体，还是单独完善代码生成配置并评估影响；不得假设生成器已完整支持。

## 三、实体定义

- 实体使用 `[SugarTable(null, "中文表描述")]`，让框架按当前数据库配置处理表名。
- 字段使用 `[SugarColumn(ColumnDescription = "中文字段说明")]`。
- 字符串明确合理的 `Length`；大文本使用适合当前数据库的 CodeFirst 大文本配置。
- DTO 校验长度与实体长度保持一致。
- 必填性同时考虑 CLR 可空类型、数据库可空性和 DTO 校验，不只依赖一个注解。
- 导航属性、唯一索引和多字段约束必须依据真实查询和数据一致性需求设置。
- 新增实体前确认目标环境是否启用 `EnableInitTable`；无论是否启用，都不自动执行建表或迁移。

## 四、Service 与动态 API

普通业务 Service：

```csharp
[ApiDescriptionSettings(ApplicationConst.GroupName, Order = 100)]
public class ExampleService : IDynamicApiController, ITransient
{
    private readonly SqlSugarRepository<Example> _exampleRep;

    public ExampleService(SqlSugarRepository<Example> exampleRep)
    {
        _exampleRep = exampleRep;
    }
}
```

- 仓储通过构造函数注入。
- 每个公开动作使用 `[DisplayName("中文名称")]`。
- HTTP 方法和动作名显式标注，例如 `[ApiDescriptionSettings(Name = "Page"), HttpPost]`。
- 非标准动作使用稳定业务语义命名，不依赖 `Get`、`Post` 等方法名前缀推断最终路由。
- 复杂主子表写入、状态推进或多仓储更新根据一致性要求使用事务。

### 标准 CRUD

| 动作 | 后端方法 | HTTP | 说明 |
|---|---|---|---|
| 分页 | `Page` | POST | 返回 `SqlSugarPagedList<TOutput>` |
| 详情 | `Detail` | GET | 参数使用 `[FromQuery]` |
| 新增 | `Add` | POST | 返回主键或明确结果 |
| 更新 | `Update` | POST | 保护状态和审计字段 |
| 删除 | `Delete` | POST | 普通业务默认软删除 |

v3 当前动态 API 设置为 `AsLowerCamelCase=true`、`KeepVerb=false`、`KeepName=false`。前端 URL 必须以 Swagger、生成客户端或实际路由配置为准，不根据 C# 方法名自行猜测。

## 五、查询与 DTO

分页查询优先沿用 v3 模板：

```csharp
return await _exampleRep.AsQueryable()
    .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.Name.Contains(input.Keyword))
    .Select<PageExampleOutput>()
    .OrderBuilder(input)
    .ToPagedListAsync(input.Page, input.PageSize);
```

- 动态条件使用 `WhereIF`。
- 分页排序使用 `OrderBuilder(input)`。
- 输出 DTO 只暴露调用方需要的字段，不为省事直接返回包含内部字段或导航对象的实体。
- Input 与 Output 按模块集中在 `Service/{ModuleName}/Dto/`，命名沿用相邻模块和代码生成器。
- 查询字段、排序字段和时间范围应能映射到确定的数据库表达式，避免无法翻译的客户端逻辑。

## 六、新增、更新与删除

- 新增可使用 `input.Adapt<TEntity>()`，但插入前仍需处理业务编号、状态、唯一性和关联数据。
- 更新先读取原实体，再显式更新允许修改的业务字段；只有确认不会覆盖状态、租户、组织和审计字段时才使用批量复制。
- 唯一性校验要覆盖新增和更新场景，并考虑软删除数据是否允许复用。
- 主子表删除要明确软删除、历史保留和引用保护策略。

### 软删除差异

普通业务实体继承 `EntityBase` 及其子类时，默认使用 `FakeDeleteAsync`。v3 当前 `service_Service.cs.vm` 默认生成 `DeleteAsync` 硬删除，因此：

1. 使用生成代码后必须检查单条删除和批量删除。
2. 业务模块通常改为 `FakeDeleteAsync`。
3. 确有法规、临时数据或纯关联清理需求时才保留硬删除，并在模块文档中说明。
4. 后续若修改代码生成模板，需要单独评估所有生成场景，不在普通业务任务中顺手修改。

## 七、审计字段与过滤器

SqlSugar AOP 当前行为：

- 插入时无用户上下文也会生成长整型主键并填充 `CreateTime`。
- `CreateUserId`、`CreateUserName`、`CreateOrgId`、`CreateOrgName`、`TenantId` 等依赖 `App.User` Claims。
- 更新时填充 `UpdateTime`；用户和机构更新字段依赖 `App.User`。
- 非超级管理员默认应用软删除过滤器；租户和组织过滤器取决于当前用户上下文和数据范围。

匿名回调、Job 和系统间调用中：

- 写入前显式确认审计身份、租户和组织来源，不能伪造当前用户。
- 跨组织只在授权成立时清除 `IOrgIdFilter`。
- 跨租户只在系统级授权成立时使用 `IgnoreTenant()` 或清除 `ITenantIdFilter`。
- `ClearFilter()` 会连软删除过滤一起清除，只能用于明确需要读取已删除数据的管理或恢复场景。
- 不把“无 `App.User`”等同于“可以查看全部数据”。

## 八、插件开发

- 插件通常包含 `Configuration`、`Const`、`Entity`、`Enum`、`Option`、`SeedData`、`Service`、`Utils`、`GlobalUsings.cs`、`Startup.cs` 等；按真实需要选择目录，不为对齐模板创建空目录。
- 插件引用必须显式加入需要加载它的项目；目录存在不代表运行时已引用。
- 外部系统调用通过适配器或有业务含义的接口隔离，配置使用 Options，不在 Service 中硬编码地址和密钥。
- 事件、Job、回调和消息消费必须考虑幂等、重试、重复投递、事务边界和可观测性。
- 优先扩展现有插件，不创建功能重叠的新插件。

## 九、日志与异常

- 业务校验使用项目现有的 `Oops` 异常模式，错误信息使用中文且可操作。
- 使用 `ILogger<T>` 结构化记录关键标识，例如 `{BusinessId}`，不使用字符串拼接。
- 不记录密码、Token、完整身份证件、密钥、原始文件内容等敏感信息。
- 外部调用失败要保留可定位的系统、动作、请求标识和错误类型；不要把真实密钥或完整敏感报文写入日志。
