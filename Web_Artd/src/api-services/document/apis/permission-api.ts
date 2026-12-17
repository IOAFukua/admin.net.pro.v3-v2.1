/* tslint:disable */
/* eslint-disable */
/**
 * Document Permission API
 * 文档权限API
 */

import { service } from '@/utils/request'

// 临时实现：直接使用 service 调用 API
export const DocumentPermissionApiInstance: any = {
  // 设置文档权限
  apiDocumentPermissionSetPost: async (params: any) => {
    const response = await service.post('/api/document/permission/set', params)
    return { data: response.data }
  },
  // 获取文档权限列表
  apiDocumentPermissionListGet: async (params: any) => {
    const response = await service.get('/api/document/permission/list', { params })
    return { data: response.data }
  },
  // 验证文档权限
  apiDocumentPermissionCheckGet: async (documentId: number, permissionType: number) => {
    const response = await service.get('/api/document/permission/check', {
      params: { documentId, permissionType }
    })
    return { data: response.data }
  },
  // 获取用户可访问的文档列表
  apiDocumentPermissionAccessiblePost: async (params: any) => {
    const response = await service.post('/api/document/permission/accessible', params)
    return { data: response.data }
  },
  // 分页查询设置了权限的文档列表（权限管理页面专用）
  apiDocumentPermissionPagePost: async (params: any) => {
    const response = await service.post('/api/document/permission/page', params)
    return { data: response.data }
  }
}
