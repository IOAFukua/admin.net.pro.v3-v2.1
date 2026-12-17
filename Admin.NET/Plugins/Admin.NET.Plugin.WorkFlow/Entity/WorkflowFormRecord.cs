// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 审批流表单记录
/// </summary>
[SugarTable("WorkFlowFormRecord", "审批流-表单记录")]
[IncreTable]
public class WorkflowFormRecord : EntityTenant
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
    /// 表单Id
    /// </summary>
    [SugarColumn(ColumnDescription = "表单Id")]
    public long FormId { get; set; }

    /// <summary>
    /// 表单编码
    /// </summary>
    [SugarColumn(ColumnDescription = "表单编码", Length = 64)]
    [MaxLength(64)]
    public string FormCode { get; set; }

    /// <summary>
    /// 表单版本
    /// </summary>
    [SugarColumn(ColumnDescription = "表单版本号")]
    public int FormVersion { get; set; }

    /// <summary>
    /// 工作流定义Id
    /// </summary>
    [SugarColumn(ColumnDescription = "定义Id")]
    public long DefinitionId { get; set; }

    /// <summary>
    /// 工作流实例Id
    /// </summary>
    [SugarColumn(ColumnDescription = "实例Id")]
    public long InstanceId { get; set; }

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
    [SugarColumn(ColumnDescription = "表单名称", Length = 155)]
    public string? FormName { get; set; }

    /// <summary>
    /// 表单类型
    /// </summary>
    [SugarColumn(ColumnDescription = "表单类型", Length = 32)]
    public string? FormType { get; set; }

    /// <summary>
    /// 表单状态
    /// </summary>
    [SugarColumn(ColumnDescription = "表单状态", Length = 11)]
    public string? FormStatus { get; set; }

    /// <summary>
    /// 提交人 Id
    /// </summary>
    [SugarColumn(ColumnDescription = "提交人Id")]
    public long SubmitterId { get; set; }

    /// <summary>
    /// 提交人姓名
    /// </summary>
    [SugarColumn(ColumnDescription = "提交人姓名", Length = 64)]
    [MaxLength(64)]
    public string SubmitterName { get; set; }

    /// <summary>
    /// 提交时间
    /// </summary>
    [SugarColumn(ColumnDescription = "提交时间")]
    public DateTime SubmitTime { get; set; }

    /// <summary>
    /// 表单 Schema
    /// </summary>
    [SugarColumn(ColumnDescription = "表单Schema", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? SchemaJson { get; set; }

    /// <summary>
    /// UI Schema
    /// </summary>
    [SugarColumn(ColumnDescription = "UI配置", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? UiSchemaJson { get; set; }

    /// <summary>
    /// 规则配置
    /// </summary>
    [SugarColumn(ColumnDescription = "规则配置", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? RuleJson { get; set; }

    /// <summary>
    /// 表单数据
    /// </summary>
    [SugarColumn(ColumnDescription = "表单数据", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string FormData { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 256, IsNullable = true)]
    [MaxLength(256)]
    public string? Remark { get; set; }
}