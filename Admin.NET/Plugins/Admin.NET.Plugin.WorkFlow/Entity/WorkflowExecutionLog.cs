// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流执行日志表 - 记录工作流的执行历史
/// </summary>
[SugarTable("WorkFlowExecutionLog", "工作流-执行日志表")]
[SugarIndex("i_{table}_inst", nameof(InstanceId), OrderByType.Asc, nameof(CreateTime), OrderByType.Desc)]
[SugarIndex("i_{table}_ic", nameof(InstanceCode), OrderByType.Asc, nameof(CreateTime), OrderByType.Desc)]
[IncreTable]
public class WorkflowExecutionLog : EntityTenant
{
    /// <summary>
    /// 关联的工作流实例ID
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流实例ID")]
    [Required]
    public long InstanceId { get; set; }

    /// <summary>
    /// WorkflowCore 实例编码
    /// </summary>
    [SugarColumn(ColumnDescription = "实例编码", Length = 64)]
    [MaxLength(64)]
    public string InstanceCode { get; set; }

    /// <summary>
    /// 步骤ID
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤ID")]
    public long? StepId { get; set; }

    /// <summary>
    /// WorkflowCore 步骤编码
    /// </summary>
    [SugarColumn(ColumnDescription = "步骤编码", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? StepCode { get; set; }

    /// <summary>
    /// 流程Id
    /// </summary>
    [SugarColumn(ColumnDescription = "流程Id", IsNullable = true)]
    public long? FlowId { get; set; }

    /// <summary>
    /// 流程编码
    /// </summary>
    [SugarColumn(ColumnDescription = "流程编码", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? FlowCode { get; set; }

    /// <summary>
    /// 定义Id
    /// </summary>
    [SugarColumn(ColumnDescription = "定义Id", IsNullable = true)]
    public long? DefinitionId { get; set; }

    /// <summary>
    /// WorkflowCore 定义编码
    /// </summary>
    [SugarColumn(ColumnDescription = "定义编码", Length = 64, IsNullable = true)]
    [MaxLength(64)]
    public string? WorkflowCode { get; set; }

    /// <summary>
    /// 操作类型：start-启动, approve-审批通过, reject-审批拒绝, cancel-取消, pause-暂停, resume-恢复
    /// </summary>
    [SugarColumn(ColumnDescription = "操作类型", Length = 32)]
    [MaxLength(32)]
    public string ActionType { get; set; }

    /// <summary>
    /// 操作人ID
    /// </summary>
    [SugarColumn(ColumnDescription = "操作人ID")]
    public long? OperatorId { get; set; }

    /// <summary>
    /// 操作人姓名
    /// </summary>
    [SugarColumn(ColumnDescription = "操作人姓名", Length = 64)]
    [MaxLength(64)]
    public string? OperatorName { get; set; }

    /// <summary>
    /// 操作内容
    /// </summary>
    [SugarColumn(ColumnDescription = "操作内容", Length = 512)]
    [MaxLength(512)]
    public string? ActionContent { get; set; }

    /// <summary>
    /// 操作数据（JSON格式）
    /// </summary>
    [SugarColumn(ColumnDescription = "操作数据", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? ActionData { get; set; }

    /// <summary>
    /// 执行结果：success-成功, failure-失败
    /// </summary>
    [SugarColumn(ColumnDescription = "执行结果", Length = 16)]
    [MaxLength(16)]
    public string? Result { get; set; }

    /// <summary>
    /// 错误信息
    /// </summary>
    [SugarColumn(ColumnDescription = "错误信息", Length = 512, IsNullable = true)]
    [MaxLength(512)]
    public string? ErrorMessage { get; set; }
}