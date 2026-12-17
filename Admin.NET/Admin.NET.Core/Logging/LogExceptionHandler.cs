// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.AspNetCore.Mvc.Controllers;
using System.Security.Claims;

namespace Admin.NET.Core.Logging;

/// <summary>
/// 全局异常处理
/// </summary>
public class LogExceptionHandler : IGlobalExceptionHandler, ISingleton
{
    private readonly IEventPublisher _eventPublisher;

    public LogExceptionHandler(IEventPublisher eventPublisher)
    {
        _eventPublisher = eventPublisher;
    }

    public async Task OnExceptionAsync(ExceptionContext context)
    {
        if (context?.Exception == null) return;

        // 记录文件日志
        Log.Error("全局异常", context.Exception);

        // 获取接口元数据
        var actionMethod = (context.ActionDescriptor as ControllerActionDescriptor)?.MethodInfo;
        var displayName = actionMethod?.GetCustomAttribute<DisplayNameAttribute>(true)?.DisplayName;

        // 构建异常日志实体
        var sysLogEx = new SysLogEx
        {
            // 用户信息
            Account = App.User?.FindFirstValue(ClaimConst.Account),
            RealName = App.User?.FindFirstValue(ClaimConst.RealName),

            // 接口信息
            ControllerName = actionMethod?.DeclaringType?.FullName,
            ActionName = actionMethod?.Name,
            DisplayTitle = displayName ?? actionMethod?.Name,

            // 异常详情
            Message = $"异常信息：{context.Exception.Message}\n异常来源：{context.Exception.Source ?? "未知"}\n堆栈信息：{context.Exception.StackTrace}",
            RequestParam = GetRequestParam(context.HttpContext.Request),

            // 请求信息
            HttpMethod = context.HttpContext.Request.Method,
            RequestUrl = context.HttpContext.Request.GetRequestUrlAddress(),
            RemoteIp = context.HttpContext.GetRemoteIpAddressToIPv4(),
            Browser = context.HttpContext.Request.Headers["User-Agent"].ToString(),

            // 追踪信息
            TraceId = App.GetTraceId() ?? Guid.NewGuid().ToString(),
            ThreadId = App.GetThreadId(),
            LogDateTime = DateTime.Now,
            LogLevel = LogLevel.Error
        };

        // 发布事件（写入数据库 + 发送邮件）
        await _eventPublisher.PublishAsync(new ChannelEventSource(nameof(AppEventSubscriber.CreateExLog), sysLogEx));
        await _eventPublisher.PublishAsync(nameof(AppEventSubscriber.SendErrorMail), sysLogEx);
    }

    /// <summary>
    /// 获取请求参数
    /// </summary>
    private static string GetRequestParam(HttpRequest request)
    {
        try
        {
            // GET 请求：从 QueryString 获取
            if (request.Method == "GET" && request.QueryString.HasValue)
                return request.QueryString.Value;

            // POST 请求：从 Body 获取
            if (request.Method == "POST" && request.ContentLength > 0)
            {
                request.EnableBuffering();
                using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                var body = reader.ReadToEnd();
                request.Body.Position = 0;
                return body;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}