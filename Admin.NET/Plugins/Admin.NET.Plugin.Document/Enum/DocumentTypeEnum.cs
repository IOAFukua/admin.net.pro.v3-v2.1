// Admin.NET 项目的版权、商标、专利和其他相关权利受相关法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

////////////////////////////////////////////////////////////////////
// 作者：Admin.NET
// 时间：2025-01-27
////////////////////////////////////////////////////////////////////

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档类型枚举
/// </summary>
public enum DocumentTypeEnum
{
    /// <summary>
    /// Word
    /// </summary>
    Word = 1,

    /// <summary>
    /// Excel
    /// </summary>
    Excel = 2,

    /// <summary>
    /// PDF
    /// </summary>
    Pdf = 3,

    /// <summary>
    /// PPT
    /// </summary>
    Ppt = 4,

    /// <summary>
    /// TXT
    /// </summary>
    Txt = 5,

    /// <summary>
    /// 视频
    /// </summary>
    Video = 6,

    /// <summary>
    /// 音频
    /// </summary>
    Audio = 7,

    /// <summary>
    /// 图片
    /// </summary>
    Image = 8,

    /// <summary>
    /// ZIP压缩包
    /// </summary>
    Zip = 9,

    /// <summary>
    /// RAR压缩包
    /// </summary>
    Rar = 10,

    /// <summary>
    /// 其他
    /// </summary>
    Other = 99,
}

/// <summary>
/// 文档类型枚举扩展方法
/// </summary>
public static class DocumentTypeEnumExtensions
{
    /// <summary>
    /// 获取文件扩展名列表
    /// </summary>
    /// <param name="documentType">文档类型</param>
    /// <returns>扩展名列表</returns>
    public static List<string> GetExtensions(this DocumentTypeEnum documentType)
    {
        return documentType switch
        {
            DocumentTypeEnum.Word => new List<string> { ".doc", ".docx" },
            DocumentTypeEnum.Excel => new List<string> { ".xls", ".xlsx" },
            DocumentTypeEnum.Ppt => new List<string> { ".ppt", ".pptx" },
            DocumentTypeEnum.Pdf => new List<string> { ".pdf" },
            DocumentTypeEnum.Txt => new List<string> { ".txt" },
            DocumentTypeEnum.Image => new List<string> { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".svg", ".webp" },
            DocumentTypeEnum.Zip => new List<string> { ".zip" },
            DocumentTypeEnum.Rar => new List<string> { ".rar", ".7z" },
            DocumentTypeEnum.Video => new List<string> { ".mp4", ".avi", ".mov", ".wmv", ".flv", ".mkv" },
            DocumentTypeEnum.Audio => new List<string> { ".mp3", ".wav", ".wma", ".flac", ".aac" },
            _ => new List<string>()
        };
    }

    /// <summary>
    /// 获取文档类型显示名称
    /// </summary>
    /// <param name="documentType">文档类型</param>
    /// <returns>显示名称</returns>
    public static string GetDisplayName(this DocumentTypeEnum documentType)
    {
        return documentType switch
        {
            DocumentTypeEnum.Word => "Word文档",
            DocumentTypeEnum.Excel => "Excel表格",
            DocumentTypeEnum.Ppt => "PPT演示",
            DocumentTypeEnum.Pdf => "PDF文档",
            DocumentTypeEnum.Txt => "文本文件",
            DocumentTypeEnum.Image => "图片",
            DocumentTypeEnum.Zip => "ZIP压缩包",
            DocumentTypeEnum.Rar => "RAR压缩包",
            DocumentTypeEnum.Video => "视频",
            DocumentTypeEnum.Audio => "音频",
            _ => "其他"
        };
    }
}