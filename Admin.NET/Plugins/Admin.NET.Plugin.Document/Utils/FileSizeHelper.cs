// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文件大小帮助类
/// </summary>
public static class FileSizeHelper
{
    /// <summary>
    /// 格式化文件大小
    /// </summary>
    /// <param name="sizeKb">文件大小（KB）</param>
    /// <returns>格式化后的文件大小字符串</returns>
    public static string FormatFileSize(long sizeKb)
    {
        if (sizeKb < 1024)
            return $"{sizeKb} KB";

        var sizeMb = sizeKb / 1024.0;
        if (sizeMb < 1024)
            return $"{sizeMb:F2} MB";

        var sizeGb = sizeMb / 1024.0;
        return $"{sizeGb:F2} GB";
    }

    /// <summary>
    /// 格式化文件大小（从字节）
    /// </summary>
    /// <param name="sizeBytes">文件大小（字节）</param>
    /// <returns>格式化后的文件大小字符串</returns>
    public static string FormatFileSizeFromBytes(long sizeBytes)
    {
        var sizeKb = sizeBytes / 1024.0;
        return FormatFileSize((long)sizeKb);
    }

    /// <summary>
    /// 验证文件大小是否超过限制
    /// </summary>
    /// <param name="sizeKb">文件大小（KB）</param>
    /// <param name="maxSizeKb">最大文件大小（KB）</param>
    /// <returns>是否超过限制</returns>
    public static bool IsExceedMaxSize(long sizeKb, long maxSizeKb)
    {
        return sizeKb > maxSizeKb;
    }

    /// <summary>
    /// 验证文件大小是否超过限制（从字节）
    /// </summary>
    /// <param name="sizeBytes">文件大小（字节）</param>
    /// <param name="maxSizeKb">最大文件大小（KB）</param>
    /// <returns>是否超过限制</returns>
    public static bool IsExceedMaxSizeFromBytes(long sizeBytes, long maxSizeKb)
    {
        var sizeKb = sizeBytes / 1024.0;
        return sizeKb > maxSizeKb;
    }
}