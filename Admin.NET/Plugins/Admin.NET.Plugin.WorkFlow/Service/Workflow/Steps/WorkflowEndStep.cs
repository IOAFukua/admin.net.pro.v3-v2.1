// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任。

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WorkflowCore.Interface;
using WorkflowCore.Models;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流结束步骤
/// </summary>
public class WorkflowEndStep : StepBodyAsync
{
    private readonly ILogger<WorkflowEndStep> _logger;

    public WorkflowEndStep(ILogger<WorkflowEndStep> logger)
    {
        _logger = logger;
    }

    public override async Task<ExecutionResult> RunAsync(IStepExecutionContext context)
    {
        try
        {
            var instanceCode = GetInstanceCode(context);

            if (string.IsNullOrWhiteSpace(instanceCode))
            {
                return ExecutionResult.Next();
            }

            var pointer = context.ExecutionPointer;

            // 检查是否已处理完成，避免重复处理
            if (context.Workflow.Status == WorkflowStatus.Complete || pointer?.Status == PointerStatus.Complete)
            {
                return ExecutionResult.Next();
            }

            // 检查是否已收到完成事件
            if (pointer != null && pointer.EventPublished && !string.IsNullOrWhiteSpace(pointer.EventKey))
            {
                await UpdateInstanceStatusAsync(instanceCode);
                return ExecutionResult.Next();
            }

            // 等待工作流完成事件
            var eventKey = WorkflowEventKeyHelper.Build(instanceCode, "END");
            return ExecutionResult.WaitForEvent("WorkflowComplete", eventKey, DateTime.Now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WorkflowEndStep] 执行失败 - WorkflowId: {WorkflowId}", context.Workflow.Id);
            return ExecutionResult.Next();
        }
    }

    private async Task UpdateInstanceStatusAsync(string instanceCode)
    {
        const int maxRetries = 3;
        var retryDelay = TimeSpan.FromMilliseconds(500);

        for (int retry = 0; retry < maxRetries; retry++)
        {
            try
            {
                using var scope = App.GetRequiredService<IServiceScopeFactory>().CreateScope();
                var instanceRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowInstance>>();
                var logRep = scope.ServiceProvider.GetRequiredService<SqlSugarRepository<WorkflowExecutionLog>>();

                var instance = await instanceRep.GetFirstAsync(i => i.InstanceCode == instanceCode);
                if (instance == null)
                {
                    return;
                }

                if (instance.Status != (int)WorkflowStatusEnum.Running)
                {
                    return;
                }

                instance.Status = (int)WorkflowStatusEnum.Completed;
                instance.CompleteTime = DateTime.Now;
                await instanceRep.UpdateAsync(instance);

                var log = new WorkflowExecutionLog
                {
                    InstanceId = instance.Id,
                    InstanceCode = instanceCode,
                    FlowId = instance.FlowId,
                    FlowCode = instance.FlowCode,
                    DefinitionId = instance.DefinitionId,
                    WorkflowCode = instance.WorkflowCode,
                    ActionType = "complete",
                    ActionContent = "工作流已完成",
                    Result = "success"
                };
                await logRep.InsertAsync(log);

                return;
            }
            catch (Exception ex)
            {
                if (retry < maxRetries - 1)
                {
                    await Task.Delay(retryDelay);
                    retryDelay *= 2;
                }
                else
                {
                    _logger.LogError(ex, "[WorkflowEndStep] 更新失败，已达最大重试次数 - InstanceCode: {InstanceCode}", instanceCode);
                }
            }
        }
    }

    private string? GetInstanceCode(IStepExecutionContext context)
    {
        if (context.Workflow.Data is Dictionary<string, object> data && data.TryGetValue("InstanceCode", out var instanceCodeObj))
        {
            return instanceCodeObj?.ToString();
        }

        if (context.Workflow.Data is WorkflowData workflowData)
        {
            return workflowData.InstanceCode;
        }

        return context.Workflow.Reference;
    }
}