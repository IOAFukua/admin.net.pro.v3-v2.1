// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档管理相关常量
/// </summary>
[Const("Document 相关常量")]
public class DocumentConst
{
    /// <summary>
    /// API分组名称
    /// </summary>
    public const string GroupName = "Document";

    /// <summary>
    /// 默认存储路径模板
    /// </summary>
    public const string DefaultStoragePath = "upload/{yyyy}/{MM}/{dd}";

    /// <summary>
    /// 默认文档编号前缀
    /// </summary>
    public const string DefaultNumberPrefix = "DOC";

    /// <summary>
    /// 默认文档编号规则
    /// </summary>
    public const string DefaultNumberRule = "{yyyy}{MM}{dd}-{No}";

    /// <summary>
    /// 支持的Office文档扩展名
    /// </summary>
    public static readonly string[] OfficeExtensions = { ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx" };

    /// <summary>
    /// 支持的图片扩展名
    /// </summary>
    public static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".webp" };

    /// <summary>
    /// 支持的压缩包扩展名
    /// </summary>
    public static readonly string[] ArchiveExtensions = { ".zip", ".rar", ".7z" };

    /// <summary>
    /// 支持的视频扩展名
    /// </summary>
    public static readonly string[] VideoExtensions = { ".mp4", ".avi", ".mov", ".wmv", ".flv", ".mkv" };

    /// <summary>
    /// 支持的音频扩展名
    /// </summary>
    public static readonly string[] AudioExtensions = { ".mp3", ".wav", ".wma", ".flac", ".aac" };
}