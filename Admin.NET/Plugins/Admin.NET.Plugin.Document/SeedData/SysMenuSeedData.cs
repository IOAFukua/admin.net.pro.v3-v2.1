// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

namespace Admin.NET.Plugin.Document;

/// <summary>
/// 文档管理菜单表种子数据
/// </summary>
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
            // 文档管理目录
            new SysMenu{ Id=1302000000000, Pid=0, Title="文档管理", Path="/document", Name="document", Component="Layout", Icon="ele-DocumentCopy", Type=MenuTypeEnum.Dir, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },

            // 文档列表菜单
            new SysMenu{ Id=1302000000010, Pid=1302000000000, Title="文档列表", Path="/document/list", Name="documentList", Component="/document/list/index", Icon="ele-Document", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },
            new SysMenu{ Id=1302000000011, Pid=1302000000010, Title="查询", Permission="document/page", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },
            new SysMenu{ Id=1302000000012, Pid=1302000000010, Title="详情", Permission="document/detail", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=110 },
            new SysMenu{ Id=1302000000013, Pid=1302000000010, Title="上传", Permission="document/upload", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=120 },
            new SysMenu{ Id=1302000000014, Pid=1302000000010, Title="新增", Permission="document/add", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=130 },
            new SysMenu{ Id=1302000000015, Pid=1302000000010, Title="编辑", Permission="document/update", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=140 },
            new SysMenu{ Id=1302000000016, Pid=1302000000010, Title="删除", Permission="document/delete", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=150 },
            new SysMenu{ Id=1302000000017, Pid=1302000000010, Title="下载", Permission="document/download", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=160 },
            new SysMenu{ Id=1302000000018, Pid=1302000000010, Title="预览", Permission="document/preview", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=170 },
            new SysMenu{ Id=1302000000019, Pid=1302000000010, Title="搜索", Permission="document/search", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=180 },

            // 分类管理菜单
            new SysMenu{ Id=1302000000030, Pid=1302000000000, Title="分类管理", Path="/document/category", Name="documentCategory", Component="/document/category/index", Icon="ele-Files", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=200 },
            new SysMenu{ Id=1302000000031, Pid=1302000000030, Title="查询", Permission="document/category/tree", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },
            new SysMenu{ Id=1302000000032, Pid=1302000000030, Title="新增", Permission="document/category/add", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=110 },
            new SysMenu{ Id=1302000000033, Pid=1302000000030, Title="编辑", Permission="document/category/update", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=120 },
            new SysMenu{ Id=1302000000034, Pid=1302000000030, Title="删除", Permission="document/category/delete", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=130 },

            // 回收站菜单
            new SysMenu{ Id=1302000000050, Pid=1302000000000, Title="回收站", Path="/document/recycle", Name="documentRecycle", Component="/document/recycle/index", Icon="ele-Delete", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=300 },
            new SysMenu{ Id=1302000000051, Pid=1302000000050, Title="查询", Permission="document/recycle/page", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },
            new SysMenu{ Id=1302000000052, Pid=1302000000050, Title="恢复", Permission="document/recycle/restore", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=110 },
            new SysMenu{ Id=1302000000053, Pid=1302000000050, Title="彻底删除", Permission="document/recycle/delete", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=120 },

            // 标签管理菜单
            new SysMenu{ Id=1302000000070, Pid=1302000000000, Title="标签管理", Path="/document/tag", Name="documentTag", Component="/document/tag/index", Icon="ele-CollectionTag", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=400 },
            new SysMenu{ Id=1302000000071, Pid=1302000000070, Title="查询", Permission="document/tag/page", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },
            new SysMenu{ Id=1302000000072, Pid=1302000000070, Title="新增", Permission="document/tag/add", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=110 },
            new SysMenu{ Id=1302000000073, Pid=1302000000070, Title="编辑", Permission="document/tag/update", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=120 },
            new SysMenu{ Id=1302000000074, Pid=1302000000070, Title="删除", Permission="document/tag/delete", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=130 },

            // 权限管理菜单
            new SysMenu{ Id=1302000000090, Pid=1302000000000, Title="权限管理", Path="/document/permission", Name="documentPermission", Component="/document/permission/index", Icon="ele-Unlock", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=500 },
            new SysMenu{ Id=1302000000091, Pid=1302000000090, Title="查询", Permission="document/permission/list", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },
            new SysMenu{ Id=1302000000092, Pid=1302000000090, Title="设置", Permission="document/permission/set", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=110 },

            // 分享管理菜单
            new SysMenu{ Id=1302000000110, Pid=1302000000000, Title="分享管理", Path="/document/share", Name="documentShare", Component="/document/share/index", Icon="ele-Share", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=600 },
            new SysMenu{ Id=1302000000111, Pid=1302000000110, Title="查询", Permission="document/share/my", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },
            new SysMenu{ Id=1302000000112, Pid=1302000000110, Title="创建", Permission="document/share/create", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=110 },
            new SysMenu{ Id=1302000000113, Pid=1302000000110, Title="取消", Permission="document/share/cancel", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=120 },

            // 统计报表菜单
            new SysMenu{ Id=1302000000130, Pid=1302000000000, Title="统计报表", Path="/document/statistics", Name="documentStatistics", Component="/document/statistics/index", Icon="ele-PieChart", Type=MenuTypeEnum.Menu, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=700 },
            new SysMenu{ Id=1302000000131, Pid=1302000000130, Title="查询", Permission="document/statistics", Icon="ele-Menu", Type=MenuTypeEnum.Btn, CreateTime=DateTime.Parse("2026-05-29 15:00:00"), OrderNo=100 },
        ];
    }
}