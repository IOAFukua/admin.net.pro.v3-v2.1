// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 流程基础输入
/// </summary>
public class WorkflowFlowBaseInput
{
    /// <summary>
    /// 流程编码
    /// </summary>
    [MaxLength(32)]
    public virtual string? Code { get; set; }

    /// <summary>
    /// 流程名称
    /// </summary>
    [Required(ErrorMessage = "流程名称不能为空")]
    [MaxLength(64)]
    public virtual string Name { get; set; }

    /// <summary>
    /// 分类
    /// </summary>
    [MaxLength(32)]
    public virtual string? Category { get; set; }

    /// <summary>
    /// 图标
    /// </summary>
    [MaxLength(64)]
    public virtual string? Icon { get; set; }

    /// <summary>
    /// 表单Id
    /// </summary>
    public virtual long? FormId { get; set; }

    /// <summary>
    /// 表单编码
    /// </summary>
    [MaxLength(64)]
    public virtual string? FormCode { get; set; }

    /// <summary>
    /// 表单类型：0-自定义表单, 1-业务模块表单
    /// </summary>
    public virtual FormTypeEnum FormType { get; set; } = FormTypeEnum.Custom;

    /// <summary>
    /// 业务模块名称（当FormType为BusinessModule时使用）
    /// </summary>
    [MaxLength(64)]
    public virtual string? BusinessModule { get; set; }

    /// <summary>
    /// 表单设计 JSON（LogicFlow 设计器输出）
    /// </summary>
    public virtual string? FormJson { get; set; }

    /// <summary>
    /// 流程设计 JSON（LogicFlow 设计器输出）
    /// </summary>
    public virtual string? FlowJson { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public virtual int Status { get; set; } = 1;

    /// <summary>
    /// 备注
    /// </summary>
    [MaxLength(256)]
    public virtual string? Remark { get; set; }
}

/// <summary>
/// 流程分页查询
/// </summary>
public class WorkflowFlowPageInput : BasePageInput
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
    /// 状态
    /// </summary>
    public int? Status { get; set; }
}

/// <summary>
/// 流程列表查询
/// </summary>
public class WorkflowFlowListInput
{
    /// <summary>
    /// 分类
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int? Status { get; set; }
}

/// <summary>
/// 流程详情
/// </summary>
public class WorkflowFlowDetailInput : BaseIdInput
{
}

/// <summary>
/// 新建流程
/// </summary>
public class CreateWorkflowFlowInput : WorkflowFlowBaseInput
{
}

/// <summary>
/// 更新流程
/// </summary>
public class UpdateWorkflowFlowInput : WorkflowFlowBaseInput
{
    /// <summary>
    /// 主键
    /// </summary>
    [Required(ErrorMessage = "流程Id不能为空")]
    public long Id { get; set; }
}

/// <summary>
/// 设计稿保存
/// </summary>
public class WorkflowFlowDesignInput : BaseIdInput
{
    /// <summary>
    /// 表单 JSON
    /// </summary>
    public string? FormJson { get; set; }

    /// <summary>
    /// 流程 JSON
    /// </summary>
    public string? FlowJson { get; set; }

    /// <summary>
    /// 表单 Id
    /// </summary>
    public long? FormId { get; set; }

    /// <summary>
    /// 表单编码
    /// </summary>
    public string? FormCode { get; set; }
}

/// <summary>
/// 删除流程
/// </summary>
public class DeleteWorkflowFlowInput : BaseIdInput
{
    /// <summary>
    /// 是否强制删除（将同时删除所有发布版本）
    /// </summary>
    public bool ForceDelete { get; set; } = false;
}

/// <summary>
/// 流程状态调整
/// </summary>
public class WorkflowFlowStatusInput : BaseIdInput
{
    /// <summary>
    /// 状态
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 流程输出
/// </summary>
public class WorkflowFlowOutput
{
    public long Id { get; set; }

    public string? Code { get; set; }

    public string Name { get; set; }

    public string? Category { get; set; }

    public string? Icon { get; set; }

    public long? FormId { get; set; }

    public string? FormCode { get; set; }

    public string? FormName { get; set; }

    public FormTypeEnum FormType { get; set; } = FormTypeEnum.Custom;

    public string? BusinessModule { get; set; }

    public int? FormVersion { get; set; }

    public bool? IsFormPublished { get; set; }

    public string? FormJson { get; set; }

    public string? FlowJson { get; set; }

    public int Status { get; set; }

    public string? Remark { get; set; }

    public long? LatestDefinitionId { get; set; }

    public int? LatestVersion { get; set; }

    public DateTime? LatestPublishedTime { get; set; }

    public DateTime CreateTime { get; set; }
}

/// <summary>
/// 流程下拉数据
/// </summary>
public class WorkflowFlowOptionOutput
{
    public long Id { get; set; }

    public string? Code { get; set; }

    public string Name { get; set; }

    public string? Category { get; set; }
}