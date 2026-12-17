// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Application;

/// <summary>
/// 系统菜单表种子数据（执行顺序大于0且Id与框架一致，则代表重写系统种子数据）
/// </summary>
[SeedData(500)]
[IncreSeed]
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
            new SysMenu{ Id=1300000000111, Pid=1300000000101, Title="工作台", Path="/dashboard/home", Name="home", Component="/home/index", IsAffix=true, Icon="ele-HomeFilled", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2022-02-10 00:00:00"), OrderNo=100 },

            // 流程示例模块
            new SysMenu { Id=1300100000000, Pid=0, Title="流程示例", Path="/demo", Name="demo", Component="Layout", Icon="ele-Document", Type=MenuTypeEnum.Dir, CreateTime=DateTime.Parse("2026-05-26 00:00:00"), OrderNo=100 },
            new SysMenu { Id=1300100000010, Pid=1300100000000, Title="请假管理", Path="/demo/leave", Name="demoLeave", Component="/demo/leave/index", Icon="ele-Calendar", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2026-05-26 00:00:00"), OrderNo=100 },
            new SysMenu { Id=1300100000020, Pid=1300100000010, Title="查询", Permission="api/demo/leave/page", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-26 00:00:00"), OrderNo=100 },
            new SysMenu { Id=1300100000030, Pid=1300100000010, Title="详情", Permission="api/demo/leave/detail", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-26 00:00:00"), OrderNo=110 },
            new SysMenu { Id=1300100000040, Pid=1300100000010, Title="增加", Permission="api/demo/leave/add", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-26 00:00:00"), OrderNo=120 },
            new SysMenu { Id=1300100000050, Pid=1300100000010, Title="编辑", Permission="api/demo/leave/update", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-26 00:00:00"), OrderNo=130 },
            new SysMenu { Id=1300100000060, Pid=1300100000010, Title="删除", Permission="api/demo/leave/delete", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-26 00:00:00"), OrderNo=140 },
            new SysMenu { Id=1300100000070, Pid=1300100000010, Title="提交审批", Permission="api/demo/leave/submit", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-26 00:00:00"), OrderNo=150 }
        ];
    }
}