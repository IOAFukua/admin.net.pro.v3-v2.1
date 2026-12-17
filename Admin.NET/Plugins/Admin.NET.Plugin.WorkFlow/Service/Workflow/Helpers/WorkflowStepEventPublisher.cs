// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任。

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WorkflowCore.Interface;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流步骤事件发布器 - 负责发布工作流事件并恢复工作流
/// </summary>
public class WorkflowStepEventPublisher
{
    private readonly ILogger<WorkflowStepEventPublisher>? _logger;

    public WorkflowStepEventPublisher(ILogger<WorkflowStepEventPublisher>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// 发布工作流完成事件
    /// </summary>
    public async Task PublishWorkflowCompleteEventAsync(string instanceCode)
    {
        try
        {
            var eventKey = WorkflowEventKeyHelper.Build(instanceCode, "END");
            var workflowCoreService = App.GetRequiredService<IWorkflowCoreService>();

            await workflowCoreService.PublishEventAsync(instanceCode, "WorkflowComplete", eventKey, new Dictionary<string, object>());

            // 等待一小段时间后恢复工作流
            await Task.Delay(200);
            await ResumeWorkflowAsync(instanceCode);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "[WorkflowStepEventPublisher] 发布 WorkflowComplete 事件失败 - InstanceCode: {InstanceCode}", instanceCode);
        }
    }

    /// <summary>
    /// 发布工作流完成事件（后台执行，不等待结果）
    /// </summary>
    public void PublishWorkflowCompleteEventInBackground(string instanceCode)
    {
        _ = Task.Run(async () =>
        {
            await PublishWorkflowCompleteEventAsync(instanceCode);
        });
    }

    /// <summary>
    /// 恢复工作流执行
    /// </summary>
    public async Task ResumeWorkflowAsync(string instanceCode)
    {
        try
        {
            var workflowHost = App.GetRequiredService<IWorkflowHost>();
            using var scope = App.GetRequiredService<IServiceScopeFactory>().CreateScope();
            var instanceRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowInstance>>();

            var instance = await instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode);
            if (instance != null && !string.IsNullOrWhiteSpace(instance.WorkflowCoreInstanceId))
            {
                await workflowHost.ResumeWorkflow(instance.WorkflowCoreInstanceId);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "[WorkflowStepEventPublisher] 恢复工作流失败 - InstanceCode: {InstanceCode}", instanceCode);
        }
    }

    /// <summary>
    /// 检查 WorkflowComplete 事件是否已发布
    /// </summary>
    public static bool IsWorkflowCompleteEventPublished(WorkflowCore.Models.WorkflowInstance workflow)
    {
        if (workflow.ExecutionPointers == null)
            return false;

        return workflow.ExecutionPointers.Any(ep =>
            ep.Status == WorkflowCore.Models.PointerStatus.WaitingForEvent &&
            !string.IsNullOrWhiteSpace(ep.EventKey) &&
            ep.EventKey.Contains("END") &&
            ep.EventName == "WorkflowComplete");
    }

    /// <summary>
    /// 检查 WorkflowComplete 事件是否已处理
    /// </summary>
    public static bool IsWorkflowCompleteEventProcessed(WorkflowCore.Models.WorkflowInstance workflow)
    {
        if (workflow.ExecutionPointers == null)
            return false;

        return workflow.ExecutionPointers.Any(ep =>
            ep.Status == WorkflowCore.Models.PointerStatus.Complete &&
            !string.IsNullOrWhiteSpace(ep.EventKey) &&
            ep.EventKey.Contains("END") &&
            ep.EventName == "WorkflowComplete");
    }
}