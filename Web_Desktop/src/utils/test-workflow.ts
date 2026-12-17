import { getAPI } from '/@/utils/axios-utils';
import { WorkflowDefinitionApi } from '/@/api-plugins/_workflow';

export interface TestWorkflowConfig {
  name: string;
  type: 'approval' | 'branch' | 'parallel' | 'complex';
}

const workflowApi = getAPI(WorkflowDefinitionApi);

export async function createTestWorkflow(config: TestWorkflowConfig): Promise<number | null> {
  try {
    const nodes: any[] = [];
    const edges: any[] = [];
    let nodeId = 0;
    let edgeId = 0;

    const startNode = {
      id: `node_${++nodeId}`,
      type: 0,
      x: 100,
      y: 200,
      label: '开始',
      data: {},
    };
    nodes.push(startNode);

    if (config.type === 'approval') {
      const approvalNode = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 350,
        y: 200,
        label: '审批',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'admin',
          title: '测试审批任务',
        },
      };
      nodes.push(approvalNode);

      const endNode = {
        id: `node_${++nodeId}`,
        type: 2,
        x: 600,
        y: 200,
        label: '结束',
        data: {},
      };
      nodes.push(endNode);

      edges.push({
        id: `edge_${++edgeId}`,
        source: startNode.id,
        sourceAnchor: 'body-right-0',
        target: approvalNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 0,
        targetType: 1,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode.id,
        sourceAnchor: 'body-right-0',
        target: endNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 1,
        targetType: 2,
      });
    } else if (config.type === 'branch') {
      const conditionNode = {
        id: `node_${++nodeId}`,
        type: 3,
        x: 350,
        y: 200,
        label: '条件判断',
        data: {
          condition: 'amount > 1000',
          trueBranch: '是',
          falseBranch: '否',
        },
      };
      nodes.push(conditionNode);

      const approvalNode1 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 550,
        y: 120,
        label: '高级审批',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'manager',
          title: '高级审批任务',
        },
      };
      nodes.push(approvalNode1);

      const approvalNode2 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 550,
        y: 280,
        label: '普通审批',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'staff',
          title: '普通审批任务',
        },
      };
      nodes.push(approvalNode2);

      const mergeNode = {
        id: `node_${++nodeId}`,
        type: 4,
        x: 750,
        y: 200,
        label: '合并',
        data: {},
      };
      nodes.push(mergeNode);

      const endNode = {
        id: `node_${++nodeId}`,
        type: 2,
        x: 950,
        y: 200,
        label: '结束',
        data: {},
      };
      nodes.push(endNode);

      edges.push({
        id: `edge_${++edgeId}`,
        source: startNode.id,
        sourceAnchor: 'body-right-0',
        target: conditionNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 0,
        targetType: 3,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: conditionNode.id,
        sourceAnchor: 'body-right-0',
        target: approvalNode1.id,
        targetAnchor: 'body-left-0',
        sourceType: 3,
        targetType: 1,
        label: '是',
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: conditionNode.id,
        sourceAnchor: 'body-right-1',
        target: approvalNode2.id,
        targetAnchor: 'body-left-0',
        sourceType: 3,
        targetType: 1,
        label: '否',
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode1.id,
        sourceAnchor: 'body-right-0',
        target: mergeNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 1,
        targetType: 4,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode2.id,
        sourceAnchor: 'body-right-0',
        target: mergeNode.id,
        targetAnchor: 'body-left-1',
        sourceType: 1,
        targetType: 4,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: mergeNode.id,
        sourceAnchor: 'body-right-0',
        target: endNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 4,
        targetType: 2,
      });
    } else if (config.type === 'parallel') {
      const forkNode = {
        id: `node_${++nodeId}`,
        type: 5,
        x: 350,
        y: 200,
        label: '并行分支',
        data: {},
      };
      nodes.push(forkNode);

      const approvalNode1 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 550,
        y: 120,
        label: '审批A',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'admin',
          title: '审批任务A',
        },
      };
      nodes.push(approvalNode1);

      const approvalNode2 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 550,
        y: 280,
        label: '审批B',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'manager',
          title: '审批任务B',
        },
      };
      nodes.push(approvalNode2);

      const joinNode = {
        id: `node_${++nodeId}`,
        type: 6,
        x: 750,
        y: 200,
        label: '并行汇合',
        data: {},
      };
      nodes.push(joinNode);

      const endNode = {
        id: `node_${++nodeId}`,
        type: 2,
        x: 950,
        y: 200,
        label: '结束',
        data: {},
      };
      nodes.push(endNode);

      edges.push({
        id: `edge_${++edgeId}`,
        source: startNode.id,
        sourceAnchor: 'body-right-0',
        target: forkNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 0,
        targetType: 5,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: forkNode.id,
        sourceAnchor: 'body-right-0',
        target: approvalNode1.id,
        targetAnchor: 'body-left-0',
        sourceType: 5,
        targetType: 1,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: forkNode.id,
        sourceAnchor: 'body-right-1',
        target: approvalNode2.id,
        targetAnchor: 'body-left-0',
        sourceType: 5,
        targetType: 1,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode1.id,
        sourceAnchor: 'body-right-0',
        target: joinNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 1,
        targetType: 6,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode2.id,
        sourceAnchor: 'body-right-0',
        target: joinNode.id,
        targetAnchor: 'body-left-1',
        sourceType: 1,
        targetType: 6,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: joinNode.id,
        sourceAnchor: 'body-right-0',
        target: endNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 6,
        targetType: 2,
      });
    } else if (config.type === 'complex') {
      const approvalNode1 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 280,
        y: 200,
        label: '初审',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'staff',
          title: '初审任务',
        },
      };
      nodes.push(approvalNode1);

      const conditionNode = {
        id: `node_${++nodeId}`,
        type: 3,
        x: 480,
        y: 200,
        label: '金额判断',
        data: {
          condition: 'amount > 5000',
          trueBranch: '是',
          falseBranch: '否',
        },
      };
      nodes.push(conditionNode);

      const approvalNode2 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 680,
        y: 120,
        label: '经理审批',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'manager',
          title: '经理审批',
        },
      };
      nodes.push(approvalNode2);

      const forkNode = {
        id: `node_${++nodeId}`,
        type: 5,
        x: 880,
        y: 120,
        label: '并行审批',
        data: {},
      };
      nodes.push(forkNode);

      const approvalNode3 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 1080,
        y: 60,
        label: '财务审批',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'finance',
          title: '财务审批',
        },
      };
      nodes.push(approvalNode3);

      const approvalNode4 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 1080,
        y: 180,
        label: '法务审批',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'legal',
          title: '法务审批',
        },
      };
      nodes.push(approvalNode4);

      const joinNode = {
        id: `node_${++nodeId}`,
        type: 6,
        x: 1280,
        y: 120,
        label: '汇合',
        data: {},
      };
      nodes.push(joinNode);

      const approvalNode5 = {
        id: `node_${++nodeId}`,
        type: 1,
        x: 680,
        y: 280,
        label: '直接审批',
        data: {
          approvalType: 'single',
          assigneeType: 'role',
          assignee: 'admin',
          title: '直接审批',
        },
      };
      nodes.push(approvalNode5);

      const mergeNode = {
        id: `node_${++nodeId}`,
        type: 4,
        x: 1480,
        y: 200,
        label: '最终合并',
        data: {},
      };
      nodes.push(mergeNode);

      const endNode = {
        id: `node_${++nodeId}`,
        type: 2,
        x: 1680,
        y: 200,
        label: '结束',
        data: {},
      };
      nodes.push(endNode);

      edges.push({
        id: `edge_${++edgeId}`,
        source: startNode.id,
        sourceAnchor: 'body-right-0',
        target: approvalNode1.id,
        targetAnchor: 'body-left-0',
        sourceType: 0,
        targetType: 1,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode1.id,
        sourceAnchor: 'body-right-0',
        target: conditionNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 1,
        targetType: 3,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: conditionNode.id,
        sourceAnchor: 'body-right-0',
        target: approvalNode2.id,
        targetAnchor: 'body-left-0',
        sourceType: 3,
        targetType: 1,
        label: '是',
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: conditionNode.id,
        sourceAnchor: 'body-right-1',
        target: approvalNode5.id,
        targetAnchor: 'body-left-0',
        sourceType: 3,
        targetType: 1,
        label: '否',
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode2.id,
        sourceAnchor: 'body-right-0',
        target: forkNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 1,
        targetType: 5,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: forkNode.id,
        sourceAnchor: 'body-right-0',
        target: approvalNode3.id,
        targetAnchor: 'body-left-0',
        sourceType: 5,
        targetType: 1,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: forkNode.id,
        sourceAnchor: 'body-right-1',
        target: approvalNode4.id,
        targetAnchor: 'body-left-0',
        sourceType: 5,
        targetType: 1,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode3.id,
        sourceAnchor: 'body-right-0',
        target: joinNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 1,
        targetType: 6,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode4.id,
        sourceAnchor: 'body-right-0',
        target: joinNode.id,
        targetAnchor: 'body-left-1',
        sourceType: 1,
        targetType: 6,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: joinNode.id,
        sourceAnchor: 'body-right-0',
        target: mergeNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 6,
        targetType: 4,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: approvalNode5.id,
        sourceAnchor: 'body-right-0',
        target: mergeNode.id,
        targetAnchor: 'body-left-1',
        sourceType: 1,
        targetType: 4,
      });

      edges.push({
        id: `edge_${++edgeId}`,
        source: mergeNode.id,
        sourceAnchor: 'body-right-0',
        target: endNode.id,
        targetAnchor: 'body-left-0',
        sourceType: 4,
        targetType: 2,
      });
    }

    const response = await workflowApi.apiWorkflowDefinitionAddPost({
      name: config.name,
      code: `TEST_${Date.now().toString(36).toUpperCase()}`,
      flowNodes: JSON.stringify(nodes),
      flowEdges: JSON.stringify(edges),
      formConfig: '',
    });

    if (response.data.code === 200 && response.data.result) {
      console.log(`测试工作流 "${config.name}" 创建成功，ID: ${response.data.result}`);
      return response.data.result;
    }

    console.error('创建测试工作流失败:', response.data.message);
    return null;

  } catch (error) {
    console.error('创建测试工作流异常:', error);
    return null;
  }
}

export async function createAllTestWorkflows(): Promise<void> {
  await createTestWorkflow({ name: '测试审批流程', type: 'approval' });
  await createTestWorkflow({ name: '测试分支流程', type: 'branch' });
  await createTestWorkflow({ name: '测试并行流程', type: 'parallel' });
  await createTestWorkflow({ name: '测试复杂流程', type: 'complex' });
  console.log('所有测试工作流创建完成');
}