// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Furion.EventBus;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流结束通知订阅者
/// </summary>
public class WorkflowEndNotificationSubscriber : IEventSubscriber, ISingleton
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WorkflowEndNotificationSubscriber> _logger;

    public WorkflowEndNotificationSubscriber(IServiceScopeFactory scopeFactory, ILogger<WorkflowEndNotificationSubscriber> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// 订阅工作流结束事件
    /// </summary>
    [EventSubscribe("WorkflowEnd")]
    public async Task OnWorkflowEnd(EventHandlerExecutingContext context)
    {
        var payload = context.GetPayload<Dictionary<string, object>>();
        if (payload == null || !payload.ContainsKey("InstanceCode") || !payload.ContainsKey("WorkflowCode"))
        {
            _logger.LogWarning("WorkflowEnd 事件负载无效");
            return;
        }

        // 从 Dictionary 中提取数据
        var instanceCode = GetStringValue(payload, "InstanceCode") ?? "";
        var workflowCode = GetStringValue(payload, "WorkflowCode") ?? "";
        var version = GetIntValue(payload, "Version");
        var flowId = GetLongValue(payload, "FlowId");
        var starterId = GetLongValue(payload, "StarterId");
        var starterName = GetStringValue(payload, "StarterName") ?? "";
        var startTime = GetDateTimeValue(payload, "StartTime") ?? DateTime.Now;
        var completeTime = GetDateTimeValue(payload, "CompleteTime") ?? DateTime.Now;
        var reason = GetStringValue(payload, "Reason") ?? "";
        var remark = GetStringValue(payload, "Remark");

        using var scope = _scopeFactory.CreateScope();
        var services = scope.ServiceProvider;

        try
        {
            _logger.LogDebug("处理流程结束通知 - InstanceCode: {InstanceCode}, Reason: {Reason}", instanceCode, reason);

            // 获取流程定义
            var definitionRep = services.GetRequiredService<SqlSugarRepository<WorkflowDefinition>>();
            var definition = await definitionRep.GetFirstAsync(d =>
                d.WorkflowCode == workflowCode && d.Version == version);

            if (definition == null || string.IsNullOrWhiteSpace(definition.DefinitionJson))
            {
                _logger.LogWarning("未找到流程定义，跳过通知 - WorkflowCode: {WorkflowCode}", workflowCode);
                return;
            }

            // 解析流程定义
            var dslDefinition = JsonSerializer.Deserialize<WorkflowCoreDslDefinition>(definition.DefinitionJson);
            if (dslDefinition == null || dslDefinition.Nodes == null)
            {
                _logger.LogWarning("解析流程定义失败 - WorkflowCode: {WorkflowCode}, Version: {Version}", workflowCode, version);
                return;
            }

            // 查找结束节点
            var endNode = dslDefinition.Nodes.FirstOrDefault(n => n.Type == WorkflowDslNodeType.End);
            if (endNode == null)
            {
                _logger.LogDebug("未找到结束节点 - WorkflowCode: {WorkflowCode}, Version: {Version}", workflowCode, version);
                return;
            }

            // 读取通知策略
            var notifyStrategies = GetEndNotifyStrategies(endNode);
            if (notifyStrategies == null || notifyStrategies.Count == 0)
            {
                // 未配置通知策略，静默跳过
                return;
            }

            // 获取流程信息
            var flowRep = services.GetRequiredService<SqlSugarRepository<WorkflowFlow>>();
            var flow = await flowRep.GetByIdAsync(flowId);
            var flowName = flow?.Name ?? "工作流";

            // 构建通知消息
            var title = $"【流程通知】{flowName}";
            var message = BuildNotificationMessage(instanceCode, startTime, completeTime, flowName, reason, remark);

            // 发送通知
            foreach (var strategy in notifyStrategies)
            {
                switch (strategy.ToLower())
                {
                    case "message":
                        await SendInAppMessageAsync(services, starterId, starterName, title, message);
                        break;

                    case "email":
                        _logger.LogWarning("结束通知策略 email 尚未配置发送适配器 - InstanceCode: {InstanceCode}", instanceCode);
                        break;

                    case "sms":
                        _logger.LogWarning("结束通知策略 sms 尚未配置发送适配器 - InstanceCode: {InstanceCode}", instanceCode);
                        break;
                }
            }

            _logger.LogInformation("流程结束通知已发送 - UserId: {StarterId}, 通知方式: {NotifyStrategies}", starterId, string.Join(", ", notifyStrategies));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理流程结束通知失败 - InstanceCode: {InstanceCode}", instanceCode);
        }
    }

    /// <summary>
    /// 从结束节点获取通知策略
    /// </summary>
    private List<string> GetEndNotifyStrategies(WorkflowDslNode endNode)
    {
        var strategies = new List<string>();

        try
        {
            if (endNode.Properties != null && endNode.Properties.ContainsKey("endNotifyStrategy"))
            {
                var strategyValue = endNode.Properties["endNotifyStrategy"];

                // 处理 JsonElement 类型
                if (strategyValue is JsonElement jsonElement)
                {
                    if (jsonElement.ValueKind == JsonValueKind.Array)
                    {
                        // 数组形式：["message", "email"]
                        foreach (var item in jsonElement.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.String)
                            {
                                var value = item.GetString();
                                if (!string.IsNullOrWhiteSpace(value))
                                {
                                    strategies.Add(value);
                                }
                            }
                        }
                    }
                    else if (jsonElement.ValueKind == JsonValueKind.String)
                    {
                        var value = jsonElement.GetString();
                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            // 检查是否是 JSON 数组字符串（如 ["message", "email"]）
                            if (value.TrimStart().StartsWith("[") && value.TrimEnd().EndsWith("]"))
                            {
                                try
                                {
                                    var arrayValues = JsonSerializer.Deserialize<string[]>(value);
                                    if (arrayValues != null && arrayValues.Length > 0)
                                    {
                                        strategies.AddRange(arrayValues.Where(v => !string.IsNullOrWhiteSpace(v)));
                                    }
                                }
                                catch
                                {
                                    // 反序列化失败，回退到逗号分隔
                                    strategies.AddRange(value.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                        .Select(s => s.Trim()));
                                }
                            }
                            else
                            {
                                // 普通逗号分隔字符串
                                strategies.AddRange(value.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                    .Select(s => s.Trim()));
                            }
                        }
                    }
                }
                else if (strategyValue is string strValue)
                {
                    // 直接字符串
                    strategies.AddRange(strValue.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim()));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "解析通知策略失败");
        }

        return strategies;
    }

    /// <summary>
    /// 构建通知消息内容
    /// </summary>
    private string BuildNotificationMessage(string instanceCode, DateTime startTime, DateTime completeTime,
        string flowName, string reason, string? remark)
    {
        var statusText = reason switch
        {
            "完成" => "已完成",
            "终止" => "已终止",
            "取消" => "已取消",
            _ => "已结束"
        };

        var message = $"您发起的流程「{flowName}」{statusText}。\n";
        message += $"流程编码：{instanceCode}\n";
        message += $"发起时间：{startTime:yyyy-MM-dd HH:mm:ss}\n";
        message += $"完成时间：{completeTime:yyyy-MM-dd HH:mm:ss}";

        if (!string.IsNullOrWhiteSpace(remark))
        {
            message += $"\n备注：{remark}";
        }

        return message;
    }

    /// <summary>
    /// 发送站内通知
    /// </summary>
    private async Task SendInAppMessageAsync(IServiceProvider services, long userId, string? userName, string title, string message)
    {
        try
        {
            // 从服务作用域获取仓储服务
            var noticeRep = services.GetRequiredService<SqlSugarRepository<SysNotice>>();
            var noticeUserRep = services.GetRequiredService<SqlSugarRepository<SysNoticeUser>>();
            var chatHubContext = services.GetRequiredService<IHubContext<OnlineUserHub, IOnlineUserHub>>();

            // 1. 创建通知公告记录
            var notice = new SysNotice
            {
                Title = title,
                Content = message,
                Type = NoticeTypeEnum.NOTICE,
                PublicUserId = 0, // 系统消息
                PublicUserName = "系统",
                PublicTime = DateTime.Now,
                Status = NoticeStatusEnum.PUBLIC // 已发布
            };

            var noticeId = await noticeRep.AsInsertable(notice).ExecuteReturnSnowflakeIdAsync();

            // 2. 创建用户通知关联记录
            var noticeUser = new SysNoticeUser
            {
                NoticeId = noticeId,
                UserId = userId,
                ReadStatus = NoticeUserStatusEnum.UNREAD // 未读
            };

            await noticeUserRep.InsertAsync(noticeUser);

            // 3. 如果用户在线，发送实时推送
            var onlineUsers = SysCacheService.HashGetAll<OnlineUser>(CacheConst.KeyUserOnline);
            OnlineUser? onlineUser = null;
            if (onlineUsers != null && onlineUsers.Count > 0)
            {
                onlineUser = onlineUsers.FirstOrDefault(u => u.UserId == userId);
            }

            if (onlineUser != null && !string.IsNullOrWhiteSpace(onlineUser.ConnectionId))
            {
                // 构建实时通知消息
                var notificationData = new
                {
                    NoticeId = noticeId,
                    Title = title,
                    Content = message,
                    Type = "workflow",
                    PublicTime = DateTime.Now,
                    IsRead = false
                };

                // 通过 SignalR 推送实时通知
                await chatHubContext.Clients.Client(onlineUser.ConnectionId).ReceiveMessage(notificationData);
                _logger.LogDebug("实时通知已推送 - UserId: {UserId}", userId);
            }

            _logger.LogInformation("通知已创建 - NoticeId: {NoticeId}, UserId: {UserId}", noticeId, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发送站内通知失败 - UserId: {UserId}", userId);
        }
    }

    /// <summary>
    /// 从 Dictionary 中安全获取字符串值
    /// </summary>
    private string? GetStringValue(Dictionary<string, object> payload, string key)
    {
        if (!payload.ContainsKey(key) || payload[key] == null)
            return null;

        var value = payload[key];
        if (value is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == JsonValueKind.String)
                return jsonElement.GetString();
            if (jsonElement.ValueKind == JsonValueKind.Null)
                return null;
            return jsonElement.ToString();
        }

        return value.ToString();
    }

    /// <summary>
    /// 从 Dictionary 中安全获取整数值
    /// </summary>
    private int GetIntValue(Dictionary<string, object> payload, string key)
    {
        if (!payload.ContainsKey(key) || payload[key] == null)
            return 0;

        var value = payload[key];
        if (value is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == JsonValueKind.Number)
                return jsonElement.GetInt32();
            if (jsonElement.ValueKind == JsonValueKind.String)
            {
                int.TryParse(jsonElement.GetString(), out var result);
                return result;
            }
        }
        else if (value is int intValue)
        {
            return intValue;
        }
        else if (value is long longValue)
        {
            return (int)longValue;
        }

        int.TryParse(value?.ToString(), out var parsed);
        return parsed;
    }

    /// <summary>
    /// 从 Dictionary 中安全获取长整数值
    /// </summary>
    private long GetLongValue(Dictionary<string, object> payload, string key)
    {
        if (!payload.ContainsKey(key) || payload[key] == null)
            return 0L;

        var value = payload[key];
        if (value is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == JsonValueKind.Number)
                return jsonElement.GetInt64();
            if (jsonElement.ValueKind == JsonValueKind.String)
            {
                long.TryParse(jsonElement.GetString(), out var result);
                return result;
            }
        }
        else if (value is long longValue)
        {
            return longValue;
        }
        else if (value is int intValue)
        {
            return intValue;
        }

        long.TryParse(value?.ToString(), out var parsed);
        return parsed;
    }

    /// <summary>
    /// 从 Dictionary 中安全获取日期时间值
    /// </summary>
    private DateTime? GetDateTimeValue(Dictionary<string, object> payload, string key)
    {
        if (!payload.ContainsKey(key) || payload[key] == null)
            return null;

        var value = payload[key];
        if (value is JsonElement jsonElement)
        {
            if (jsonElement.ValueKind == JsonValueKind.String)
            {
                if (DateTime.TryParse(jsonElement.GetString(), out var result))
                    return result;
            }
        }
        else if (value is DateTime dateTime)
        {
            return dateTime;
        }

        if (DateTime.TryParse(value?.ToString(), out var parsed))
            return parsed;

        return null;
    }
}