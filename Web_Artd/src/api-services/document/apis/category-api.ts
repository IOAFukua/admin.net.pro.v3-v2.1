/* tslint:disable */
/* eslint-disable */
/**
 * Document Category API
 * 文档分类API
 *
 * 注意：此 API 需要通过 Swagger 生成实际的 API 类定义
 * 当前使用临时实现，使用 axios-utils 直接调用 API
 */

import { service } from '@/utils/request'

// TODO: 待 API 生成后，使用实际的 DocumentCategoryApi 类型
// import { getAPI } from '@/utils/axios-utils';
// import { DocumentCategoryApi } from '../api';
// export const DocumentCategoryApiInstance = getAPI<DocumentCategoryApi>();

// 临时实现：直接使用 service 调用 API
export const DocumentCategoryApiInstance: any = {
  // 获取分类树
  apiDocumentCategoryTreeGet: async (name?: string) => {
    const params = name ? { name } : {}
    const response = await service.get('/api/document/category/tree', { params })
    return { data: response.data }
  },
  // 新增
  apiDocumentCategoryAddPost: async (params: any) => {
    const response = await service.post('/api/document/category/add', params)
    return { data: response.data }
  },
  // 更新
  apiDocumentCategoryUpdatePost: async (params: any) => {
    const response = await service.post('/api/document/category/update', params)
    return { data: response.data }
  },
  // 删除
  apiDocumentCategoryDeletePost: async (params: any) => {
    const response = await service.post('/api/document/category/delete', params)
    return { data: response.data }
  }
}
