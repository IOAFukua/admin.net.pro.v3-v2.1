// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Admin.NET.Plugin.WorkFlow;

namespace Admin.NET.Application;

/// <summary>
/// 请假单实体（工作流业务模块示例）
/// </summary>
/// <remarks>
/// 这是一个完整的工作流业务模块示例，展示了如何设计业务实体以支持工作流集成
/// </remarks>
[SugarTable("Leave", "请假单表")]
[IncreTable]
public class Leave : EntityBase
{
    /// <summary>
    /// 请假类型（年假、病假、事假等）
    /// </summary>
    [SugarColumn(ColumnDescription = "请假类型", Length = 32)]
    [MaxLength(32)]
    [WorkflowField("请假类型", WorkflowFieldTypeEnum.String)]
    public string LeaveType { get; set; } = string.Empty;

    /// <summary>
    /// 开始时间
    /// </summary>
    [SugarColumn(ColumnDescription = "开始时间")]
    [WorkflowField("开始时间", WorkflowFieldTypeEnum.DateTime)]
    public DateTime StartTime { get; set; }

    /// <summary>
    /// 结束时间
    /// </summary>
    [SugarColumn(ColumnDescription = "结束时间")]
    [WorkflowField("结束时间", WorkflowFieldTypeEnum.DateTime)]
    public DateTime EndTime { get; set; }

    /// <summary>
    /// 请假天数
    /// </summary>
    [SugarColumn(ColumnDescription = "请假天数", DecimalDigits = 1)]
    [WorkflowField("请假天数", WorkflowFieldTypeEnum.Number)]
    public decimal Days { get; set; }

    /// <summary>
    /// 请假原因
    /// </summary>
    [SugarColumn(ColumnDescription = "请假原因", Length = 500)]
    [MaxLength(500)]
    public string? Reason { get; set; }

    /// <summary>
    /// 申请人ID
    /// </summary>
    [SugarColumn(ColumnDescription = "申请人ID")]
    public long ApplicantId { get; set; }

    /// <summary>
    /// 申请人姓名
    /// </summary>
    [SugarColumn(ColumnDescription = "申请人姓名", Length = 64)]
    [MaxLength(64)]
    public string ApplicantName { get; set; } = string.Empty;

    /// <summary>
    /// 部门ID
    /// </summary>
    [SugarColumn(ColumnDescription = "部门ID")]
    public long? DeptId { get; set; }

    /// <summary>
    /// 部门名称
    /// </summary>
    [SugarColumn(ColumnDescription = "部门名称", Length = 64)]
    [MaxLength(64)]
    public string? DeptName { get; set; }

    // ========== 工作流关联字段（建议所有需要工作流的业务表都添加这些字段） ==========

    /// <summary>
    /// 关联的工作流实例编码（可能有多个，用逗号分隔）
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流实例编码", Length = 500, IsNullable = true)]
    public string? WorkflowInstanceCodes { get; set; }

    /// <summary>
    /// 当前工作流状态：0-未提交, 1-审批中, 2-已通过, 3-已拒绝
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流状态", IsNullable = true)]
    public int? WorkflowStatus { get; set; }

    /// <summary>
    /// 工作流审批意见
    /// </summary>
    [SugarColumn(ColumnDescription = "审批意见", Length = 500, IsNullable = true)]
    [MaxLength(500)]
    public string? WorkflowComment { get; set; }

    /// <summary>
    /// 工作流完成时间
    /// </summary>
    [SugarColumn(ColumnDescription = "工作流完成时间", IsNullable = true)]
    public DateTime? WorkflowCompleteTime { get; set; }

    // ========== 业务状态字段 ==========

    /// <summary>
    /// 业务状态：0-草稿, 1-已提交, 2-已通过, 3-已拒绝, 4-已取消
    /// </summary>
    [SugarColumn(ColumnDescription = "业务状态")]
    public int Status { get; set; } = 0;

    /// <summary>
    /// 备注
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 500)]
    [MaxLength(500)]
    public string? Remark { get; set; }
}