/* tslint:disable */
/* eslint-disable */
/**
 * Document Share API
 * 文档分享API
 */

import { service } from '@/utils/request'

// 临时实现：直接使用 service 调用 API
export const DocumentShareApiInstance: any = {
  // 生成分享链接
  apiDocumentShareCreatePost: async (params: any) => {
    const response = await service.post('/api/document/share/create', params)
    return { data: response.data }
  },
  // 批量生成分享链接
  apiDocumentShareBatchCreatePost: async (params: any) => {
    const response = await service.post('/api/document/share/batch-create', params)
    return { data: response.data }
  },
  // 验证分享链接
  apiDocumentShareVerifyPost: async (params: any) => {
    const response = await service.post('/api/document/share/verify', params)
    return { data: response.data }
  },
  // 获取分享信息
  apiDocumentShareDetailGet: async (id: number) => {
    const response = await service.get('/api/document/share/detail', { params: { id } })
    return { data: response.data }
  },
  // 取消分享
  apiDocumentShareCancelPost: async (params: any) => {
    const response = await service.post('/api/document/share/cancel', params)
    return { data: response.data }
  },
  // 删除分享
  apiDocumentShareDeletePost: async (params: any) => {
    const response = await service.post('/api/document/share/delete', params)
    return { data: response.data }
  },
  // 获取我的分享列表
  apiDocumentShareMyPost: async (params: any) => {
    const response = await service.post('/api/document/share/my', params)
    return { data: response.data }
  },
  // 通过分享码获取文档信息
  apiDocumentShareDocumentByCodeGet: async (shareCode: string, password?: string) => {
    const params: any = { shareCode }
    if (password) params.password = password
    const response = await service.get('/api/document/share/document-by-code', { params })
    return { data: response.data }
  }
}
