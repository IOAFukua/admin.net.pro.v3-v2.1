// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Core.Service;

/// <summary>
/// 生成网页授权Url
/// </summary>
public class GenAuthUrlInput
{
    /// <summary>
    /// RedirectUrl
    /// </summary>
    public string RedirectUrl { get; set; }

    /// <summary>
    /// Scope
    /// </summary>
    public string Scope { get; set; }

    /// <summary>
    /// State
    /// </summary>
    public string State { get; set; }
}

/// <summary>
/// 获取微信用户OpenId
/// </summary>
public class WechatOAuth2Input
{
    /// <summary>
    /// Code
    /// </summary>
    [Required(ErrorMessage = "Code不能为空"), MinLength(10, ErrorMessage = "Code错误")]
    public string Code { get; set; }
}

/// <summary>
/// 微信用户登录
/// </summary>
public class WechatUserLogin
{
    /// <summary>
    /// OpenId
    /// </summary>
    [Required(ErrorMessage = "微信标识不能为空"), MinLength(10, ErrorMessage = "微信标识长错误")]
    public string OpenId { get; set; }
}

public class WechatBindLoginInput : LoginInput
{
    [Required(ErrorMessage = "微信标识不能为空"), MinLength(10, ErrorMessage = "微信标识长错误")]
    public string OpenId { get; set; }
}

public class WechatBindMpUserInput
{
    [Required(ErrorMessage = "微信标识不能为空"), MinLength(10, ErrorMessage = "微信标识长错误")]
    public string OpenId { get; set; }

    [Required(ErrorMessage = "账号不能为空")]
    public string Account { get; set; }

    [Required(ErrorMessage = "密码不能为空")]
    public string Password { get; set; }

    public long? TenantId { get; set; }
}

public class WechatFollowerOpenIdListInput
{
    public string? NextOpenId { get; set; }
}

public class WechatUserBasicInfoInput
{
    [Required(ErrorMessage = "OpenId不能为空")]
    public string OpenId { get; set; }

    public string? Lang { get; set; }
}

public class WechatBatchUserBasicInfoInput
{
    [Required(ErrorMessage = "OpenIdList不能为空")]
    public List<string> OpenIdList { get; set; }

    public string? Lang { get; set; }
}

/// <summary>
/// 获取配置签名
/// </summary>
public class SignatureInput
{
    /// <summary>
    /// Url
    /// </summary>
    public string Url { get; set; }
}

/// <summary>
/// 获取消息模板列表
/// </summary>
public class MessageTemplateSendInput
{
    /// <summary>
    /// 订阅模板Id(与 TemplateTitle 必须填一个 )，优先用TemplateId
    /// </summary>
    public string TemplateId { get; set; }

    /// <summary>
    /// 订阅名称(与 TemplateId 必须填一个 )，优先用TemplateId
    /// </summary>
    public string TemplateTitle { get; set; }

    /// <summary>
    /// 接收者的OpenId
    /// </summary>
    [Required(ErrorMessage = "接收者的OpenId不能为空")]
    public string ToUserOpenId { get; set; }

    /// <summary>
    /// 模板数据，格式形如 { "key1": { "value": any }, "key2": { "value": any } }
    /// </summary>
    [Required(ErrorMessage = "模板数据不能为空")]
    public Dictionary<string, CgibinMessageSubscribeSendRequest.Types.DataItem> Data { get; set; }

    /// <summary>
    /// 模板跳转链接
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// 所需跳转到小程序的具体页面路径，支持带参数,（示例index?foo=bar）
    /// </summary>
    public string MiniProgramPagePath { get; set; }

    /// <summary>
    /// 小程序ID，如果不传就用后台配置的ID
    /// </summary>

    public string? MiniProgramAppId { get; set; }
}

/// <summary>
/// 删除消息模板
/// </summary>
public class DeleteMessageTemplateInput
{
    /// <summary>
    /// 订阅模板Id
    /// </summary>
    [Required(ErrorMessage = "订阅模板Id不能为空")]
    public string TemplateId { get; set; }
}

public class UploadAvatarInput
{
    /// <summary>
    /// 小程序用户身份标识
    /// </summary>
    [Required(ErrorMessage = "OpenId不能为空")]
    public string OpenId { get; set; }

    /// <summary>
    /// 文件
    /// </summary>
    [Required]
    public IFormFile File { get; set; }

    /// <summary>
    /// 文件类型
    /// </summary>
    public string FileType { get; set; }

    /// <summary>
    /// 文件路径
    /// </summary>
    public string Path { get; set; }
}

public class UploadAvatarBase64Input
{
    /// <summary>
    /// 小程序用户身份标识
    /// </summary>
    [Required(ErrorMessage = "OpenId不能为空")]
    public string OpenId { get; set; }

    /// <summary>
    /// 文件内容
    /// </summary>
    [Required]
    public string FileDataBase64 { get; set; }

    /// <summary>
    /// 文件名
    /// </summary>
    public string FileName { get; set; }
}

public class SetNickNameInput
{
    /// <summary>
    /// 小程序用户身份标识
    /// </summary>
    [Required(ErrorMessage = "OpenId不能为空")]
    public string OpenId { get; set; }

    /// <summary>
    /// 昵称
    /// </summary>
    [Required(ErrorMessage = "昵称不能为空")]
    public string NickName { get; set; }
}

public class SendKfTextMessageInput
{
    [Required(ErrorMessage = "OpenId不能为空"), MinLength(10, ErrorMessage = "OpenId长度错误")]
    public string OpenId { get; set; }

    [Required(ErrorMessage = "消息内容不能为空"), MaxLength(2048, ErrorMessage = "消息内容过长")]
    public string Content { get; set; }
}

public class SendKfImageMessageInput
{
    [Required(ErrorMessage = "OpenId不能为空"), MinLength(10, ErrorMessage = "OpenId长度错误")]
    public string OpenId { get; set; }

    [Required(ErrorMessage = "MediaId不能为空"), MinLength(5, ErrorMessage = "MediaId长度错误")]
    public string MediaId { get; set; }
}

public class SendKfLinkMessageInput
{
    [Required(ErrorMessage = "OpenId不能为空"), MinLength(10, ErrorMessage = "OpenId长度错误")]
    public string OpenId { get; set; }

    [Required(ErrorMessage = "标题不能为空"), MaxLength(128, ErrorMessage = "标题过长")]
    public string Title { get; set; }

    [MaxLength(512, ErrorMessage = "描述过长")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "链接不能为空"), MaxLength(2048, ErrorMessage = "链接过长")]
    public string Url { get; set; }

    [Required(ErrorMessage = "封面图链接不能为空"), MaxLength(2048, ErrorMessage = "封面图链接过长")]
    public string ThumbUrl { get; set; }
}

public class UploadKfMediaInput
{
    [Required(ErrorMessage = "文件不能为空")]
    public IFormFile File { get; set; }

    public string Type { get; set; } = "image";
}