/**
 * 业务模块详情组件基类
 * 提供查看原始表单等通用功能
 */

import { useRouter } from 'vue-router'
import { getWorkflowFormConfig } from '@/views/workFlow/workflowForm'

/**
 * 创建业务模块详情组件的辅助函数
 *
 * @param moduleValue - 业务模块值（如 'Leave', 'Expense'）
 * @param businessId - 业务数据 ID
 * @param defaultRoute - 默认路由地址（如果配置中没有提供）
 * @returns 包含查看原始表单方法的对象
 */
export const createBusinessModuleDetail = (moduleValue: string, businessId: number | string, defaultRoute?: string) => {
  const router = useRouter()

  /**
   * 查看原始表单预览页
   */
  const handleViewOriginalForm = () => {
    const config = getWorkflowFormConfig(moduleValue)
    const routePath = config?.formPreviewRoute || defaultRoute

    if (!routePath) {
      console.warn(`业务模块 [${moduleValue}] 未配置 formPreviewRoute`)
      return
    }

    // 跳转到原始表单页面，并传递业务 ID
    router.push({
      path: routePath,
      query: {
        id: businessId // 传递业务 ID
      }
    })
  }

  return {
    handleViewOriginalForm
  }
}
