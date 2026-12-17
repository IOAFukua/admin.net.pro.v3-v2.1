// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 更新文档输入
/// </summary>
public class DocumentUpdateInput
{
    /// <summary>
    /// 文档ID
    /// </summary>
    [Required(ErrorMessage = "文档ID不能为空")]
    public long Id { get; set; }

    /// <summary>
    /// 文档名称
    /// </summary>
    [MaxLength(255, ErrorMessage = "文档名称长度不能超过255")]
    public string? Name { get; set; }

    /// <summary>
    /// 分类ID
    /// </summary>
    public long? CategoryId { get; set; }

    /// <summary>
    /// 描述
    /// </summary>
    [MaxLength(500, ErrorMessage = "描述长度不能超过500")]
    public string? Description { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public DocumentStatusEnum? Status { get; set; }

    /// <summary>
    /// 标签ID列表
    /// </summary>
    public List<long>? TagIds { get; set; }

    /// <summary>
    /// 排序码
    /// </summary>
    public int? Sort { get; set; }
}