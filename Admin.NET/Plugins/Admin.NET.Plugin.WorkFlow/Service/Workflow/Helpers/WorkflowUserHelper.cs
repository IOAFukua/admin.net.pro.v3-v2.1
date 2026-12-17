// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流用户辅助类
/// </summary>
public static class WorkflowUserHelper
{
    /// <summary>
    /// 获取当前用户信息
    /// </summary>
    /// <returns>用户ID、用户名、真实姓名</returns>
    public static (long UserId, string UserName, string RealName, string? DeptName) GetCurrentUser()
    {
        var userId = App.User?.FindFirst(ClaimConst.UserId)?.Value;
        var userName = App.User?.FindFirst(ClaimConst.Account)?.Value;
        var userRealName = App.User?.FindFirst(ClaimConst.RealName)?.Value;
        var userDeptName = App.User?.FindFirst(ClaimConst.OrgName)?.Value;

        if (string.IsNullOrWhiteSpace(userId) || !long.TryParse(userId, out var uid))
            throw Oops.Bah("无法获取当前用户信息");

        var realName = !string.IsNullOrWhiteSpace(userRealName) ? userRealName : userName ?? "未知用户";

        return (uid, userName ?? "未知用户", realName, userDeptName);
    }

    /// <summary>
    /// 根据用户ID获取用户名称
    /// </summary>
    public static async Task<string> GetUserNameByIdAsync(long userId)
    {
        try
        {
            var userRep = App.GetRequiredService<SqlSugarRepository<SysUser>>();
            var user = await userRep.GetByIdAsync(userId);
            if (user != null)
                return !string.IsNullOrWhiteSpace(user.RealName) ? user.RealName : user.Account ?? $"用户{userId}";
        }
        catch (Exception ex)
        {
            App.GetService<ILoggerFactory>()
                ?.CreateLogger(nameof(WorkflowUserHelper))
                .LogWarning(ex, "根据用户ID获取用户名称失败 - UserId: {UserId}", userId);
        }
        return $"用户{userId}";
    }

    /// <summary>
    /// 批量获取用户名称
    /// </summary>
    public static async Task<Dictionary<long, string>> GetUserNamesByIdsAsync(List<long> userIds)
    {
        var result = new Dictionary<long, string>();
        if (userIds == null || userIds.Count == 0)
            return result;

        try
        {
            var userRep = App.GetRequiredService<SqlSugarRepository<SysUser>>();
            var users = await userRep.AsQueryable()
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, u.RealName, u.Account })
                .ToListAsync();

            foreach (var user in users)
            {
                result[user.Id] = !string.IsNullOrWhiteSpace(user.RealName) ? user.RealName : user.Account ?? $"用户{user.Id}";
            }
        }
        catch (Exception ex)
        {
            App.GetService<ILoggerFactory>()
                ?.CreateLogger(nameof(WorkflowUserHelper))
                .LogWarning(ex, "批量获取用户名称失败 - UserIds: {UserIds}", string.Join(",", userIds));
        }

        return result;
    }
}