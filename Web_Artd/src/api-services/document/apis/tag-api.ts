/* tslint:disable */
/* eslint-disable */
/**
 * Document Tag API
 * 文档标签API
 *
 * 注意：此 API 需要通过 Swagger 生成实际的 API 类定义
 * 当前使用临时实现，使用 axios-utils 直接调用 API
 */

import { service } from '@/utils/request'

// TODO: 待 API 生成后，使用实际的 DocumentTagApi 类型
// import { getAPI } from '@/utils/axios-utils';
// import { DocumentTagApi } from '../api';
// export const DocumentTagApiInstance = getAPI<DocumentTagApi>();

// 临时实现：直接使用 service 调用 API
export const DocumentTagApiInstance: any = {
  // 分页查询
  apiDocumentTagPagePost: async (params: any) => {
    const response = await service.post('/api/document/tag/page', params)
    return { data: response.data }
  },
  // 获取列表
  apiDocumentTagListGet: async () => {
    const response = await service.get('/api/document/tag/list')
    return { data: response.data }
  },
  // 新增
  apiDocumentTagAddPost: async (params: any) => {
    const response = await service.post('/api/document/tag/add', params)
    return { data: response.data }
  },
  // 更新
  apiDocumentTagUpdatePost: async (params: any) => {
    const response = await service.post('/api/document/tag/update', params)
    return { data: response.data }
  },
  // 删除
  apiDocumentTagDeletePost: async (params: any) => {
    const response = await service.post('/api/document/tag/delete', params)
    return { data: response.data }
  }
}
