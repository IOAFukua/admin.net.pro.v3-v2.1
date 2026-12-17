/* tslint:disable */
/* eslint-disable */
/**
 * Document Statistics API
 * 文档统计API
 */

import { service } from '@/utils/request'

// 临时实现：直接使用 service 调用 API
export const DocumentStatisticsApiInstance: any = {
  // 获取文档统计
  apiDocumentStatisticsGet: async () => {
    const response = await service.get('/api/document/statistics')
    return { data: response.data }
  }
}
