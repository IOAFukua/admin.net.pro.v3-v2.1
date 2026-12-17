/**
 * 业务表单配置索引文件
 * 自动聚合 workflowForm 目录下的所有业务模块配置
 *
 * 使用说明：
 * 1. 新增业务模块时，在 workflowForm 目录下创建新的 .ts 文件
 * 2. 确保新文件导出一个 default 对象（BusinessModuleCreateOptions 类型）
 * 3. 该文件会自动发现并加载所有配置
 */

import type { WorkflowFormConfig } from './types';
export type { ConditionField, WorkflowFormConfig } from './types';

const workflowFormModules = import.meta.glob<{ default: WorkflowFormConfig }>(['./*.ts', '!./index.ts', '!./types.ts'], { eager: true });

/**
 * 业务表单配置集合
 * key: 业务模块的 value 值（如 'Leave', 'Expense'）
 * value: 业务模块配置对象
 */
export const workflowFormConfigs: Record<string, WorkflowFormConfig> = Object.values(workflowFormModules).reduce(
	(acc, moduleConfig) => {
		const config = moduleConfig?.default;
		if (!config?.value) return acc;

		acc[config.value] = config;
		return acc;
	},
	{} as Record<string, WorkflowFormConfig>
);

/**
 * 获取所有业务表单配置
 */
export const getAllWorkflowFormConfigs = (): Record<string, WorkflowFormConfig> => {
	return workflowFormConfigs;
};

/**
 * 根据模块值获取单个业务表单配置
 */
export const getWorkflowFormConfig = (moduleValue: string): WorkflowFormConfig | undefined => {
	return workflowFormConfigs[moduleValue];
};

/**
 * 获取所有业务模块的 value 列表
 */
export const getWorkflowFormValues = (): string[] => {
	return Object.keys(workflowFormConfigs);
};

export default workflowFormConfigs;
