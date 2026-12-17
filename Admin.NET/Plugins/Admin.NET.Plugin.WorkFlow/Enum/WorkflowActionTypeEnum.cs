// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流操作类型枚举
/// </summary>
[Description("工作流操作类型枚举")]
public enum WorkflowActionTypeEnum
{
    /// <summary>
    /// 启动
    /// </summary>
    [Description("启动")]
    Start,

    /// <summary>
    /// 审批通过
    /// </summary>
    [Description("审批通过")]
    Approve,

    /// <summary>
    /// 审批拒绝
    /// </summary>
    [Description("审批拒绝")]
    Reject,

    /// <summary>
    /// 取消
    /// </summary>
    [Description("取消")]
    Cancel,

    /// <summary>
    /// 暂停
    /// </summary>
    [Description("暂停")]
    Pause,

    /// <summary>
    /// 恢复
    /// </summary>
    [Description("恢复")]
    Resume,

    /// <summary>
    /// 步骤开始
    /// </summary>
    [Description("步骤开始")]
    StepStart,

    /// <summary>
    /// 步骤完成
    /// </summary>
    [Description("步骤完成")]
    StepComplete,

    /// <summary>
    /// 完成
    /// </summary>
    [Description("完成")]
    Complete,

    /// <summary>
    /// 终止
    /// </summary>
    [Description("终止")]
    Terminate,

    /// <summary>
    /// 错误
    /// </summary>
    [Description("错误")]
    Error
}