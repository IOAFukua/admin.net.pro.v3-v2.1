// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 系统角色菜单表种子数据
/// </summary>
public class SysRoleMenuSeedData : ISqlSugarEntitySeedData<SysRoleMenu>
{
    /// <summary>
    /// 种子数据
    /// </summary>
    /// <returns></returns>
    public IEnumerable<SysRoleMenu> HasData()
    {
        var roleList = new SysRoleSeedData().HasData().ToList();
        return
        [
            // 工作流管理【角色：系统管理员/1300000000101】
            new SysRoleMenu{ Id=1301000000000, RoleId=roleList[0].Id, MenuId=1301000000000 },
            new SysRoleMenu{ Id=1301000000010, RoleId=roleList[0].Id, MenuId=1301000000010 },
            new SysRoleMenu{ Id=1301000000020, RoleId=roleList[0].Id, MenuId=1301000000020 },
            new SysRoleMenu{ Id=1301000000030, RoleId=roleList[0].Id, MenuId=1301000000030 },
            new SysRoleMenu{ Id=1301000000040, RoleId=roleList[0].Id, MenuId=1301000000040 },
            new SysRoleMenu{ Id=1301000000050, RoleId=roleList[0].Id, MenuId=1301000000050 },
            new SysRoleMenu{ Id=1301000000060, RoleId=roleList[0].Id, MenuId=1301000000060 },
            new SysRoleMenu{ Id=1301000000070, RoleId=roleList[0].Id, MenuId=1301000000070 },
        ];
    }
}