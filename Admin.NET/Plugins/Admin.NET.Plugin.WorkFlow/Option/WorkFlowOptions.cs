// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Furion.ConfigurableOptions;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流业务模块实体查找配置（从 Plugins.NET.Application/Configuration/Workflow.json 读取）
/// </summary>
public sealed class WorkflowOptions
{
    /// <summary>
    /// 业务模块所在应用程序集当前缀（例如：YunJing.NET.Application）
    /// </summary>
    public string? BusinessModuleAssemblyPrefix { get; set; }

    /// <summary>
    /// 业务模块实体命名空间后缀（默认：.Entity.Demo）
    /// </summary>
    public string BusinessModuleEntityNamespaceSuffix { get; set; } = ".Entity.Demo";

    /// <summary>
    /// 额外可搜索的业务实体命名空间列表（完整命名空间）
    /// </summary>
    public List<string>? AdditionalEntityNamespaces { get; set; }
}

// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

/// <summary>
/// WorkFlow 配置选项
/// </summary>
public sealed class WorkFlowOptions : IConfigurableOptions
{
    /// <summary>
    /// 名称标识
    /// </summary>
    public string Name { get; set; } = "DefaultWorkFlow";

    /// <summary>
    /// 基础 URL
    /// </summary>
    public string BaseUrl { get; set; } = "http://localhost:5005";

    /// <summary>
    /// 业务模块审批完成回调路由模板。
    /// 支持占位符：{businessModule}、{businessModuleLower}
    /// </summary>
    public string BusinessModuleCallbackRouteTemplate { get; set; } = "/api/demo/{businessModuleLower}/workflow/callback";

    /// <summary>
    /// 业务模块所在应用程序集当前缀（例如：YunJing.NET.Application）
    /// </summary>
    public string BusinessModuleAssemblyPrefix { get; set; } = "Plugins.NET.Application";

    /// <summary>
    /// 业务模块实体命名空间后缀（默认：.Entity）
    /// </summary>
    public string BusinessModuleEntityNamespaceSuffix { get; set; } = ".Entity";

    /// <summary>
    /// 额外可搜索的业务实体命名空间列表（完整命名空间）
    /// </summary>
    public List<string>? AdditionalEntityNamespaces { get; set; } = new List<string>();

    /// <summary>
    /// 条件表达式评估配置
    /// </summary>
    public ConditionExpressionOptions ConditionExpression { get; set; } = new();

    /// <summary>
    /// 审批回调配置
    /// </summary>
    public CallbackOptions Callback { get; set; } = new();

    /// <summary>
    /// 工作流通知配置
    /// </summary>
    public NotificationOptions Notification { get; set; } = new();
}

/// <summary>
/// 审批回调配置选项
/// </summary>
public class CallbackOptions
{
    /// <summary>
    /// 回调超时时间（秒）
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// 重试间隔（秒）
    /// </summary>
    public int RetryIntervalSeconds { get; set; } = 5;

    /// <summary>
    /// 回调失败时是否影响主流程：true=不影响，false=影响（抛出异常）
    /// </summary>
    public bool IgnoreFailure { get; set; } = true;

    /// <summary>
    /// 是否记录详细的回调日志
    /// </summary>
    public bool EnableDetailedLogging { get; set; } = true;
}

/// <summary>
/// 工作流待办提醒配置选项
/// </summary>
public class NotificationOptions
{
    /// <summary>
    /// 通知失败时是否忽略（true=不阻塞流程）
    /// </summary>
    public bool IgnoreFailure { get; set; } = true;

    /// <summary>
    /// 待办提醒标题模板
    /// </summary>
    public string TitleTemplate { get; set; } = "工作流待办：{flowName}-{stepName}";

    /// <summary>
    /// 邮件内容模板（留空则使用默认 HTML 内容）
    /// </summary>
    public string EmailContentTemplate { get; set; } = string.Empty;

    /// <summary>
    /// 短信模板 Id（留空则跳过短信发送）
    /// </summary>
    public string SmsTemplateId { get; set; } = string.Empty;

    /// <summary>
    /// 短信模板参数。阿里云通常为 JSON 对象，腾讯云可使用 JSON 数组。
    /// </summary>
    public string SmsTemplateParamTemplate { get; set; } = "{\"title\":\"{title}\",\"flowName\":\"{flowName}\",\"stepName\":\"{stepName}\",\"starterName\":\"{starterName}\"}";
}

/// <summary>
/// 条件表达式评估配置选项
/// </summary>
public class ConditionExpressionOptions
{
    /// <summary>
    /// 表达式为空时的默认行为：true=通过，false=拒绝
    /// </summary>
    public bool DefaultWhenEmpty { get; set; } = true;

    /// <summary>
    /// 表单数据为空时的默认行为：true=通过，false=拒绝
    /// </summary>
    public bool DefaultWhenFormDataEmpty { get; set; } = false;

    /// <summary>
    /// 字段不存在时的默认行为：true=通过，false=拒绝
    /// </summary>
    public bool DefaultWhenFieldNotFound { get; set; } = false;

    /// <summary>
    /// 表达式解析失败时的默认行为：true=通过，false=拒绝
    /// </summary>
    public bool DefaultWhenParseFailed { get; set; } = false;

    /// <summary>
    /// 是否记录详细的评估日志
    /// </summary>
    public bool EnableDetailedLogging { get; set; } = true;
}