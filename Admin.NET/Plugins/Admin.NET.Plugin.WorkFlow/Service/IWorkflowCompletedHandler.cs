namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流完成处理器接口
/// 业务模块实现此接口后注册到 DI 容器，工作流完成时会优先通过 DI 查找并调用
/// </summary>
public interface IWorkflowCompletedHandler
{
    /// <summary>
    /// 业务模块标识（对应 WorkflowInstance.BusinessModule）
    /// </summary>
    string BusinessModule { get; }

    /// <summary>
    /// 处理工作流完成事件
    /// </summary>
    Task HandleAsync(WorkflowCompletedContext context);
}

/// <summary>
/// 工作流完成上下文
/// </summary>
public class WorkflowCompletedContext
{
    /// <summary>
    /// 工作流实例编码
    /// </summary>
    public string InstanceCode { get; set; }

    /// <summary>
    /// 业务模块
    /// </summary>
    public string BusinessModule { get; set; }

    /// <summary>
    /// 业务Id
    /// </summary>
    public long BusinessId { get; set; }

    /// <summary>
    /// 是否通过
    /// </summary>
    public bool Approved { get; set; }

    /// <summary>
    /// 审批意见
    /// </summary>
    public string? Comment { get; set; }
}
