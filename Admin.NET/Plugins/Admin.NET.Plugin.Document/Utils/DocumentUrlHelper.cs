// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档文件访问地址帮助类
/// </summary>
public static class DocumentUrlHelper
{
    /// <summary>
    /// 将 SysFile 存储的相对路径转为可访问的完整地址（用于在线预览）
    /// </summary>
    /// <param name="fileUrl">文件地址（相对或绝对）</param>
    /// <param name="preUrl">预览前缀，为空时读取 Document.preUrl，仍为空则使用当前请求 Host</param>
    public static string? ResolveFileUrl(string? fileUrl, string? preUrl = null)
    {
        if (string.IsNullOrWhiteSpace(fileUrl))
            return fileUrl;

        var trimmed = fileUrl.Trim();
        // 已是 MinIO/OSS/CDN 等完整外链，不再拼接 preUrl
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return trimmed;

        if (string.IsNullOrWhiteSpace(preUrl))
            preUrl = App.GetConfig<DocumentOptions>("Document")?.PreUrl;

        if (string.IsNullOrWhiteSpace(preUrl))
        {
            var request = App.HttpContext?.Request;
            if (request != null)
                preUrl = $"{request.Scheme}://{request.Host}{request.PathBase}";
        }

        if (string.IsNullOrWhiteSpace(preUrl))
            return trimmed.StartsWith('/') ? trimmed : "/" + trimmed;

        preUrl = preUrl.TrimEnd('/');
        var path = trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
        return preUrl + path;
    }
}