// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档分类种子数据
/// </summary>
// [IncreSeed]
public class DocumentCategorySeedData : ISqlSugarEntitySeedData<DocumentCategory>
{
    /// <summary>
    /// 种子数据
    /// </summary>
    /// <returns></returns>
    public IEnumerable<DocumentCategory> HasData()
    {
        return
        [
            new DocumentCategory{ Id=1302000000000, ParentId=0, Name="全部文档", Code="ALL", Sort=0, Icon="ele-DocumentCopy", Description="所有文档的根分类"},

            new DocumentCategory{ Id=1302000000010, ParentId=1302000000000, Name="办公文档", Code="OFFICE", Sort=100, Icon="ele-Document", Description="Office办公文档"},
            new DocumentCategory{ Id=1302000000011, ParentId=760000000000010, Name="Word文档", Code="WORD", Sort=110, Icon="ele-Document", Description="Word文档"},
            new DocumentCategory{ Id=1302000000012, ParentId=760000000000010, Name="Excel表格", Code="EXCEL", Sort=120, Icon="ele-Document", Description="Excel表格"},
            new DocumentCategory{ Id=1302000000013, ParentId=760000000000010, Name="PPT演示", Code="PPT", Sort=130, Icon="ele-Document", Description="PPT演示文档"},

            new DocumentCategory{ Id=1302000000020, ParentId=1302000000000, Name="图片资料", Code="IMAGE", Sort=200, Icon="ele-Picture", Description="图片资料"},
            new DocumentCategory{ Id=1302000000030, ParentId=1302000000000, Name="PDF文档", Code="PDF", Sort=300, Icon="ele-Document", Description="PDF文档"},
            new DocumentCategory{ Id=1302000000040, ParentId=1302000000000, Name="压缩文件", Code="ARCHIVE", Sort=400, Icon="ele-Collection", Description="压缩文件"},
            new DocumentCategory{ Id=1302000000050, ParentId=1302000000000, Name="影音文档", Code="MEDIA", Sort=500, Icon="ele-VideoPlay", Description="视频、音频等影音文件"},
            new DocumentCategory{ Id=1302000000060, ParentId=1302000000000, Name="其他文件", Code="OTHER", Sort=900, Icon="ele-Ticket", Description="其他类型文件"}
        ];
    }
}