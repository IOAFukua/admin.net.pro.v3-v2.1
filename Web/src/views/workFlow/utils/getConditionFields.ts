/**
 * 业务表单连线条件字段配置工具
 * 提供从配置文件中读取预设条件字段的功能
 */

import type { ConditionField } from '/@/views/workFlow/workflowForm/index';
import { workflowFormConfigs } from '/@/views/workFlow/workflowForm/index';

/**
 * 获取业务模块的预设连线条件字段
 *
 * @param businessModule - 业务模块名称（如 'Leave', 'Expense'）
 * @returns 条件字段数组，如果未配置则返回空数组
 */
export const getConditionFields = (businessModule: string): ConditionField[] => {
	const config = workflowFormConfigs[businessModule];
	return config?.conditionFields || [];
};

/**
 * 检查业务模块是否配置了连线条件字段
 *
 * @param businessModule - 业务模块名称
 * @returns true 表示已配置，false 表示未配置
 */
export const hasConditionFields = (businessModule: string): boolean => {
	const config = workflowFormConfigs[businessModule];
	return !!config?.conditionFields && config.conditionFields.length > 0;
};

/**
 * 获取所有已配置条件字段的业务模块列表
 *
 * @returns 业务模块名称数组
 */
export const getModulesWithConditionFields = (): string[] => {
	return Object.entries(workflowFormConfigs)
		.filter(([_, config]) => config.conditionFields && config.conditionFields.length > 0)
		.map(([module, _]) => module);
};
