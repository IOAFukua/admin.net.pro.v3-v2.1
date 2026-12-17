// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Newtonsoft.Json;

namespace Admin.NET.Core.Service;

/// <summary>
/// 微信公众号服务 🧩
/// </summary>
[ApiDescriptionSettings(Order = 230, Description = "微信公众号")]
public class SysWechatService : IDynamicApiController, ITransient
{
    private static readonly List<WechatMpMessageInterceptor> wechatMpMessageHandlers = [];

    public static void AddMpMessageInterceptor(WechatMpMessageInterceptor eh, int order)
    {
        eh.Order = order;
        wechatMpMessageHandlers.Add(eh);
        wechatMpMessageHandlers.Sort((a, b) => b.Order - a.Order);
    }

    public static async Task InvokeMpMessageInterceptor(WechatMpMessageCallbackContext context)
    {
        var clonedContext = context.Clone();
        await Task.Run(async () =>
        {
            foreach (var eh in wechatMpMessageHandlers)
            {
                try
                {
                    $"InvokeMpMessageInterceptor 中执行公众号消息推送回调{eh.GetType().Name}".LogInformation();
                    if (!await eh.MessageReceived(clonedContext.Clone()))
                        break;
                }
                catch (Exception ex)
                {
                    $"InvokeMpMessageInterceptor 中执行公众号消息推送回调{eh.GetType().Name}出错".LogError(ex);
                }
            }
        });
    }

    private readonly SqlSugarRepository<SysOAuthUser> _sysOAuthUserRep;
    private readonly WechatApiClientFactory _wechatApiClientFactory;
    private readonly WechatApiClient _wechatApiClient;
    private readonly SysAuthService _sysAuthService;

    public SysWechatService(
        UserManager userManager,
        SysAuthService sysAuthService,
        SysConfigService sysConfigService,
        SqlSugarRepository<SysOAuthUser> sysOAuthUserRep,
        WechatApiClientFactory wechatApiClientFactory)
    {
        _sysAuthService = sysAuthService;
        _sysOAuthUserRep = sysOAuthUserRep;
        _wechatApiClientFactory = wechatApiClientFactory;
        _wechatApiClient = wechatApiClientFactory.CreateWechatClient();
    }

    /// <summary>
    /// 生成网页授权Url 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [AllowAnonymous]
    [DisplayName("生成网页授权Url")]
    public string GenAuthUrl(GenAuthUrlInput input)
    {
        return _wechatApiClient.GenerateParameterizedUrlForConnectOAuth2Authorize(input.RedirectUrl, input.Scope, input.State);
    }

    /// <summary>
    /// 获取微信用户OpenId 🔖
    /// </summary>
    /// <param name="input"></param>
    [AllowAnonymous]
    [DisplayName("获取微信用户OpenId")]
    public async Task<string> SnsOAuth2([FromQuery] WechatOAuth2Input input)
    {
        var reqOAuth2 = new SnsOAuth2AccessTokenRequest()
        {
            Code = input.Code,
        };
        var resOAuth2 = await _wechatApiClient.ExecuteSnsOAuth2AccessTokenAsync(reqOAuth2);
        if (resOAuth2.ErrorCode != (int)WechatReturnCodeEnum.请求成功)
            throw Oops.Oh(resOAuth2.ErrorMessage + " " + resOAuth2.ErrorCode);

        var wxUser = await _sysOAuthUserRep.GetFirstAsync(p => p.OpenId == resOAuth2.OpenId);
        if (wxUser == null)
        {
            var reqUserInfo = new SnsUserInfoRequest()
            {
                OpenId = resOAuth2.OpenId,
                AccessToken = resOAuth2.AccessToken,
            };
            var resUserInfo = await _wechatApiClient.ExecuteSnsUserInfoAsync(reqUserInfo);
            wxUser = resUserInfo.Adapt<SysOAuthUser>();
            wxUser.Avatar = resUserInfo.HeadImageUrl;
            wxUser.NickName = resUserInfo.Nickname;
            wxUser.OpenId = resOAuth2.OpenId;
            wxUser.UnionId = resOAuth2.UnionId;
            wxUser.AccessToken = resOAuth2.AccessToken;
            wxUser.RefreshToken = resOAuth2.RefreshToken;
            wxUser = await _sysOAuthUserRep.AsInsertable(wxUser).ExecuteReturnEntityAsync();
        }
        else
        {
            wxUser.AccessToken = resOAuth2.AccessToken;
            wxUser.RefreshToken = resOAuth2.RefreshToken;
            await _sysOAuthUserRep.AsUpdateable(wxUser).IgnoreColumns(true).ExecuteCommandAsync();
        }

        return resOAuth2.OpenId;
    }

    [AllowAnonymous]
    [DisplayName("获取公众号OpenId(不入库)")]
    [HttpGet]
    public async Task<string> SnsOAuth2OpenId([FromQuery] WechatOAuth2Input input)
    {
        var reqOAuth2 = new SnsOAuth2AccessTokenRequest()
        {
            Code = input.Code,
        };
        var resOAuth2 = await _wechatApiClient.ExecuteSnsOAuth2AccessTokenAsync(reqOAuth2);
        if (resOAuth2.ErrorCode != (int)WechatReturnCodeEnum.请求成功)
            throw Oops.Oh(resOAuth2.ErrorMessage + " " + resOAuth2.ErrorCode);

        return resOAuth2.OpenId;
    }

    [AllowAnonymous]
    [DisplayName("绑定公众号OpenId到账号密码")]
    public async Task<dynamic> BindMpOpenId(WechatBindMpUserInput input)
    {
        var tenantId = input.TenantId ?? SqlSugarConst.DefaultTenantId;
        var user = await _sysAuthService.GetLoginUser(tenantId, account: input.Account);
        VerifyPlainPassword(input.Password, user);

        var existedBinding = await _sysOAuthUserRep.AsQueryable().ClearFilter<ITenantIdFilter>()
            .FirstAsync(p => p.UserId == user.Id && p.PlatformType == PlatformTypeEnum.微信公众号 && p.OpenId != input.OpenId);
        if (existedBinding != null) throw Oops.Oh("该账号已绑定其他微信用户");

        var wxUser = await _sysOAuthUserRep.AsQueryable().ClearFilter<ITenantIdFilter>()
            .FirstAsync(p => p.OpenId == input.OpenId && p.PlatformType == PlatformTypeEnum.微信公众号);

        if (wxUser != null && wxUser.UserId > 0 && wxUser.UserId != user.Id) throw Oops.Oh("该微信用户已绑定其他账号");

        if (wxUser == null)
        {
            wxUser = await _sysOAuthUserRep.AsInsertable(new SysOAuthUser
            {
                UserId = user.Id,
                PlatformType = PlatformTypeEnum.微信公众号,
                OpenId = input.OpenId,
                Account = user.Account,
                Mobile = user.Phone,
                Email = user.Email,
                Avatar = user.Avatar,
                NickName = string.IsNullOrWhiteSpace(user.NickName) ? (string.IsNullOrWhiteSpace(user.RealName) ? user.Account : user.RealName) : user.NickName
            }).ExecuteReturnEntityAsync();

            return new { inserted = true, openId = wxUser.OpenId, userId = wxUser.UserId };
        }

        if (wxUser.UserId != user.Id || wxUser.UserId == 0)
        {
            wxUser.UserId = user.Id;
            wxUser.Account = user.Account;
            wxUser.Mobile = user.Phone;
            wxUser.Email = user.Email;
            wxUser.Avatar = string.IsNullOrWhiteSpace(wxUser.Avatar) ? user.Avatar : wxUser.Avatar;
            wxUser.NickName = string.IsNullOrWhiteSpace(wxUser.NickName) ? (string.IsNullOrWhiteSpace(user.NickName) ? user.Account : user.NickName) : wxUser.NickName;
            await _sysOAuthUserRep.AsUpdateable(wxUser).IgnoreColumns(true).ExecuteCommandAsync();
        }

        return new { inserted = false, openId = wxUser.OpenId, userId = wxUser.UserId };
    }

    /// <summary>
    /// 微信用户登录OpenId 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [AllowAnonymous]
    [DisplayName("微信用户登录OpenId")]
    public async Task<dynamic> OpenIdLogin(WechatUserLogin input)
    {
        var wxUser = await _sysOAuthUserRep.AsQueryable().Includes(u => u.SysUser, u => u.SysOrg).FirstAsync(p => p.OpenId == input.OpenId);
        if (wxUser == null) throw Oops.Oh("微信用户登录OpenId错误");
        if (wxUser.SysUser == null) throw Oops.Oh("微信用户未关联");
        var tokenInfo = await _sysAuthService.CreateToken(wxUser.SysUser);
        return new
        {
            wxUser.Avatar,
            accessToken = tokenInfo.AccessToken
        };
    }

    private static void VerifyPlainPassword(string password, SysUser user)
    {
        if (CryptogramHelper.CryptoType == CryptogramEnum.MD5.ToString())
        {
            if (user.Password.Equals(MD5Encryption.Encrypt(password))) return;
        }
        else
        {
            if (CryptogramHelper.Decrypt(user.Password).Equals(password)) return;
        }

        throw Oops.Oh(ErrorCodeEnum.D0001);
    }

    [AllowAnonymous]
    [DisplayName("微信用户绑定账号密码登录")]
    public async Task<dynamic> BindOpenIdLogin(WechatBindLoginInput input)
    {
        var wxUser = await _sysOAuthUserRep.AsQueryable().ClearFilter<ITenantIdFilter>().FirstAsync(p => p.OpenId == input.OpenId);
        if (wxUser == null) throw Oops.Oh("请先完成微信授权获取OpenId");

        var user = await _sysAuthService.GetLoginUser(input.TenantId, account: input.Account);

        var existedBinding = await _sysOAuthUserRep.AsQueryable().ClearFilter<ITenantIdFilter>()
            .FirstAsync(p => p.UserId == user.Id && p.PlatformType == PlatformTypeEnum.微信公众号 && p.OpenId != input.OpenId);
        if (existedBinding != null) throw Oops.Oh("该账号已绑定其他微信用户");

        if (wxUser.UserId > 0 && wxUser.UserId != user.Id) throw Oops.Oh("该微信用户已绑定其他账号");

        var tokenInfo = await _sysAuthService.Login(new LoginInput
        {
            Account = input.Account,
            Password = input.Password,
            TenantId = input.TenantId,
            CodeId = input.CodeId,
            Code = input.Code,
            LoginMode = input.LoginMode
        });

        wxUser.UserId = user.Id;
        wxUser.Account = user.Account;
        wxUser.Mobile = user.Phone;
        wxUser.Email = user.Email;
        await _sysOAuthUserRep.AsUpdateable(wxUser).IgnoreColumns(true).ExecuteCommandAsync();

        return new
        {
            wxUser.Avatar,
            accessToken = tokenInfo.AccessToken,
            refreshToken = tokenInfo.RefreshToken
        };
    }

    /// <summary>
    /// 获取配置签名参数(wx.config) 🔖
    /// </summary>
    /// <returns></returns>
    [DisplayName("获取配置签名参数(wx.config)")]
    public async Task<dynamic> GenConfigPara(SignatureInput input)
    {
        string ticket = await _wechatApiClientFactory.TryGetWechatJsApiTicketAsync();
        return _wechatApiClient.GenerateParametersForJSSDKConfig(ticket, input.Url);
    }

    /// <summary>
    /// 获取模板列表 🔖
    /// </summary>
    [DisplayName("获取模板列表")]
    public async Task<dynamic> GetMessageTemplateList()
    {
        var accessToken = await GetCgibinToken();
        var reqTemplate = new CgibinTemplateGetAllPrivateTemplateRequest()
        {
            AccessToken = accessToken
        };
        var resTemplate = await _wechatApiClient.ExecuteCgibinTemplateGetAllPrivateTemplateAsync(reqTemplate);
        if (resTemplate.ErrorCode != (int)WechatReturnCodeEnum.请求成功)
            throw Oops.Oh(resTemplate.ErrorMessage + " " + resTemplate.ErrorCode);

        return resTemplate.TemplateList;
    }

    [DisplayName("获取关注用户OpenId列表")]
    public async Task<dynamic> GetFollowerOpenIdList([FromQuery] WechatFollowerOpenIdListInput input)
    {
        var accessToken = await GetCgibinToken();
        var request = new CgibinUserGetRequest
        {
            AccessToken = accessToken,
            NextOpenId = input.NextOpenId
        };
        var response = await _wechatApiClient.ExecuteCgibinUserGetAsync(request);
        if (!response.IsSuccessful()) throw Oops.Oh(response.ErrorMessage + " " + response.ErrorCode);
        return response;
    }

    [DisplayName("获取用户基本信息")]
    public async Task<dynamic> GetUserBasicInfo([FromQuery] WechatUserBasicInfoInput input)
    {
        var accessToken = await GetCgibinToken();
        var request = new CgibinUserInfoRequest
        {
            AccessToken = accessToken,
            OpenId = input.OpenId,
            Language = string.IsNullOrWhiteSpace(input.Lang) ? "zh_CN" : input.Lang
        };
        var response = await _wechatApiClient.ExecuteCgibinUserInfoAsync(request);
        if (!response.IsSuccessful()) throw Oops.Oh(response.ErrorMessage + " " + response.ErrorCode);
        return response;
    }

    [ApiDescriptionSettings(Name = "BatchGetUserBasicInfo"), HttpPost]
    [DisplayName("批量获取用户基本信息")]
    public async Task<dynamic> BatchGetUserBasicInfo(WechatBatchUserBasicInfoInput input)
    {
        if (input.OpenIdList == null || input.OpenIdList.Count == 0) throw Oops.Oh("OpenIdList不能为空");
        if (input.OpenIdList.Count > 100) throw Oops.Oh("OpenIdList最多100条");

        var accessToken = await GetCgibinToken();
        var request = new CgibinUserInfoBatchGetRequest
        {
            AccessToken = accessToken
        };

        foreach (var openId in input.OpenIdList.Where(u => !string.IsNullOrWhiteSpace(u)).Distinct())
        {
            request.UserList.Add(new CgibinUserInfoBatchGetRequest.Types.User
            {
                OpenId = openId,
                Language = string.IsNullOrWhiteSpace(input.Lang) ? "zh_CN" : input.Lang
            });
        }

        if (request.UserList.Count == 0) throw Oops.Oh("OpenIdList不能为空");

        var response = await _wechatApiClient.ExecuteCgibinUserInfoBatchGetAsync(request);
        if (!response.IsSuccessful()) throw Oops.Oh(response.ErrorMessage + " " + response.ErrorCode);
        return response;
    }

    /// <summary>
    /// 发送模板消息 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [DisplayName("发送模板消息")]
    public async Task<CgibinMessageTemplateSendResponse> SendTemplateMessage(MessageTemplateSendInput input)
    {
        if (string.IsNullOrWhiteSpace(_wechatApiClientFactory._wechatOptions.WechatAppId))
        {
            return new CgibinMessageTemplateSendResponse()
            {
                ErrorCode = (int)WechatReturnCodeEnum.请求成功,
                ErrorMessage = "ok",
                MessageId = 0
            };
        }

        try
        {
            var templateId = string.IsNullOrWhiteSpace(input.TemplateId) ? null : input.TemplateId.Trim();
            if (string.IsNullOrWhiteSpace(templateId))
            {
                var title = string.IsNullOrWhiteSpace(input.TemplateTitle) ? null : input.TemplateTitle.Trim();
                if (string.IsNullOrWhiteSpace(title)) throw Oops.Oh("TemplateId 和 TemplateTitle 至少需要一个");

                var cache = App.GetRequiredService<SysCacheService>();
                var cacheKey = "wechat:tpl:title-map";
                var map = cache.Get<Dictionary<string, string>>(cacheKey);
                if (map == null || !map.TryGetValue(title, out templateId) || string.IsNullOrWhiteSpace(templateId))
                {
                    var accessTokenT = await GetCgibinToken();
                    var reqTemplate = new CgibinTemplateGetAllPrivateTemplateRequest() { AccessToken = accessTokenT };
                    var resTemplate = await _wechatApiClient.ExecuteCgibinTemplateGetAllPrivateTemplateAsync(reqTemplate);
                    if (resTemplate.ErrorCode != (int)WechatReturnCodeEnum.请求成功) throw Oops.Oh(resTemplate.ErrorMessage + " " + resTemplate.ErrorCode);

                    var newMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var t in resTemplate.TemplateList ?? [])
                    {
                        if (!string.IsNullOrWhiteSpace(t.Title) && !string.IsNullOrWhiteSpace(t.TemplateId))
                            newMap[t.Title] = t.TemplateId;
                    }
                    cache.Set(cacheKey, newMap);
                    if (!newMap.TryGetValue(title, out templateId) || string.IsNullOrWhiteSpace(templateId))
                        throw Oops.Oh("未找到指定的模板名称");
                }
            }

            var messageData = new Dictionary<string, CgibinMessageTemplateSendRequest.Types.DataItem>();
            foreach (var item in input.Data)
            {
                var value = item.Value?.Value?.ToString() ?? string.Empty;
                if (item.Key.StartsWith("character_string", StringComparison.OrdinalIgnoreCase))
                {
                    value = value.Trim();
                    if (string.IsNullOrWhiteSpace(value) || value.Length > 32 || value.Any(u => u > 127 || char.IsWhiteSpace(u)))
                        throw Oops.Oh($"{item.Key}.value 仅支持英文/数字/符号(不支持中文/空格)，且长度 1-32");
                }

                messageData.Add(item.Key, new CgibinMessageTemplateSendRequest.Types.DataItem { Value = value });
            }

            var accessToken = await GetCgibinToken();
            var url = string.IsNullOrWhiteSpace(input.Url) ? null : input.Url.Trim();
            var hasUrl = !string.IsNullOrWhiteSpace(url);
            var miniProgramAppId = string.IsNullOrWhiteSpace(input.MiniProgramAppId)
                ? _wechatApiClientFactory._wechatOptions.WxOpenAppId
                : input.MiniProgramAppId.Trim();
            var miniProgramPagePath = string.IsNullOrWhiteSpace(input.MiniProgramPagePath) ? null : input.MiniProgramPagePath.Trim();

            var reqMessage = new CgibinMessageTemplateSendRequest()
            {
                AccessToken = accessToken,
                TemplateId = templateId,
                ToUserOpenId = input.ToUserOpenId,
                Url = url,
                MiniProgram = hasUrl || string.IsNullOrWhiteSpace(miniProgramAppId) || string.IsNullOrWhiteSpace(miniProgramPagePath)
                    ? null
                    : new CgibinMessageTemplateSendRequest.Types.MiniProgram
                    {
                        AppId = miniProgramAppId,
                        PagePath = miniProgramPagePath,
                    },
                Data = messageData
            };
            var resMessage = await _wechatApiClient.ExecuteCgibinMessageTemplateSendAsync(reqMessage);
            if (!resMessage.IsSuccessful())
            {
                $"SendTemplateMessage 返回异常：errcode={resMessage.ErrorCode}, errmsg={resMessage.ErrorMessage}, templateId={templateId}, toUserOpenId={input.ToUserOpenId}".LogError();
                throw Oops.Oh(resMessage.ErrorMessage + " " + resMessage.ErrorCode);
            }
            return resMessage;
        }
        catch (Exception ex)
        {
            $"SendTemplateMessage 执行异常：templateId={input.TemplateId}, templateTitle={input.TemplateTitle}, toUserOpenId={input.ToUserOpenId}".LogError(ex);
            throw;
        }
    }

    [DisplayName("发送客服文本消息")]
    public async Task<dynamic> SendKfTextMessage(SendKfTextMessageInput input)
    {
        var accessToken = await GetCgibinToken();
        var request = new CgibinMessageCustomSendRequest
        {
            AccessToken = accessToken,
            ToUserOpenId = input.OpenId,
            MessageType = "text",
            MessageContentForText = new CgibinMessageCustomSendRequest.Types.TextMessage
            {
                Content = input.Content
            }
        };
        var response = await _wechatApiClient.ExecuteCgibinMessageCustomSendAsync(request);
        if (!response.IsSuccessful()) throw Oops.Oh(response.ErrorMessage + " " + response.ErrorCode);
        return response;
    }

    [DisplayName("发送客服图片消息")]
    public async Task<dynamic> SendKfImageMessage(SendKfImageMessageInput input)
    {
        var accessToken = await GetCgibinToken();
        var request = new CgibinMessageCustomSendRequest
        {
            AccessToken = accessToken,
            ToUserOpenId = input.OpenId,
            MessageType = "image",
            MessageContentForImage = new CgibinMessageCustomSendRequest.Types.ImageMessage
            {
                MediaId = input.MediaId
            }
        };
        var response = await _wechatApiClient.ExecuteCgibinMessageCustomSendAsync(request);
        if (!response.IsSuccessful()) throw Oops.Oh(response.ErrorMessage + " " + response.ErrorCode);
        return response;
    }

    [DisplayName("发送客服图文链接消息")]
    public async Task<dynamic> SendKfLinkMessage(SendKfLinkMessageInput input)
    {
        var accessToken = await GetCgibinToken();
        var request = new CgibinMessageCustomSendRequest
        {
            AccessToken = accessToken,
            ToUserOpenId = input.OpenId,
            MessageType = "link",
            MessageContentForLink = new CgibinMessageCustomSendRequest.Types.LinkMessage
            {
                Title = input.Title,
                Description = input.Description ?? "",
                Url = input.Url,
                ThumbnailUrl = input.ThumbUrl
            }
        };
        var response = await _wechatApiClient.ExecuteCgibinMessageCustomSendAsync(request);
        if (!response.IsSuccessful()) throw Oops.Oh(response.ErrorMessage + " " + response.ErrorCode);
        return response;
    }

    [DisplayName("上传客服消息临时素材")]
    public async Task<dynamic> UploadKfMedia(UploadKfMediaInput input)
    {
        var accessToken = await GetCgibinToken();
        var type = string.IsNullOrWhiteSpace(input.Type) ? "image" : input.Type.Trim();
        await using var stream = input.File.OpenReadStream();
        using var ms = new System.IO.MemoryStream();
        await stream.CopyToAsync(ms);

        var request = new CgibinMediaUploadRequest
        {
            AccessToken = accessToken,
            Type = type,
            FileName = input.File.FileName,
            FileContentType = input.File.ContentType ?? "application/octet-stream",
            FileBytes = ms.ToArray()
        };
        var response = await _wechatApiClient.ExecuteCgibinMediaUploadAsync(request);
        if (!response.IsSuccessful()) throw Oops.Oh(response.ErrorMessage + " " + response.ErrorCode);
        return response;
    }

    /// <summary>
    /// 删除模板 🔖
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    [ApiDescriptionSettings(Name = "DeleteMessageTemplate"), HttpPost]
    [DisplayName("删除模板")]
    public async Task<dynamic> DeleteMessageTemplate(DeleteMessageTemplateInput input)
    {
        var accessToken = await GetCgibinToken();
        var reqMessage = new CgibinTemplateDeletePrivateTemplateRequest()
        {
            AccessToken = accessToken,
            TemplateId = input.TemplateId
        };
        var resTemplate = await _wechatApiClient.ExecuteCgibinTemplateDeletePrivateTemplateAsync(reqMessage);
        return resTemplate;
    }

    /*
    [AllowAnonymous]
    [NonUnify]
    [ApiDescriptionSettings(Name = "MpMessageCallBack"), HttpGet]
    [DisplayName("服务号消息推送回调验证")]
    public string MpMessageCallBack([FromQuery] VerifySignatureInput input)
    {
        bool valid = VerifyMpEventSignatureForEcho(input.Timestamp, input.Nonce, input.Signature);
        return !valid ? "fail" : input.Echostr;
    }
    */

    [AllowAnonymous]
    [NonUnify]
    [ApiDescriptionSettings(Name = "MpMessageCallBack"), HttpGet, HttpPost]
    [DisplayName("服务号消息推送回调")]
    public async Task<string> MpMessageCallBack()
    {
        var request = App.HttpContext.Request;
        var signature = request.Query["signature"].ToString();
        var timestamp = request.Query["timestamp"].ToString();
        var nonce = request.Query["nonce"].ToString();
        var echostr = request.Query["echostr"].ToString();
        var msgSignature = request.Query["msg_signature"].ToString();

        if (HttpMethods.IsGet(request.Method))
        {
            var valid = VerifyMpEventSignatureForEcho(timestamp, nonce, signature);
            return valid ? echostr : "fail";
        }

        using var ms = new System.IO.MemoryStream();
        await request.Body.CopyToAsync(ms);
        var rawBody = System.Text.Encoding.UTF8.GetString(ms.ToArray());

        var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in request.Query)
            query[kv.Key] = kv.Value.ToString();
        if (!VerifyMpCallbackSignature(signature, timestamp, nonce, msgSignature, rawBody))
        {
            $"公众号回调验证失败{JsonConvert.SerializeObject(query)}".LogInformation();
            return "fail";
        }

        var decryptedRawBody = TryDecryptMpMessageRawBody(rawBody);
        var messageXml = string.IsNullOrWhiteSpace(decryptedRawBody) ? rawBody : decryptedRawBody;
        var encrypt = ExtractEncryptFromXml(rawBody);
        var message = TryParseMpMessage(messageXml);
        if (message != null && !string.IsNullOrWhiteSpace(encrypt))
            message.Encrypt = encrypt;

        var context = new WechatMpMessageCallbackContext
        {
            Query = query,
            RawBody = rawBody,
            RawBodyDecrypted = decryptedRawBody,
            Message = message,
            ReceivedAt = DateTimeOffset.Now
        };

        _ = InvokeMpMessageInterceptor(context);
        return "success";
    }

    /// <summary>
    /// 获取Access_token
    /// </summary>
    private async Task<string> GetCgibinToken()
    {
        return await _wechatApiClientFactory.TryGetWechatAccessTokenAsync();
    }

    private bool VerifyMpEventSignatureForEcho(string timestamp, string nonce, string signature)
    {
        var token = _wechatApiClientFactory._wechatOptions.WechatToken;
        return VerifySha1Signature(signature, token, timestamp, nonce);
    }

    private bool VerifyMpCallbackSignature(string signature, string timestamp, string nonce, string msgSignature, string rawBody)
    {
        var token = _wechatApiClientFactory._wechatOptions.WechatToken;
        timestamp ??= "";
        nonce ??= "";

        var encrypt = ExtractEncryptFromXml(rawBody);
        var currentSignature = string.IsNullOrWhiteSpace(msgSignature) ? signature : msgSignature;
        return string.IsNullOrWhiteSpace(encrypt)
            ? VerifySha1Signature(currentSignature ?? "", token, timestamp, nonce)
            : VerifySha1Signature(currentSignature ?? "", token, timestamp, nonce, encrypt);
    }

    private static string? ExtractEncryptFromXml(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return null;
        try
        {
            var xdoc = System.Xml.Linq.XDocument.Parse(xml);
            foreach (var el in xdoc.Descendants("Encrypt"))
                return el.Value;
            return null;
        }
        catch
        {
            return null;
        }
    }

    private static bool VerifySha1Signature(string signature, params string[] parts)
    {
        if (string.IsNullOrWhiteSpace(signature)) return false;
        var arr = new string[parts.Length];
        for (var i = 0; i < parts.Length; i++)
            arr[i] = parts[i] ?? string.Empty;

        Array.Sort(arr, StringComparer.Ordinal);
        var raw = string.Concat(arr);

        using var sha1 = System.Security.Cryptography.SHA1.Create();
        var hash = sha1.ComputeHash(System.Text.Encoding.UTF8.GetBytes(raw));
        var sb = new System.Text.StringBuilder(hash.Length * 2);
        foreach (var b in hash)
            sb.Append(b.ToString("x2"));

        return string.Equals(sb.ToString(), signature, StringComparison.OrdinalIgnoreCase);
    }

    private string? TryDecryptMpMessageRawBody(string rawBody)
    {
        var encrypt = ExtractEncryptFromXml(rawBody);
        if (string.IsNullOrWhiteSpace(encrypt)) return null;

        var encodingAesKey = _wechatApiClientFactory._wechatOptions.WechatEncodingAESKey;
        var appId = _wechatApiClientFactory._wechatOptions.WechatAppId;
        return TryDecryptWechatCiphertext(encrypt, encodingAesKey, appId);
    }

    private static string? TryDecryptWechatCiphertext(string encryptBase64, string encodingAesKey, string expectedAppId)
    {
        if (string.IsNullOrWhiteSpace(encryptBase64)) return null;
        if (string.IsNullOrWhiteSpace(encodingAesKey)) return null;

        try
        {
            var key = Convert.FromBase64String(encodingAesKey + "=");
            if (key.Length != 32) return null;

            var iv = new byte[16];
            Array.Copy(key, 0, iv, 0, 16);

            var cipherBytes = Convert.FromBase64String(encryptBase64);
            byte[] plainBytes;
            using (var aes = System.Security.Cryptography.Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                aes.Mode = System.Security.Cryptography.CipherMode.CBC;
                aes.Padding = System.Security.Cryptography.PaddingMode.PKCS7;

                using var decryptor = aes.CreateDecryptor();
                plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
            }

            if (plainBytes.Length < 20) return null;

            var msgLen = ReadInt32BigEndian(plainBytes, 16);
            if (msgLen < 0) return null;

            var xmlStart = 20;
            var xmlEnd = xmlStart + msgLen;
            if (xmlEnd > plainBytes.Length) return null;

            var xml = System.Text.Encoding.UTF8.GetString(plainBytes, xmlStart, msgLen);
            var appId = System.Text.Encoding.UTF8.GetString(plainBytes, xmlEnd, plainBytes.Length - xmlEnd);

            if (!string.IsNullOrWhiteSpace(expectedAppId) && !string.Equals(appId, expectedAppId, StringComparison.Ordinal))
                return null;

            return xml;
        }
        catch
        {
            return null;
        }
    }

    private static int ReadInt32BigEndian(byte[] bytes, int offset)
    {
        return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
    }

    private static WechatMpInboundMessageDto? TryParseMpMessage(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return null;
        try
        {
            var xdoc = System.Xml.Linq.XDocument.Parse(xml);
            var root = xdoc.Root;
            if (root == null) return null;

            string? Get(string name) => root.Element(name)?.Value;

            return new WechatMpInboundMessageDto
            {
                ToUserName = Get("ToUserName"),
                FromUserName = Get("FromUserName"),
                CreateTime = long.TryParse(Get("CreateTime"), out var ct) ? ct : null,
                MsgType = Get("MsgType"),
                Content = Get("Content"),
                MsgId = long.TryParse(Get("MsgId"), out var mid) ? mid : null,
                Event = Get("Event"),
                EventKey = Get("EventKey"),
                Ticket = Get("Ticket"),
                MediaId = Get("MediaId"),
                PicUrl = Get("PicUrl"),
                Format = Get("Format"),
                Recognition = Get("Recognition"),
                LocationX = Get("Location_X"),
                LocationY = Get("Location_Y"),
                Scale = Get("Scale"),
                Label = Get("Label"),
                Title = Get("Title"),
                Description = Get("Description"),
                Url = Get("Url"),
                Encrypt = Get("Encrypt")
            };
        }
        catch
        {
            return null;
        }
    }
}

public class WechatMpMessageCallbackContext
{
    public Dictionary<string, string> Query { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string RawBody { get; set; } = string.Empty;
    public string? RawBodyDecrypted { get; set; }
    public WechatMpInboundMessageDto? Message { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }

    public WechatMpMessageCallbackContext Clone()
    {
        return new WechatMpMessageCallbackContext
        {
            Query = new Dictionary<string, string>(Query, StringComparer.OrdinalIgnoreCase),
            RawBody = RawBody,
            RawBodyDecrypted = RawBodyDecrypted,
            Message = Message?.Clone(),
            ReceivedAt = ReceivedAt
        };
    }
}

public class WechatMpInboundMessageDto
{
    public string? ToUserName { get; set; }
    public string? FromUserName { get; set; }
    public long? CreateTime { get; set; }
    public string? MsgType { get; set; }
    public string? Content { get; set; }
    public long? MsgId { get; set; }

    public string? Event { get; set; }
    public string? EventKey { get; set; }
    public string? Ticket { get; set; }

    public string? MediaId { get; set; }
    public string? PicUrl { get; set; }

    public string? Format { get; set; }
    public string? Recognition { get; set; }

    public string? LocationX { get; set; }
    public string? LocationY { get; set; }
    public string? Scale { get; set; }
    public string? Label { get; set; }

    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Url { get; set; }

    public string? Encrypt { get; set; }

    public WechatMpInboundMessageDto Clone()
    {
        return new WechatMpInboundMessageDto
        {
            ToUserName = ToUserName,
            FromUserName = FromUserName,
            CreateTime = CreateTime,
            MsgType = MsgType,
            Content = Content,
            MsgId = MsgId,
            Event = Event,
            EventKey = EventKey,
            Ticket = Ticket,
            MediaId = MediaId,
            PicUrl = PicUrl,
            Format = Format,
            Recognition = Recognition,
            LocationX = LocationX,
            LocationY = LocationY,
            Scale = Scale,
            Label = Label,
            Title = Title,
            Description = Description,
            Url = Url,
            Encrypt = Encrypt
        };
    }
}

public class WechatMpMessageInterceptor
{
    public int Order = 0;

    public virtual async Task<bool> MessageReceived(WechatMpMessageCallbackContext context)
    {
        return await Task.FromResult(true);
    }
}