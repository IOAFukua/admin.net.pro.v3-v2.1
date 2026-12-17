// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Furion.ConfigurableOptions;

namespace Admin.NET.Plugin.Document;

/// <summary>
/// Document配置选项
/// </summary>
public sealed class DocumentOptions : IConfigurableOptions
{
    /// <summary>
    /// 预览地址
    /// </summary>
    public string PreUrl { get; set; } = string.Empty;

    /// <summary>
    /// 命名规则配置
    /// </summary>
    public DocumentNamingConfig Naming { get; set; } = new();

    /// <summary>
    /// 存储路径配置
    /// </summary>
    public DocumentStorageConfig Storage { get; set; } = new();
}

/// <summary>
/// 文档命名配置
/// </summary>
public class DocumentNamingConfig
{
    /// <summary>
    /// 编号前缀
    /// </summary>
    public string NumberPrefix { get; set; } = "DOC";

    /// <summary>
    /// 编号规则（支持占位符：{yyyy}年，{MM}月，{dd}日，{HH}时，{mm}分，{ss}秒，{No}序号）
    /// </summary>
    public string NumberRule { get; set; } = "{yyyy}{MM}{dd}-{No}";
}

/// <summary>
/// 文档存储配置
/// </summary>
public class DocumentStorageConfig
{
    /// <summary>
    /// 基础路径
    /// </summary>
    public string BasePath { get; set; } = "upload";

    /// <summary>
    /// 是否按分类路径存储
    /// </summary>
    public bool UseCategoryPath { get; set; } = true;

    /// <summary>
    /// 是否按日期路径存储
    /// </summary>
    public bool UseDatePath { get; set; } = true;
}