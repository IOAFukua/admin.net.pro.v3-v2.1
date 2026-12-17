// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// WorkflowCore execution error table.
/// </summary>
[IgnoreTable]
[SugarTable("ExecutionError", "WorkflowCore执行错误")]
public class WorkflowCoreExecutionError
{
    /// <summary>
    /// Persisted primary key.
    /// </summary>
    [SugarColumn(ColumnName = "PersistenceId", ColumnDescription = "持久化Id", IsPrimaryKey = true, IsIdentity = true)]
    public long PersistenceId { get; set; }

    /// <summary>
    /// Workflow persisted primary key.
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流Id")]
    public long WorkflowId { get; set; }

    /// <summary>
    /// Execution pointer Id.
    /// </summary>
    [SugarColumn(ColumnDescription = "执行指针Id", Length = 50)]
    [MaxLength(50)]
    public string ExecutionPointerId { get; set; }

    /// <summary>
    /// Error time.
    /// </summary>
    [SugarColumn(ColumnDescription = "错误时间")]
    public DateTime ErrorTime { get; set; }

    /// <summary>
    /// Error message.
    /// </summary>
    [SugarColumn(ColumnDescription = "错误消息", Length = 500)]
    [MaxLength(500)]
    public string Message { get; set; }
}