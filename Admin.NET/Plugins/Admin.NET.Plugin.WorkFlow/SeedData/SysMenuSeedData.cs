// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 工作流理菜单表种子数据
/// </summary>
public class SysMenuSeedData : ISqlSugarEntitySeedData<SysMenu>
{
    /// <summary>
    /// 种子数据
    /// </summary>
    /// <returns></returns>
    public IEnumerable<SysMenu> HasData()
    {
        return
        [
            new SysMenu{ Id=1301000000000, Pid=0, Type=MenuTypeEnum.Dir, Title="工作流管理", Name="workFlow", Path="/workFlow", Component="Layout", Icon="iconfont icon-siweidaotu", OrderNo=100, CreateTime=DateTime.Parse("2026-05-26 00:00:00") },
            new SysMenu{ Id=1301000000010, Pid=1301000000000, Type=MenuTypeEnum.Menu, Title="表单设计", Name="formDesign", Path="/workFlow/formDesign", Component="/workFlow/formDesign/index", Icon="ele-Tickets", OrderNo=100, CreateTime=DateTime.Parse("2026-05-26 00:00:00"),  },
            new SysMenu{ Id=1301000000020, Pid=1301000000000, Type=MenuTypeEnum.Menu, Title="流程设计", Name="processDesign", Path="/workFlow/processDesign", Component="/workFlow/processDesign/index", Icon="ele-Cherry", OrderNo=200, CreateTime=DateTime.Parse("2026-05-26 00:00:00") },
            new SysMenu{ Id=1301000000030, Pid=1301000000000, Type=MenuTypeEnum.Menu, Title="发起流程", Name="initiateProcess", Path="/workFlow/initiateProcess", Component="/workFlow/initiateProcess/index", Icon="ele-Promotion", OrderNo=300,  CreateTime=DateTime.Parse("2026-05-26 00:00:00") },
            new SysMenu{ Id=1301000000040, Pid=1301000000000, Type=MenuTypeEnum.Menu, Title="待办任务", Name="pendingTasks", Path="/workFlow/pendingTasks", Component="/workFlow/pendingTasks/index", Icon="ele-Clock", OrderNo=400,  CreateTime=DateTime.Parse("2026-05-26 00:00:00") },
            new SysMenu{ Id=1301000000050, Pid=1301000000000, Type=MenuTypeEnum.Menu, Title="抄送我的", Name="ccTasks", Path="/workFlow/ccTasks", Component="/workFlow/ccTasks/index", Icon="ele-DocumentCopy", OrderNo=500, CreateTime=DateTime.Parse("2026-05-26 00:00:00") },
            new SysMenu{ Id=1301000000060, Pid=1301000000000, Type=MenuTypeEnum.Menu, Title="已办任务", Name="completedTasks", Path="/workFlow/completedTasks", Component="/workFlow/completedTasks/index", Icon="ele-DocumentChecked", OrderNo=600,  CreateTime=DateTime.Parse("2026-05-26 00:00:00") },
            new SysMenu{ Id=1301000000070, Pid=1301000000000, Type=MenuTypeEnum.Menu, Title="我发起的任务", Name="myInitiatedTasks", Path="/workFlow/myInitiatedTasks", Component="/workFlow/myInitiatedTasks/index", Icon="ele-Memo", OrderNo=700,  CreateTime=DateTime.Parse("2026-05-26 00:00:00") },
       ];
    }
}