// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档命名帮助类
/// </summary>
public static class DocumentNamingHelper
{
    /// <summary>
    /// 生成文档编号
    /// </summary>
    /// <param name="prefix">前缀</param>
    /// <param name="rule">规则</param>
    /// <param name="sequenceNo">序号</param>
    /// <returns>文档编号</returns>
    public static string GenerateDocumentNo(string prefix, string rule, int sequenceNo = 0)
    {
        var now = DateTime.Now;
        var number = rule
            .Replace("{yyyy}", now.ToString("yyyy"))
            .Replace("{MM}", now.ToString("MM"))
            .Replace("{dd}", now.ToString("dd"))
            .Replace("{HH}", now.ToString("HH"))
            .Replace("{mm}", now.ToString("mm"))
            .Replace("{ss}", now.ToString("ss"))
            .Replace("{No}", sequenceNo.ToString("D4"));

        return $"{prefix}-{number}";
    }

    /// <summary>
    /// 规范化文件名
    /// </summary>
    /// <param name="fileName">原文件名</param>
    /// <returns>规范化后的文件名</returns>
    public static string NormalizeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return "未命名文件";

        // 移除非法字符
        var invalidChars = Path.GetInvalidFileNameChars();
        var normalized = new string(fileName.Where(c => !invalidChars.Contains(c)).ToArray());

        // 移除前后空格
        normalized = normalized.Trim();

        // 如果为空，使用默认名称
        if (string.IsNullOrWhiteSpace(normalized))
            normalized = "未命名文件";

        return normalized;
    }

    /// <summary>
    /// 处理重名（添加序号）
    /// </summary>
    /// <param name="fileName">文件名</param>
    /// <param name="existingNames">已存在的文件名列表</param>
    /// <returns>处理后的文件名</returns>
    public static string HandleDuplicateName(string fileName, List<string> existingNames)
    {
        if (!existingNames.Contains(fileName))
            return fileName;

        var extension = Path.GetExtension(fileName);
        var nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
        var counter = 1;

        string newFileName;
        do
        {
            newFileName = $"{nameWithoutExt}({counter}){extension}";
            counter++;
        } while (existingNames.Contains(newFileName) && counter < 1000);

        return newFileName;
    }

    /// <summary>
    /// 生成唯一文件名（基于时间戳）
    /// </summary>
    /// <param name="originalFileName">原始文件名</param>
    /// <returns>唯一文件名</returns>
    public static string GenerateUniqueFileName(string originalFileName)
    {
        var extension = Path.GetExtension(originalFileName);
        var nameWithoutExt = Path.GetFileNameWithoutExtension(originalFileName);
        var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
        var random = new Random().Next(1000, 9999);

        return $"{nameWithoutExt}_{timestamp}_{random}{extension}";
    }
}