<template>
  <div class="document-statistics-container" v-loading="state.loading">
    <!-- 统计卡片 -->
    <el-row :gutter="10" class="mb10">
      <el-col :xs="24" :sm="12" :md="4" :lg="4" :xl="4">
        <el-card shadow="hover" class="stat-card stat-card-primary">
          <div class="stat-item">
            <div class="stat-icon-wrapper">
              <el-icon class="stat-icon"><ele-Document /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-label">文档总数</div>
              <div class="stat-value">{{ statistics.totalCount || 0 }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :xs="24" :sm="12" :md="4" :lg="4" :xl="4">
        <el-card shadow="hover" class="stat-card stat-card-success">
          <div class="stat-item">
            <div class="stat-icon-wrapper">
              <el-icon class="stat-icon"><ele-FolderOpened /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-label">总大小</div>
              <div class="stat-value">
                <span class="stat-number">{{ getSizeNumber(statistics.totalSizeInfo) }}</span>
                <span class="stat-unit">{{ getSizeUnit(statistics.totalSizeInfo) }}</span>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :xs="24" :sm="12" :md="4" :lg="4" :xl="4">
        <el-card shadow="hover" class="stat-card stat-card-warning">
          <div class="stat-item">
            <div class="stat-icon-wrapper">
              <el-icon class="stat-icon"><ele-Upload /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-label">今日上传</div>
              <div class="stat-value">{{ statistics.todayUploadCount || 0 }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :xs="24" :sm="12" :md="4" :lg="4" :xl="4">
        <el-card shadow="hover" class="stat-card stat-card-info">
          <div class="stat-item">
            <div class="stat-icon-wrapper">
              <el-icon class="stat-icon"><ele-View /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-label">今日访问</div>
              <div class="stat-value">{{ statistics.todayAccessCount || 0 }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :xs="24" :sm="12" :md="4" :lg="4" :xl="4">
        <el-card shadow="hover" class="stat-card stat-card-info-share">
          <div class="stat-item">
            <div class="stat-icon-wrapper">
              <el-icon class="stat-icon"><ele-Share /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-label">分享数量</div>
              <div class="stat-value">{{ statistics.totalShareCount || 0 }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
      <el-col :xs="24" :sm="12" :md="4" :lg="4" :xl="4">
        <el-card shadow="hover" class="stat-card stat-card-danger">
          <div class="stat-item">
            <div class="stat-icon-wrapper">
              <el-icon class="stat-icon"><ele-Delete /></el-icon>
            </div>
            <div class="stat-content">
              <div class="stat-label">回收站</div>
              <div class="stat-value">{{ statistics.recycleCount || 0 }}</div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 图表区域 -->
    <el-row :gutter="10">
      <!-- 按类型统计 -->
      <el-col :xs="24" :sm="24" :md="12" :lg="12" :xl="12" class="mb10">
        <el-card shadow="hover">
          <template #header>
            <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"><ele-Menu /></el-icon>
            <span>按类型统计</span>
          </template>
          <scEcharts v-if="typeChartOption.series && typeChartOption.series.length > 0" height="400px" :option="typeChartOption" />
          <el-empty v-else description="暂无数据" />
        </el-card>
      </el-col>

      <!-- 按分类统计 -->
      <el-col :xs="24" :sm="24" :md="12" :lg="12" :xl="12" class="mb10">
        <el-card shadow="hover">
          <template #header>
            <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"><ele-Menu /></el-icon>
            <span>按分类统计</span>
          </template>
          <scEcharts v-if="categoryChartOption.series && categoryChartOption.series.length > 0" height="400px" :option="categoryChartOption" />
          <el-empty v-else description="暂无数据" />
        </el-card>
      </el-col>
    </el-row>

    <!-- 详细统计表格 -->
    <el-row :gutter="10">
      <el-col :xs="24" :sm="24" :md="12" :lg="12" :xl="12" class="mb10">
        <el-card shadow="hover">
          <template #header>
            <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"><ele-Menu /></el-icon>
            <span>类型统计详情</span>
          </template>
          <el-table :data="statistics.typeStatistics || []" border style="width: 100%">
            <el-table-column type="index" label="序号" width="60" align="center" />
            <el-table-column label="缩略图" align="center">
              <template #default="{ row }">
                <!-- <img :src="getDocumentTypeIcon(row.documentType)" class="type-icon" alt="" /> -->
                <FileIcons :name="getDocumentTypeName(row.documentType).ext" :width="30" :height="30" />
              </template>
            </el-table-column>
            <el-table-column prop="documentType" label="文档类型" align="center">
              <template #default="{ row }">
                {{ getDocumentTypeName(row.documentType).name }}
              </template>
            </el-table-column>
            <el-table-column prop="count" label="数量" align="center" />
            <el-table-column prop="sizeKb" label="大小" align="center">
              <template #default="{ row }">
                {{ formatFileSize(row.sizeKb) }}
              </template>
            </el-table-column>
          </el-table>
        </el-card>
      </el-col>

      <el-col :xs="24" :sm="24" :md="12" :lg="12" :xl="12" class="mb20">
        <el-card shadow="hover">
          <template #header>
            <el-icon size="16" style="margin-right: 3px; display: inline; vertical-align: middle"><ele-Menu /></el-icon>
            <span>分类统计详情</span>
          </template>
          <el-table :data="statistics.categoryStatistics || []" border style="width: 100%">
            <el-table-column type="index" label="序号" width="60" align="center" />
            <el-table-column label="缩略图" align="center">
              <template #default="{ row }">
                <el-icon class="category-icon"><ele-Document /></el-icon>
              </template>
            </el-table-column>
            <el-table-column prop="categoryName" label="分类名称" align="center" />
            <el-table-column prop="count" label="数量" align="center" />
            <el-table-column prop="sizeKb" label="大小" align="center">
              <template #default="{ row }">
                {{ formatFileSize(row.sizeKb) }}
              </template>
            </el-table-column>
          </el-table>
        </el-card>
      </el-col>
    </el-row>
  </div>
</template>

<script lang="ts" setup>
  import { reactive, ref, onMounted, defineAsyncComponent } from 'vue'
  import { ElMessage } from 'element-plus'
  import FileIconsModule from 'file-icons-vue'
  const FileIcons = FileIconsModule.default || FileIconsModule

  import { DocumentStatisticsApiInstance } from '@/api-services/document/apis/statistics-api'

  const scEcharts = defineAsyncComponent(() => import('@/components/scEcharts/index.vue'))

  const state = reactive({
    loading: false
  })

  const statistics = ref<any>({
    totalCount: 0,
    totalSizeKb: 0,
    totalSizeInfo: '0 B',
    todayUploadCount: 0,
    todayDownloadCount: 0,
    todayAccessCount: 0,
    totalShareCount: 0,
    recycleCount: 0,
    typeStatistics: [],
    categoryStatistics: []
  })

  const typeChartOption = ref<any>({})
  const categoryChartOption = ref<any>({})

  // 文档类型映射
  const documentTypeMap: Record<number, { name: string; ext: string }> = {
    1: { name: 'Word', ext: '.docx' },
    2: { name: 'Excel', ext: '.xlsx' },
    3: { name: 'PDF', ext: '.pdf' },
    4: { name: 'PPT', ext: '.pptx' },
    5: { name: 'TXT', ext: '.txt' },
    6: { name: 'Video', ext: '.mp4' },
    7: { name: 'Audio', ext: '.mp3' },
    8: { name: 'Image', ext: '.jpg' },
    9: { name: 'Zip', ext: '.zip' },
    10: { name: 'Rar', ext: '.rar' },
    99: { name: 'Other', ext: '' }
  }

  const getDocumentTypeName = (type: number): { name: string; ext: string } => {
    return documentTypeMap[type] || '未知'
  }

  const formatFileSize = (kb: number): string => {
    if (kb < 1024) {
      return `${kb} KB`
    } else if (kb < 1024 * 1024) {
      return `${(kb / 1024).toFixed(2)} MB`
    } else {
      return `${(kb / (1024 * 1024)).toFixed(2)} GB`
    }
  }

  // 从格式化的大小字符串中提取数值部分
  const getSizeNumber = (sizeInfo: string): string => {
    if (!sizeInfo) return '0'
    const match = sizeInfo.match(/^([\d.]+)/)
    return match ? match[1] : '0'
  }

  // 从格式化的大小字符串中提取单位部分
  const getSizeUnit = (sizeInfo: string): string => {
    if (!sizeInfo) return 'B'
    const match = sizeInfo.match(/\s*([A-Z]+)$/)
    return match ? match[1] : 'B'
  }

  const loadStatistics = async () => {
    state.loading = true
    try {
      const res = await DocumentStatisticsApiInstance.apiDocumentStatisticsGet()
      // API返回的数据结构：{ code, result, ... }，实际数据在 result 字段中
      statistics.value = res.data?.result || res.data || {}

      // 更新类型统计图表
      updateTypeChart()
      // 更新分类统计图表
      updateCategoryChart()
    } catch (error) {
      console.error('加载统计数据失败:', error)
      ElMessage.error('加载统计数据失败')
    } finally {
      state.loading = false
    }
  }

  const updateTypeChart = () => {
    const typeStats = statistics.value.typeStatistics || []
    if (typeStats.length === 0) {
      typeChartOption.value = {}
      return
    }

    typeChartOption.value = {
      tooltip: {
        trigger: 'item',
        formatter: '{a} <br/>{b}: {c} ({d}%)'
      },
      legend: {
        orient: 'vertical',
        left: 'left',
        data: typeStats.map((item: any) => getDocumentTypeName(item.documentType).name)
      },
      series: [
        {
          name: '文档类型',
          type: 'pie',
          radius: ['40%', '70%'],
          avoidLabelOverlap: false,
          itemStyle: {
            borderRadius: 10,
            borderColor: '#fff',
            borderWidth: 2
          },
          label: {
            show: true,
            formatter: '{b}: {c}\n({d}%)'
          },
          emphasis: {
            label: {
              show: true,
              fontSize: '16',
              fontWeight: 'bold'
            }
          },
          labelLine: {
            show: true
          },
          data: typeStats.map((item: any) => ({
            value: item.count,
            name: getDocumentTypeName(item.documentType).name
          }))
        }
      ]
    }
  }

  const updateCategoryChart = () => {
    const categoryStats = statistics.value.categoryStatistics || []
    if (categoryStats.length === 0) {
      categoryChartOption.value = {}
      return
    }

    // 只显示前10个分类
    const topCategories = categoryStats.slice(0, 10)

    categoryChartOption.value = {
      tooltip: {
        trigger: 'axis',
        axisPointer: {
          type: 'shadow'
        }
      },
      grid: {
        left: '3%',
        right: '4%',
        bottom: '3%',
        containLabel: true
      },
      xAxis: {
        type: 'category',
        data: topCategories.map((item: any) => item.categoryName),
        axisLabel: {
          rotate: 45,
          interval: 0
        }
      },
      yAxis: {
        type: 'value'
      },
      series: [
        {
          name: '文档数量',
          type: 'bar',
          data: topCategories.map((item: any) => item.count),
          itemStyle: {
            color: '#409EFF'
          }
        }
      ]
    }
  }

  onMounted(() => {
    loadStatistics()
  })
</script>

<style lang="scss" scoped>
  .document-statistics-container {
    padding: 5px;

    .stat-card {
      border: none;
      border-radius: 12px;
      transition: all 0.3s ease;
      cursor: pointer;
      overflow: hidden;
      position: relative;
      height: 100%;

      &:hover {
        transform: translateY(-4px);
        box-shadow: 0 8px 24px rgba(0, 0, 0, 0.12) !important;

        .stat-icon-wrapper {
          transform: scale(1.1);
        }
      }

      .stat-item {
        display: flex;
        align-items: center;
        padding: 16px;
        position: relative;
        z-index: 1;

        .stat-icon-wrapper {
          width: 56px;
          height: 56px;
          border-radius: 12px;
          display: flex;
          align-items: center;
          justify-content: center;
          margin-right: 16px;
          flex-shrink: 0;
          transition: all 0.3s ease;

          .stat-icon {
            font-size: 28px;
            color: #ffffff;
            transition: all 0.3s ease;
          }
        }

        .stat-content {
          flex: 1;
          min-width: 0;

          .stat-label {
            font-size: 14px;
            color: rgba(255, 255, 255, 0.9);
            margin-bottom: 8px;
            font-weight: 500;
            white-space: nowrap;
          }

          .stat-value {
            font-size: 24px;
            font-weight: bold;
            color: #ffffff;
            display: flex;
            align-items: baseline;
            gap: 4px;
            line-height: 1.2;

            .stat-number {
              font-size: 24px;
              font-weight: bold;
              color: #ffffff;
            }

            .stat-unit {
              font-size: 14px;
              font-weight: normal;
              color: rgba(255, 255, 255, 0.8);
              margin-left: 2px;
            }
          }
        }
      }

      // 响应式优化
      @media (max-width: 768px) {
        .stat-item {
          padding: 12px;

          .stat-icon-wrapper {
            width: 48px;
            height: 48px;
            margin-right: 12px;

            .stat-icon {
              font-size: 24px;
            }
          }

          .stat-content {
            .stat-label {
              font-size: 12px;
              margin-bottom: 6px;
            }

            .stat-value {
              font-size: 20px;

              .stat-number {
                font-size: 20px;
              }

              .stat-unit {
                font-size: 12px;
              }
            }
          }
        }
      }

      // 主色调卡片 - 文档总数
      &.stat-card-primary {
        background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);

        .stat-icon-wrapper {
          background: rgba(255, 255, 255, 0.2);
          backdrop-filter: blur(10px);
        }
      }

      // 成功色卡片 - 总大小
      &.stat-card-success {
        background: linear-gradient(135deg, #11998e 0%, #38ef7d 100%);

        .stat-icon-wrapper {
          background: rgba(255, 255, 255, 0.2);
          backdrop-filter: blur(10px);
        }
      }

      // 警告色卡片 - 今日上传
      &.stat-card-warning {
        background: linear-gradient(135deg, #f093fb 0%, #f5576c 100%);

        .stat-icon-wrapper {
          background: rgba(255, 255, 255, 0.2);
          backdrop-filter: blur(10px);
        }
      }

      // 信息色卡片 - 今日访问
      &.stat-card-info {
        background: linear-gradient(135deg, #4facfe 0%, #00f2fe 100%);

        .stat-icon-wrapper {
          background: rgba(255, 255, 255, 0.2);
          backdrop-filter: blur(10px);
        }
      }

      // 信息色卡片 - 分享数量
      &.stat-card-info-share {
        background: linear-gradient(135deg, #11998e 0%, #764ba2 100%);

        .stat-icon-wrapper {
          background: rgba(255, 255, 255, 0.2);
          backdrop-filter: blur(10px);
        }
      }

      // 危险色卡片 - 回收站
      &.stat-card-danger {
        background: linear-gradient(135deg, #fa709a 0%, #fee140 100%);

        .stat-icon-wrapper {
          background: rgba(255, 255, 255, 0.2);
          backdrop-filter: blur(10px);
        }
      }
    }

    .mb20 {
      margin-bottom: 20px;
    }

    .type-icon {
      width: 32px;
      height: 32px;
      object-fit: contain;
    }

    .category-icon {
      font-size: 30px;
      height: 37.5px;
      color: var(--el-color-primary-light-3);
      vertical-align: middle;
    }
  }
</style>
