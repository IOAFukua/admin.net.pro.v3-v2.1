// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 发布工作流输入
/// </summary>
public class RegisterWorkflowInput
{
    /// <summary>
    /// 流程Id
    /// </summary>
    [Required(ErrorMessage = "流程Id不能为空")]
    public long FlowId { get; set; }

    /// <summary>
    /// 流程编码
    /// </summary>
    public string? FlowCode { get; set; }

    /// <summary>
    /// 流程名称
    /// </summary>
    public string? FlowName { get; set; }

    /// <summary>
    /// 流程分类
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// 自定义工作流编码
    /// </summary>
    public string? WorkflowCode { get; set; }

    /// <summary>
    /// WorkflowCore 显示标题
    /// </summary>
    public string? WorkflowName { get; set; }

    /// <summary>
    /// LogicFlow 设计稿
    /// </summary>
    public string? LogicFlowJson { get; set; }

    /// <summary>
    /// WorkflowCore DSL 定义（可选，未提供时使用 LogicFlowJson 作为占位）
    /// </summary>
    public string? DefinitionJson { get; set; }

    /// <summary>
    /// 是否激活
    /// </summary>
    public bool? IsActive { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    public string? Remark { get; set; }
}

/// <summary>
/// 工作流定义分页查询
/// </summary>
public class WorkflowDefinitionPageInput : BasePageInput
{
    /// <summary>
    /// 流程Id
    /// </summary>
    public long? FlowId { get; set; }

    /// <summary>
    /// 流程编码
    /// </summary>
    public string? FlowCode { get; set; }

    /// <summary>
    /// 关键字（名称/备注）
    /// </summary>
    public new string? Keyword { get; set; }

    /// <summary>
    /// 激活状态
    /// </summary>
    public bool? IsActive { get; set; }

    /// <summary>
    /// 只显示最新版本
    /// </summary>
    public bool? OnlyLatest { get; set; } = false;

    /// <summary>
    /// 业务模块名称（用于筛选绑定特定业务模块的流程）
    /// </summary>
    public string? BusinessModule { get; set; }
}

/// <summary>
/// 工作流定义列表查询
/// </summary>
public class WorkflowDefinitionListInput
{
    public long? FlowId { get; set; }

    public string? FlowCode { get; set; }

    public bool? OnlyLatest { get; set; }
}

/// <summary>
/// 定义详情
/// </summary>
public class WorkflowDefinitionDetailInput : BaseIdInput
{
}

/// <summary>
/// 最新版本查询
/// </summary>
public class WorkflowDefinitionLatestInput
{
    [Required(ErrorMessage = "FlowId 与 FlowCode 必须二选一")]
    public long? FlowId { get; set; }

    public string? FlowCode { get; set; }
}

/// <summary>
/// 定义状态调整
/// </summary>
public class WorkflowDefinitionStatusInput : BaseIdInput
{
    public bool IsActive { get; set; }
}

/// <summary>
/// 工作流定义输出
/// </summary>
public class WorkflowDefinitionOutput
{
    public long Id { get; set; }

    public long FlowId { get; set; }

    public string FlowCode { get; set; }

    public string WorkflowCode { get; set; }

    public string FlowName { get; set; }

    public string? Category { get; set; }

    public string? BusinessModule { get; set; }

    public int Version { get; set; }

    public bool IsActive { get; set; }

    public bool IsLatest { get; set; }

    public DateTime? PublishedTime { get; set; }

    public string? LogicFlowJson { get; set; }

    public string DefinitionJson { get; set; }

    public string? Remark { get; set; }
}

/// <summary>
/// 工作流定义简要输出
/// </summary>
public class WorkflowDefinitionSimpleOutput
{
    public long Id { get; set; }

    public string WorkflowCode { get; set; }

    public int Version { get; set; }

    public bool IsLatest { get; set; }
}

/// <summary>
/// 工作流定义删除输入
/// </summary>
public class WorkflowDefinitionDeleteInput : BaseIdInput
{
}