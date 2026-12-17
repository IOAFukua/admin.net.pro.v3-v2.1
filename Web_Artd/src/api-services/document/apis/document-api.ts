/* tslint:disable */
/* eslint-disable */
/**
 * Document API
 * 文档管理API
 *
 * 注意：此 API 需要通过 Swagger 生成实际的 API 类定义
 * 当前使用临时实现，使用 axios-utils 直接调用 API
 */

import { service } from '@/utils/request'

// TODO: 待 API 生成后，使用实际的 DocumentApi 类型
// import { getAPI } from '@/utils/axios-utils';
// import { DocumentApi } from '../api';
// export const DocumentApiInstance = getAPI<DocumentApi>();

// 临时实现：直接使用 service 调用 API
export const DocumentApiInstance: any = {
  // 分页查询文档
  apiDocumentPagePost: async (params: any) => {
    const response = await service.post('/api/document/page', params)
    return { data: response.data }
  },
  // 获取文档详情
  apiDocumentDetailGet: async (id: number) => {
    const response = await service.get('/api/document/detail', { params: { id } })
    return { data: response.data }
  },
  // 上传文档
  apiDocumentUploadPost: async (formData: FormData) => {
    const response = await service.post('/api/document/upload', formData, {
      headers: {
        'Content-Type': 'multipart/form-data'
      }
    })
    return { data: response.data }
  },
  // 新增文档
  apiDocumentAddPost: async (params: any) => {
    const response = await service.post('/api/document/add', params)
    return { data: response.data }
  },
  // 更新文档
  apiDocumentUpdatePost: async (params: any) => {
    const response = await service.post('/api/document/update', params)
    return { data: response.data }
  },
  // 删除文档
  apiDocumentDeletePost: async (params: any) => {
    const response = await service.post('/api/document/delete', params)
    return { data: response.data }
  },
  // 下载文档（返回文件流）
  apiDocumentDownloadPost: async (params: any) => {
    const response = await service.post('/api/document/download', params, {
      responseType: 'blob'
    })
    return response
  },
  // 搜索文档
  apiDocumentSearchPost: async (params: any) => {
    const response = await service.post('/api/document/search', params)
    return { data: response.data }
  },
  // 查询回收站文档列表
  apiDocumentRecyclePagePost: async (params: any) => {
    const response = await service.post('/api/document/recycle/page', params)
    return { data: response.data }
  },
  // 恢复文档
  apiDocumentRecycleRestorePost: async (params: any) => {
    const response = await service.post('/api/document/recycle/restore', params)
    return { data: response.data }
  },
  // 彻底删除文档
  apiDocumentRecycleDeletePost: async (params: any) => {
    const response = await service.post('/api/document/recycle/delete', params)
    return { data: response.data }
  }
}
