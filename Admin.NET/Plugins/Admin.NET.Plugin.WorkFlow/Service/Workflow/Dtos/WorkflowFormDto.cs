// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 表单分页查询
/// </summary>
public class WorkflowFormPageInput : BasePageInput
{
    /// <summary>
    /// 关键字（名称/编码）
    /// </summary>
    public new string? Keyword { get; set; }

    /// <summary>
    /// 分类
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// 发布状态
    /// </summary>
    public bool? IsPublished { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int? Status { get; set; }
}

/// <summary>
/// 表单基础输入
/// </summary>
public class WorkflowFormBaseInput
{
    /// <summary>
    /// 表单名称
    /// </summary>
    [Required(ErrorMessage = "表单名称不能为空")]
    [MaxLength(64)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 表单编码
    /// </summary>
    [MaxLength(64)]
    public string? Code { get; set; }

    /// <summary>
    /// 表单分类
    /// </summary>
    [MaxLength(32)]
    public string? Category { get; set; }

    /// <summary>
    /// 表单描述
    /// </summary>
    [MaxLength(256)]
    public string? Description { get; set; }

    /// <summary>
    /// 图标
    /// </summary>
    [MaxLength(64)]
    public string? Icon { get; set; }

    /// <summary>
    /// 状态（0-禁用，1-启用）
    /// </summary>
    public int Status { get; set; } = 1;

    /// <summary>
    /// 备注
    /// </summary>
    [MaxLength(512)]
    public string? Remark { get; set; }
}

public class CreateWorkflowFormInput : WorkflowFormBaseInput
{
}

public class UpdateWorkflowFormInput : WorkflowFormBaseInput
{
    [Required(ErrorMessage = "表单Id不能为空")]
    public long Id { get; set; }
}

public class DeleteWorkflowFormInput
{
    public long Id { get; set; }
}

public class WorkflowFormDetailInput
{
    public long Id { get; set; }
}

public class WorkflowFormOutput
{
    public long Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Category { get; set; }

    public string? Description { get; set; }

    public string? Icon { get; set; }

    public int Version { get; set; }

    public bool IsPublished { get; set; }

    public DateTime? PublishedTime { get; set; }

    public int Status { get; set; }

    public string? Remark { get; set; }

    public string? SchemaJson { get; set; }

    public string? UiSchemaJson { get; set; }

    public string? RuleJson { get; set; }

    public DateTime CreateTime { get; set; }

    public DateTime? UpdateTime { get; set; }
}

public class WorkflowFormOptionOutput
{
    public long Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Version { get; set; }

    public bool IsPublished { get; set; }
}

public class WorkflowFormListInput
{
    public bool? IsPublished { get; set; }

    public int? Status { get; set; }
}

public class WorkflowFormDesignInput
{
    [Required]
    public long Id { get; set; }

    public string? SchemaJson { get; set; }

    public string? UiSchemaJson { get; set; }

    public string? RuleJson { get; set; }
}

public class PublishWorkflowFormInput
{
    [Required]
    public long Id { get; set; }

    public string? Remark { get; set; }
}

/// <summary>
/// 表单状态更新
/// </summary>
public class WorkflowFormStatusInput
{
    [Required]
    public long Id { get; set; }

    public int Status { get; set; }

    public string? Remark { get; set; }
}