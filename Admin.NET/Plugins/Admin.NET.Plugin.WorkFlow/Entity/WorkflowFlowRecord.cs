// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 审批流流程记录
/// </summary>
[SugarTable("WorkFlowFlowRecord", "审批流-流程记录")]
[IncreTable]
public class WorkflowFlowRecord : EntityTenant
{
    /// <summary>
    /// 流程Id
    /// </summary>
    [SugarColumn(ColumnDescription = "流程Id")]
    public long FlowId { get; set; }

    /// <summary>
    /// 流程编码
    /// </summary>
    [SugarColumn(ColumnDescription = "流程编码", Length = 64)]
    [MaxLength(64)]
    public string FlowCode { get; set; }

    /// <summary>
    /// 实例Id
    /// </summary>
    [SugarColumn(ColumnDescription = "实例Id")]
    public long InstanceId { get; set; }

    /// <summary>
    /// 工作流定义Id
    /// </summary>
    [SugarColumn(ColumnDescription = "定义Id")]
    public long DefinitionId { get; set; }

    /// <summary>
    /// WorkflowCore 定义编码
    /// </summary>
    [SugarColumn(ColumnDescription = "定义编码", Length = 64)]
    [MaxLength(64)]
    public string WorkflowCode { get; set; }

    /// <summary>
    /// WorkflowCore 实例编码
    /// </summary>
    [SugarColumn(ColumnDescription = "实例编码", Length = 64)]
    [MaxLength(64)]
    public string InstanceCode { get; set; }

    /// <summary>
    /// 表单名称
    /// </summary>
    [SugarColumn(ColumnDescription = "表单名称", Length = 255)]
    public string? FormName { get; set; }

    /// <summary>
    /// 表单状态
    /// </summary>
    [SugarColumn(ColumnDescription = "表单状态", Length = 32)]
    public string? FormStatus { get; set; }

    /// <summary>
    /// 表单记录Id
    /// </summary>
    [SugarColumn(ColumnDescription = "表单记录Id", IsNullable = true)]
    public long? FormRecordId { get; set; }

    /// <summary>
    /// 表单触发
    /// </summary>
    [SugarColumn(ColumnDescription = "表单触发", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? FormJson { get; set; }

    /// <summary>
    /// 表单结果
    /// </summary>
    [SugarColumn(ColumnDescription = "表单结果", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? FormResult { get; set; }

    /// <summary>
    /// 流程结构
    /// </summary>
    [SugarColumn(ColumnDescription = "流程结构", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? FlowJson { get; set; }

    /// <summary>
    /// 流程结果
    /// </summary>
    [SugarColumn(ColumnDescription = "流程结果", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string? FlowResult { get; set; }

    /// <summary>
    /// 归档备注
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 256, IsNullable = true)]
    [MaxLength(256)]
    public string? Remark { get; set; }
}