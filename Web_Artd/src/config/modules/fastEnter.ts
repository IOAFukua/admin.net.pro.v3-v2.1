/**
 * 快速入口配置
 * 包含：应用列表、快速链接等配置
 */
import { WEB_LINKS } from '@/utils/constants'
import type { FastEnterConfig } from '@/types/config'

const fastEnterConfig: FastEnterConfig = {
  // 显示条件（屏幕宽度）
  minWidth: 1200,
  // 应用列表
  applications: [
    {
      name: '工作台',
      description: '系统概览与数据统计',
      icon: 'ele-HomeFilled',
      iconColor: '#377dff',
      enabled: true,
      order: 1,
      routeName: 'home'
    },
    {
      name: '用户管理',
      description: '数据分析与可视化',
      icon: 'ele-User',
      iconColor: '#ff3b30',
      enabled: true,
      order: 2,
      routeName: 'sysUser'
    },
    {
      name: '角色管理',
      description: '动画特效展示',
      icon: 'ele-Help',
      iconColor: '#7A7FFF',
      enabled: true,
      order: 3,
      routeName: 'sysRole'
    },
    {
      name: '机构管理',
      description: '即时通讯功能',
      icon: 'ele-OfficeBuilding',
      iconColor: '#13DEB9',
      enabled: true,
      order: 4,
      routeName: 'sysOrg'
    }
  ]
}

export default Object.freeze(fastEnterConfig)
