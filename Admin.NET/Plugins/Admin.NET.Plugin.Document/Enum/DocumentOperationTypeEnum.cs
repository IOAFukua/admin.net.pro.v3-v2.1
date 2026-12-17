// Admin.NET 项目的版权、商标、专利和其他相关权利受相关法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档操作类型枚举
/// </summary>
public enum DocumentOperationTypeEnum
{
    /// <summary>
    /// 上传
    /// </summary>
    Upload = 1,

    /// <summary>
    /// 下载
    /// </summary>
    Download = 2,

    /// <summary>
    /// 预览
    /// </summary>
    Preview = 3,

    /// <summary>
    /// 删除
    /// </summary>
    Delete = 4,

    /// <summary>
    /// 分享
    /// </summary>
    Share = 5,

    /// <summary>
    /// 重命名
    /// </summary>
    Rename = 6,

    /// <summary>
    /// 移动
    /// </summary>
    Move = 7,

    /// <summary>
    /// 复制
    /// </summary>
    Copy = 8,

    /// <summary>
    /// 恢复
    /// </summary>
    Restore = 9,

    /// <summary>
    /// 彻底删除
    /// </summary>
    DeletePermanently = 10,
}