// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流定义表 - 存储 WorkflowCore 的工作流定义
/// </summary>
[SugarTable("WorkFlowDefinition", "工作流-定义表")]
[SugarIndex("i_{table}_flow_latest", nameof(FlowId), OrderByType.Asc, nameof(IsLatest), OrderByType.Asc)]
[SugarIndex("i_{table}_workflow_active", nameof(WorkflowCode), OrderByType.Asc, nameof(IsActive), OrderByType.Asc)]
[SugarIndex("i_{table}_flow_version", nameof(FlowId), OrderByType.Asc, nameof(Version), OrderByType.Desc)]
[IncreTable]
public class WorkflowDefinition : EntityTenant
{
    /// <summary>
    /// WorkflowCore 生成的定义编码（全局唯一）
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流定义编码", Length = 64)]
    [MaxLength(64)]
    public string WorkflowCode { get; set; }

    /// <summary>
    /// 关联的流程编码
    /// </summary>
    [SugarColumn(ColumnDescription = "流程编码", Length = 64)]
    [MaxLength(64)]
    public string FlowCode { get; set; }

    /// <summary>
    /// 关联的审批流程信息表主键
    /// </summary>
    [SugarColumn(ColumnDescription = "流程信息Id")]
    public long FlowId { get; set; }

    /// <summary>
    /// 版本号
    /// </summary>
    [SugarColumn(ColumnDescription = "版本号")]
    public int Version { get; set; }

    /// <summary>
    /// LogicFlow 原始定义（保留设计稿）
    /// </summary>
    [SugarColumn(ColumnDescription = "LogicFlow定义JSON", ColumnDataType = StaticConfig.CodeFirst_BigString, IsNullable = true)]
    public string? LogicFlowJson { get; set; }

    /// <summary>
    /// 工作流定义JSON（WorkflowCore 格式）
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流定义JSON", ColumnDataType = StaticConfig.CodeFirst_BigString)]
    public string DefinitionJson { get; set; }

    /// <summary>
    /// 定义发布时间
    /// </summary>
    [SugarColumn(ColumnDescription = "发布时间", IsNullable = true)]
    public DateTime? PublishedTime { get; set; }

    /// <summary>
    /// 是否激活
    /// </summary>
    [SugarColumn(ColumnDescription = "是否激活")]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// 是否为最新版本
    /// </summary>
    [SugarColumn(ColumnDescription = "是否最新版本")]
    public bool IsLatest { get; set; } = true;

    /// <summary>
    /// 备注
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 256)]
    [MaxLength(256)]
    public string? Remark { get; set; }
}