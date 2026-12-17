// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Furion.EventBus;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Json;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流通知服务。
/// </summary>
public class WorkflowNotificationService : ITransient
{
    private const string ChannelMessage = "message";
    private const string ChannelEmail = "email";
    private const string ChannelSms = "sms";

    private readonly IEventPublisher _eventPublisher;
    private readonly SqlSugarRepository<SysNotice> _noticeRep;
    private readonly SqlSugarRepository<SysNoticeUser> _noticeUserRep;
    private readonly SqlSugarRepository<SysUser> _userRep;
    private readonly SqlSugarRepository<WorkflowDefinition> _definitionRep;
    private readonly SqlSugarRepository<WorkflowFlow> _flowRep;
    private readonly SqlSugarRepository<WorkflowExecutionLog> _logRep;
    private readonly SysOnlineUserService _onlineUserService;
    private readonly SysEmailService _emailService;
    private readonly SysSmsService _smsService;
    private readonly ILogger<WorkflowNotificationService> _logger;
    private readonly WorkFlowOptions _workFlowOptions;

    public WorkflowNotificationService(
        IEventPublisher eventPublisher,
        SqlSugarRepository<SysNotice> noticeRep,
        SqlSugarRepository<SysNoticeUser> noticeUserRep,
        SqlSugarRepository<SysUser> userRep,
        SqlSugarRepository<WorkflowDefinition> definitionRep,
        SqlSugarRepository<WorkflowFlow> flowRep,
        SqlSugarRepository<WorkflowExecutionLog> logRep,
        SysOnlineUserService onlineUserService,
        SysEmailService emailService,
        SysSmsService smsService,
        ILogger<WorkflowNotificationService> logger,
        IOptions<WorkFlowOptions> workFlowOptions)
    {
        _eventPublisher = eventPublisher;
        _noticeRep = noticeRep;
        _noticeUserRep = noticeUserRep;
        _userRep = userRep;
        _definitionRep = definitionRep;
        _flowRep = flowRep;
        _logRep = logRep;
        _onlineUserService = onlineUserService;
        _emailService = emailService;
        _smsService = smsService;
        _logger = logger;
        _workFlowOptions = workFlowOptions.Value;
    }

    /// <summary>
    /// 发送流程结束通知（通过事件总线）。
    /// </summary>
    public async Task SendWorkflowEndNotificationAsync(WorkflowInstance instance, string reason, string? remark = null)
    {
        try
        {
            var eventData = new Dictionary<string, object>
            {
                { "InstanceCode", instance.InstanceCode },
                { "WorkflowCode", instance.WorkflowCode },
                { "Version", instance.Version },
                { "FlowId", instance.FlowId },
                { "StarterId", instance.StarterId },
                { "StarterName", instance.StarterName ?? "" },
                { "StartTime", instance.StartTime },
                { "CompleteTime", instance.CompleteTime ?? DateTime.Now },
                { "Reason", reason },
                { "Remark", remark ?? "" }
            };

            await _eventPublisher.PublishAsync("WorkflowEnd", eventData);
            _logger.LogInformation("已发布流程结束事件 - InstanceCode: {InstanceCode}, Reason: {Reason}", instance.InstanceCode, reason);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发布流程结束事件失败 - InstanceCode: {InstanceCode}, Reason: {Reason}", instance.InstanceCode, reason);
        }
    }

    /// <summary>
    /// 发送待办创建通知。通知失败默认只记录日志，不阻塞流程流转。
    /// </summary>
    [NonAction]
    public async Task SendTodoCreatedNotificationsAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        IEnumerable<WorkflowTodo> todos)
    {
        var todoList = todos
            .Where(t => t.TodoType == "todo" && t.Status == 0)
            .GroupBy(t => t.TodoUserId)
            .Select(g => g.First())
            .ToList();

        if (todoList.Count == 0)
            return;

        var node = await ResolveNodeAsync(instance, stepInstance.StepCode);
        var channels = ResolveTodoNotifyChannels(node);
        if (channels.Count == 0)
        {
            _logger.LogDebug("工作流待办提醒未启用 - InstanceCode: {InstanceCode}, StepCode: {StepCode}", instance.InstanceCode, stepInstance.StepCode);
            return;
        }

        var userIds = todoList.Select(t => t.TodoUserId).Distinct().ToList();
        var users = await _userRep.AsQueryable()
            .Where(u => userIds.Contains(u.Id) && u.IsDelete == false)
            .ToListAsync();

        if (users.Count == 0)
        {
            await WriteNotificationLogAsync(instance, stepInstance, "notify_warning", "未找到待办接收人", "warning");
            return;
        }

        var flow = await _flowRep.GetFirstAsync(f => f.Id == instance.FlowId || f.Code == instance.FlowCode);
        var flowName = flow?.Name ?? instance.FlowCode ?? instance.WorkflowCode;
        var title = ReplaceTokens(_workFlowOptions.Notification.TitleTemplate, CreateTokens(instance, stepInstance, flowName, null, null));
        var plainContent = BuildPlainContent(instance, stepInstance, flowName, todoList.Count);
        var emailContent = BuildEmailContent(instance, stepInstance, flowName, todoList.Count);

        foreach (var channel in channels)
        {
            try
            {
                switch (channel)
                {
                    case ChannelMessage:
                        await SendInAppNoticeAsync(userIds, title, plainContent);
                        await WriteNotificationLogAsync(instance, stepInstance, "notify", $"站内信提醒已发送，接收人 {userIds.Count} 人", "success", channel);
                        break;

                    case ChannelEmail:
                        await SendEmailNotificationsAsync(instance, stepInstance, users, flowName, title, emailContent);
                        break;

                    case ChannelSms:
                        await SendSmsNotificationsAsync(instance, stepInstance, users, flowName, title);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "工作流待办提醒发送失败 - InstanceCode: {InstanceCode}, StepCode: {StepCode}, Channel: {Channel}",
                    instance.InstanceCode, stepInstance.StepCode, channel);
                await WriteNotificationLogAsync(instance, stepInstance, "notify_error", $"{GetChannelName(channel)}提醒发送失败", "failure", channel, ex.Message);

                if (!_workFlowOptions.Notification.IgnoreFailure)
                    throw;
            }
        }
    }

    private async Task SendInAppNoticeAsync(List<long> userIds, string title, string content)
    {
        if (userIds.Count == 0)
            return;

        var notice = new SysNotice
        {
            Title = title,
            Content = content,
            Type = NoticeTypeEnum.NOTICE,
            PublicUserId = 0,
            PublicUserName = "工作流",
            PublicOrgId = 0,
            PublicTime = DateTime.Now,
            Status = NoticeStatusEnum.PUBLIC
        };

        notice.Id = await _noticeRep.AsInsertable(notice).ExecuteReturnSnowflakeIdAsync();

        var noticeUsers = userIds.Select(userId => new SysNoticeUser
        {
            NoticeId = notice.Id,
            UserId = userId,
            ReadStatus = NoticeUserStatusEnum.UNREAD
        }).ToList();

        await _noticeUserRep.InsertRangeAsync(noticeUsers);
        await _onlineUserService.PublicNotice(notice, userIds);
    }

    private async Task SendEmailNotificationsAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        List<SysUser> users,
        string flowName,
        string title,
        string content)
    {
        var sentCount = 0;
        foreach (var user in users)
        {
            if (string.IsNullOrWhiteSpace(user.Email))
                continue;

            try
            {
                var tokens = CreateTokens(instance, stepInstance, flowName, title, user);
                await _emailService.SendEmail(ReplaceTokens(content, tokens), ReplaceTokens(title, tokens), user.Email);
                sentCount++;
            }
            catch (Exception ex)
            {
                await WriteNotificationLogAsync(instance, stepInstance, "notify_error", $"邮件提醒发送失败：{user.RealName ?? user.Account}", "failure", ChannelEmail, ex.Message);
                if (!_workFlowOptions.Notification.IgnoreFailure)
                    throw;
            }
        }

        await WriteNotificationLogAsync(instance, stepInstance, "notify", $"邮件提醒已发送，成功 {sentCount} 人，跳过 {users.Count - sentCount} 人", "success", ChannelEmail);
    }

    private async Task SendSmsNotificationsAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        List<SysUser> users,
        string flowName,
        string title)
    {
        var templateId = _workFlowOptions.Notification.SmsTemplateId;
        if (string.IsNullOrWhiteSpace(templateId))
        {
            await WriteNotificationLogAsync(instance, stepInstance, "notify_warning", "短信提醒未配置模板Id", "warning", ChannelSms);
            return;
        }

        var sentCount = 0;
        foreach (var user in users)
        {
            if (string.IsNullOrWhiteSpace(user.Phone))
                continue;

            try
            {
                var tokens = CreateTokens(instance, stepInstance, flowName, title, user);
                var templateParam = ReplaceTokens(_workFlowOptions.Notification.SmsTemplateParamTemplate, tokens);
                await _smsService.SendSmsTemplate(new SendSmsInput
                {
                    PhoneNumber = user.Phone,
                    TemplateId = templateId,
                    TemplateParam = templateParam
                });
                sentCount++;
            }
            catch (Exception ex)
            {
                await WriteNotificationLogAsync(instance, stepInstance, "notify_error", $"短信提醒发送失败：{user.RealName ?? user.Account}", "failure", ChannelSms, ex.Message);
                if (!_workFlowOptions.Notification.IgnoreFailure)
                    throw;
            }
        }

        await WriteNotificationLogAsync(instance, stepInstance, "notify", $"短信提醒已发送，成功 {sentCount} 人，跳过 {users.Count - sentCount} 人", "success", ChannelSms);
    }

    private async Task<WorkflowDslNode?> ResolveNodeAsync(WorkflowInstance instance, string stepCode)
    {
        var definition = await _definitionRep.GetByIdAsync(instance.DefinitionId);
        if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            definition = await _definitionRep.GetFirstAsync(d => d.WorkflowCode == instance.WorkflowCode && d.IsLatest == true);

        if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            return null;

        try
        {
            var dsl = System.Text.Json.JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
            return dsl?.Nodes?.FirstOrDefault(n => n.Id == stepCode || n.Code == stepCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "解析工作流节点提醒配置失败 - WorkflowCode: {WorkflowCode}, StepCode: {StepCode}", instance.WorkflowCode, stepCode);
            return null;
        }
    }

    private static HashSet<string> ResolveTodoNotifyChannels(WorkflowDslNode? node)
    {
        if (node?.Properties == null || !node.Properties.TryGetValue("todoNotifyChannels", out var value))
            return new HashSet<string>([ChannelMessage], StringComparer.OrdinalIgnoreCase);

        return ParseChannels(value);
    }

    private static HashSet<string> ParseChannels(object? value)
    {
        var channels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (value == null)
            return channels;

        if (value is JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                    AddChannel(channels, item.GetString());
            }
            else if (element.ValueKind == JsonValueKind.String)
            {
                ParseStringChannels(channels, element.GetString());
            }

            return channels;
        }

        if (value is IEnumerable enumerable && value is not string)
        {
            foreach (var item in enumerable)
                AddChannel(channels, item?.ToString());
            return channels;
        }

        ParseStringChannels(channels, value.ToString());
        return channels;
    }

    private static void ParseStringChannels(HashSet<string> channels, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        var trimmed = value.Trim();
        if (trimmed.StartsWith("["))
        {
            try
            {
                var values = System.Text.Json.JsonSerializer.Deserialize<List<string>>(trimmed);
                foreach (var item in values ?? [])
                    AddChannel(channels, item);
                return;
            }
            catch
            {
                // JSON 解析失败时按逗号分隔继续兼容旧值。
            }
        }

        foreach (var item in trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries))
            AddChannel(channels, item);
    }

    private static void AddChannel(HashSet<string> channels, string? rawChannel)
    {
        var channel = rawChannel?.Trim().ToLowerInvariant();
        switch (channel)
        {
            case "message":
            case "inapp":
            case "notice":
            case "站内信":
            case "站内消息":
                channels.Add(ChannelMessage);
                break;

            case "email":
            case "mail":
            case "邮件":
                channels.Add(ChannelEmail);
                break;

            case "sms":
            case "短信":
                channels.Add(ChannelSms);
                break;
        }
    }

    private string BuildPlainContent(WorkflowInstance instance, WorkflowStepInstance stepInstance, string flowName, int todoCount)
    {
        return $"""
            <div>
                <p style="font-size: 18px; font-weight: bold; margin-bottom: 20px;">您有新的工作流待办，请及时处理。</p>
                <div style="display: grid; grid-template-columns: auto 1fr; gap: 8px; align-items: center;">
                    <div style="text-align: right; color: #999; font-weight: normal;">流程：</div><div>{flowName}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">节点：</div><div>{stepInstance.StepName}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">发起人：</div><div>{instance.StarterName}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">实例编码：</div><div>{instance.InstanceCode}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">业务模块：</div><div>{instance.BusinessModule ?? "-"}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">业务ID：</div><div>{WebUtility.HtmlEncode(instance.BusinessId?.ToString() ?? "-")}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">待办人数：</div><div>{todoCount}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">创建时间：</div><div>{DateTime.Now:yyyy-MM-dd HH:mm:ss}</div>
                </div>
             </div>
        """;
    }

    private string BuildEmailContent(WorkflowInstance instance, WorkflowStepInstance stepInstance, string flowName, int todoCount)
    {
        if (!string.IsNullOrWhiteSpace(_workFlowOptions.Notification.EmailContentTemplate))
            return ReplaceTokens(_workFlowOptions.Notification.EmailContentTemplate, CreateTokens(instance, stepInstance, flowName, null, null));

        return $"""
            <div>
                <p style="font-size: 18px; font-weight: bold; margin-bottom: 20px;">您有新的工作流待办，请及时处理。</p>
                <div style="display: grid; grid-template-columns: auto 1fr; gap: 8px; align-items: center;">
                    <div style="text-align: right; color: #999; font-weight: normal;">流程：</div><div>{WebUtility.HtmlEncode(flowName)}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">节点：</div><div>{WebUtility.HtmlEncode(stepInstance.StepName)}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">发起人：</div><div>{WebUtility.HtmlEncode(instance.StarterName)}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">实例编码：</div><div>{WebUtility.HtmlEncode(instance.InstanceCode)}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">业务模块：</div><div>{WebUtility.HtmlEncode(instance.BusinessModule ?? "-")}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">业务ID：</div><div>{WebUtility.HtmlEncode(instance.BusinessId?.ToString() ?? "-")}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">待办人数：</div><div>{todoCount}</div>
                    <div style="text-align: right; color: #999; font-weight: normal;">创建时间：</div><div>{DateTime.Now:yyyy-MM-dd HH:mm:ss}</div>
                </div>
             </div>
        """;
    }

    private Dictionary<string, string> CreateTokens(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        string flowName,
        string? title,
        SysUser? user)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["title"] = title ?? $"工作流待办：{flowName}-{stepInstance.StepName}",
            ["flowName"] = flowName,
            ["flowCode"] = instance.FlowCode ?? string.Empty,
            ["workflowCode"] = instance.WorkflowCode ?? string.Empty,
            ["stepName"] = stepInstance.StepName ?? string.Empty,
            ["stepCode"] = stepInstance.StepCode ?? string.Empty,
            ["starterName"] = instance.StarterName ?? string.Empty,
            ["instanceCode"] = instance.InstanceCode ?? string.Empty,
            ["businessModule"] = instance.BusinessModule ?? string.Empty,
            ["businessId"] = instance.BusinessId?.ToString() ?? string.Empty,
            ["todoUserName"] = user == null ? string.Empty : (!string.IsNullOrWhiteSpace(user.RealName) ? user.RealName : user.Account ?? string.Empty),
            ["createTime"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };
    }

    private static string ReplaceTokens(string template, Dictionary<string, string> tokens)
    {
        if (string.IsNullOrWhiteSpace(template))
            return template;

        foreach (var token in tokens)
            template = template.Replace("{" + token.Key + "}", token.Value ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        return template;
    }

    private async Task WriteNotificationLogAsync(
        WorkflowInstance instance,
        WorkflowStepInstance stepInstance,
        string actionType,
        string actionContent,
        string result,
        string? channel = null,
        string? errorMessage = null)
    {
        var log = new WorkflowExecutionLog
        {
            InstanceId = instance.Id,
            InstanceCode = instance.InstanceCode,
            StepId = stepInstance.Id,
            StepCode = stepInstance.StepCode,
            FlowId = instance.FlowId,
            FlowCode = instance.FlowCode,
            DefinitionId = instance.DefinitionId,
            WorkflowCode = instance.WorkflowCode,
            ActionType = actionType,
            ActionContent = actionContent,
            ActionData = string.IsNullOrWhiteSpace(channel) ? null : new { channel }.ToJson(),
            Result = result,
            ErrorMessage = string.IsNullOrWhiteSpace(errorMessage) ? null : errorMessage.Truncate(512)
        };

        await _logRep.InsertAsync(log);
    }

    private static string GetChannelName(string channel)
    {
        return channel switch
        {
            ChannelMessage => "站内信",
            ChannelEmail => "邮件",
            ChannelSms => "短信",
            _ => channel
        };
    }
}