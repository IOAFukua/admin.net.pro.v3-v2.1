<template>
  <div class="workflow-form-render">
    <div v-if="loading" class="form-loading">
      <el-skeleton :rows="5" animated />
    </div>
    <div v-else-if="formJson && formJson.widgetList && formJson.widgetList.length > 0">
      <v-form-render :form-json="formJson" :form-data="formData" :disabled="disabled" />
      <div v-if="showMeta" class="form-meta" style="margin-top: 10px">
        <el-tag v-if="formVersion" type="info">表单版本：v{{ formVersion }}</el-tag>
        <el-tag v-if="submitTime" type="info" style="margin-left: 8px">提交时间：{{ formatDateTime(submitTime) }}</el-tag>
      </div>
    </div>
    <el-alert v-else-if="formJson" type="info" :closable="false" title="表单为空" description="表单结构已加载，但未包含任何字段" />
    <el-empty v-else description="暂无表单记录" />
  </div>
</template>

<script lang="ts" setup>
  import { computed } from 'vue'
  import { formatDate } from '@/utils/formatTime'

  interface Props {
    // 表单 Schema JSON 字符串
    schemaJson?: string | null
    // 表单数据 JSON 字符串
    formData?: string | null
    // 是否禁用（只读）
    disabled?: boolean
    // 是否显示元信息（版本、提交时间等）
    showMeta?: boolean
    // 表单版本
    formVersion?: number | string
    // 提交时间
    submitTime?: string
    // 是否加载中
    loading?: boolean
  }

  const props = withDefaults(defineProps<Props>(), {
    schemaJson: null,
    formData: null,
    disabled: true,
    showMeta: true,
    formVersion: undefined,
    submitTime: undefined,
    loading: false
  })

  // 格式化日期时间
  const formatDateTime = (dateTime: string) => {
    if (!dateTime) return ''
    return formatDate(new Date(dateTime), 'YYYY-mm-dd HH:MM:SS')
  }

  // 解析表单 JSON，确保格式符合 VForm3 渲染器要求
  const parseFormJson = (value?: string | null) => {
    if (!value || value.trim() === '') return null
    try {
      const parsed = JSON.parse(value)
      // VForm3 渲染器期望的格式是包含 widgetList 的对象
      if (parsed && typeof parsed === 'object') {
        // 优先使用顶层的 widgetList（如果存在且是数组）
        if (parsed.widgetList && Array.isArray(parsed.widgetList)) {
          // 确保 formConfig 存在
          return {
            widgetList: parsed.widgetList,
            formConfig: parsed.formConfig ||
              parsed.schema?.formConfig || {
                labelWidth: 80,
                labelPosition: 'left',
                size: 'default',
                modelName: 'formData',
                refName: 'vForm',
                rulesName: 'rules'
              },
            // 保留其他顶层属性（排除 schema，因为已经提取了）
            ...Object.keys(parsed)
              .filter((k) => k !== 'schema')
              .reduce((acc, k) => {
                if (k !== 'widgetList' && k !== 'formConfig') {
                  acc[k] = parsed[k]
                }
                return acc
              }, {} as any)
          }
        }
        // 如果顶层没有 widgetList，尝试从 schema 中提取
        if (parsed.schema && typeof parsed.schema === 'object') {
          if (parsed.schema.widgetList && Array.isArray(parsed.schema.widgetList)) {
            return {
              widgetList: parsed.schema.widgetList,
              formConfig: parsed.schema.formConfig ||
                parsed.formConfig || {
                  labelWidth: 80,
                  labelPosition: 'left',
                  size: 'default',
                  modelName: 'formData',
                  refName: 'vForm',
                  rulesName: 'rules'
                },
              // 保留其他顶层属性
              ...Object.keys(parsed)
                .filter((k) => k !== 'schema')
                .reduce((acc, k) => {
                  if (k !== 'widgetList' && k !== 'formConfig') {
                    acc[k] = parsed[k]
                  }
                  return acc
                }, {} as any)
            }
          }
        }
        // 如果是数组，说明是旧格式的 widgetList，包装成标准格式
        if (Array.isArray(parsed)) {
          return {
            widgetList: parsed,
            formConfig: {
              labelWidth: 80,
              labelPosition: 'left',
              size: 'default',
              modelName: 'formData',
              refName: 'vForm',
              rulesName: 'rules'
            }
          }
        }
        // 如果都没有，返回空格式（至少保证格式正确）
        return {
          widgetList: [],
          formConfig: {
            labelWidth: 80,
            labelPosition: 'left',
            size: 'default',
            modelName: 'formData',
            refName: 'vForm',
            rulesName: 'rules'
          }
        }
      }
      return parsed
    } catch (error) {
      console.error('[FormRender] 解析表单 JSON 失败:', error)
      return null
    }
  }

  // 将数组索引格式的表单数据转换为字段名格式
  const convertFormDataToFieldNames = (formData: any, formSchema: any): any => {
    if (!formData || typeof formData !== 'object') {
      return formData
    }

    // 检查是否是数组索引格式（键都是数字字符串）
    const keys = Object.keys(formData)
    const isIndexFormat = keys.length > 0 && keys.every((key) => /^\d+$/.test(key))

    if (!isIndexFormat) {
      // 已经是字段名格式，直接返回
      return formData
    }

    // 从 formSchema 中提取字段名映射
    // 确保正确获取 widgetList（可能在顶层或 schema 中）
    const widgetList = formSchema?.widgetList || formSchema?.schema?.widgetList || []
    const fieldNameMap: { [key: number]: string } = {}

    // 递归提取所有字段的 name 和索引
    // 注意：只提取有 formItemFlag: true 的字段，跳过容器组件
    // 支持所有 VForm3 容器类型：grid、table、tabs、card、sub-form 等
    const extractFields = (widgets: any[], index: number = 0): number => {
      if (!widgets || !Array.isArray(widgets)) {
        return index
      }

      for (const widget of widgets) {
        if (!widget || typeof widget !== 'object') {
          continue
        }

        // 先递归处理子组件（深度优先），确保按顺序提取所有嵌套字段

        // 1. 处理 grid 容器的 cols 属性（grid 使用 cols 而不是 widgetList）
        if (widget.type === 'grid' && widget.cols && Array.isArray(widget.cols)) {
          index = extractFields(widget.cols, index)
        }
        // 2. 处理 table 容器的 columns 属性（table 使用 columns）
        else if (widget.type === 'table' && widget.columns && Array.isArray(widget.columns)) {
          // table 的 columns 中可能包含 widgetList
          for (const column of widget.columns) {
            if (column.widgetList && Array.isArray(column.widgetList)) {
              index = extractFields(column.widgetList, index)
            }
          }
        }
        // 3. 处理 tabs 容器的 tabs 属性（tabs 使用 tabs 数组）
        else if (widget.type === 'tabs' && widget.tabs && Array.isArray(widget.tabs)) {
          // tabs 的每个 tab 可能有 widgetList
          for (const tab of widget.tabs) {
            if (tab.widgetList && Array.isArray(tab.widgetList)) {
              index = extractFields(tab.widgetList, index)
            }
          }
        }
        // 4. 处理 sub-form 容器的 widgetList（子表单）
        else if (widget.type === 'sub-form' && widget.widgetList && Array.isArray(widget.widgetList)) {
          index = extractFields(widget.widgetList, index)
        }
        // 5. 处理其他容器的 widgetList（card、divider、alert 等）
        else if (widget.widgetList && Array.isArray(widget.widgetList) && widget.widgetList.length > 0) {
          index = extractFields(widget.widgetList, index)
        }

        // 处理当前组件（只处理有 formItemFlag: true 的字段）
        // 容器组件（grid、grid-col、table、tabs、card 等）没有 formItemFlag 或 formItemFlag 为 false
        // 所有实际表单字段（input、textarea、select、date、radio、checkbox 等）都有 formItemFlag: true
        if (widget.formItemFlag === true) {
          // VForm3 字段名可能在多个位置：
          // - widget.name（直接属性）
          // - widget.fieldName（直接属性）
          // - widget.options.name（选项中的 name）
          // - widget.options.fieldName（选项中的 fieldName）
          const fieldName = widget.name || widget.fieldName || widget.options?.name || widget.options?.fieldName
          if (fieldName) {
            fieldNameMap[index] = fieldName
            index++
          }
        }
      }
      return index
    }

    extractFields(widgetList)

    // 转换数据格式
    const convertedData: any = {}
    keys.forEach((key) => {
      const keyIndex = parseInt(key)
      // 使用 key 的数值来查找映射，而不是数组索引
      const fieldName = fieldNameMap[keyIndex]
      if (fieldName) {
        convertedData[fieldName] = formData[key]
      } else {
        // 如果找不到映射，可能是额外的数据（如系统字段），保留原键
        convertedData[key] = formData[key]
      }
    })

    return convertedData
  }

  // 计算属性：解析后的表单 JSON
  const formJson = computed(() => {
    return parseFormJson(props.schemaJson)
  })

  // 解析表单数据
  const parseFormData = (value?: string | null, schema?: any) => {
    if (!value) return {}
    try {
      const parsed = JSON.parse(value)
      // 如果是数组索引格式，转换为字段名格式
      const schemaToUse = schema || formJson.value
      if (schemaToUse) {
        return convertFormDataToFieldNames(parsed, schemaToUse)
      }
      return parsed
    } catch {
      return {}
    }
  }

  // 计算属性：解析后的表单数据
  const formData = computed(() => {
    return parseFormData(props.formData, formJson.value)
  })
</script>

<style lang="scss" scoped>
  .workflow-form-render {
    .form-loading {
      padding: 20px;
    }

    .form-meta {
      display: flex;
      align-items: center;
    }
  }
</style>
