// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文件类型帮助类
/// </summary>
public static class FileTypeHelper
{
    /// <summary>
    /// 根据扩展名获取文档类型
    /// </summary>
    /// <param name="extension">文件扩展名（不含点）</param>
    /// <returns>文档类型</returns>
    public static DocumentTypeEnum GetDocumentTypeByExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return DocumentTypeEnum.Other;

        var ext = extension.TrimStart('.').ToLower();

        return ext switch
        {
            "doc" or "docx" => DocumentTypeEnum.Word,
            "xls" or "xlsx" => DocumentTypeEnum.Excel,
            "ppt" or "pptx" => DocumentTypeEnum.Ppt,
            "pdf" => DocumentTypeEnum.Pdf,
            "txt" => DocumentTypeEnum.Txt,
            "jpg" or "jpeg" or "png" or "gif" or "bmp" or "svg" or "webp" => DocumentTypeEnum.Image,
            "zip" => DocumentTypeEnum.Zip,
            "rar" or "7z" => DocumentTypeEnum.Rar,
            "mp4" or "avi" or "mov" or "wmv" or "flv" or "mkv" => DocumentTypeEnum.Video,
            "mp3" or "wav" or "wma" or "flac" or "aac" => DocumentTypeEnum.Audio,
            _ => DocumentTypeEnum.Other
        };
    }

    /// <summary>
    /// 根据文件名获取文档类型
    /// </summary>
    /// <param name="fileName">文件名</param>
    /// <returns>文档类型</returns>
    public static DocumentTypeEnum GetDocumentTypeByFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return DocumentTypeEnum.Other;

        var extension = Path.GetExtension(fileName);
        return GetDocumentTypeByExtension(extension);
    }

    /// <summary>
    /// 获取MIME类型
    /// </summary>
    /// <param name="extension">文件扩展名</param>
    /// <returns>MIME类型</returns>
    public static string GetMimeType(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return "application/octet-stream";

        var ext = extension.TrimStart('.').ToLower();

        return ext switch
        {
            "doc" => "application/msword",
            "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "xls" => "application/vnd.ms-excel",
            "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "ppt" => "application/vnd.ms-powerpoint",
            "pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            "pdf" => "application/pdf",
            "txt" => "text/plain",
            "jpg" or "jpeg" => "image/jpeg",
            "png" => "image/png",
            "gif" => "image/gif",
            "bmp" => "image/bmp",
            "svg" => "image/svg+xml",
            "zip" => "application/zip",
            "rar" => "application/x-rar-compressed",
            "mp4" => "video/mp4",
            "mp3" => "audio/mpeg",
            _ => "application/octet-stream"
        };
    }

    /// <summary>
    /// 判断是否可以使用vue-office预览
    /// </summary>
    /// <param name="documentType">文档类型</param>
    /// <returns>是否支持预览</returns>
    public static bool CanPreviewWithVueOffice(DocumentTypeEnum documentType)
    {
        return documentType switch
        {
            DocumentTypeEnum.Word or DocumentTypeEnum.Excel or DocumentTypeEnum.Pdf => true,
            _ => false
        };
    }

    /// <summary>
    /// 获取预览组件名称
    /// </summary>
    /// <param name="documentType">文档类型</param>
    /// <returns>预览组件名称</returns>
    public static string GetPreviewComponentName(DocumentTypeEnum documentType)
    {
        return documentType switch
        {
            DocumentTypeEnum.Word => "vue-office-docx",
            DocumentTypeEnum.Excel => "vue-office-excel",
            DocumentTypeEnum.Pdf => "vue-office-pdf",
            DocumentTypeEnum.Image => "image-viewer",
            DocumentTypeEnum.Txt => "code-viewer",
            _ => "iframe"
        };
    }
}