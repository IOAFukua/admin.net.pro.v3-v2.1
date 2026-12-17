import type { OsApp } from '/@/types';
import { ImageViewer, PdfViewer, TextEditor, MarkdownEditor } from '/@/views/tools';

// 工具类型定义
export interface ToolConfig {
  id: string;
  name: string;
  icon: string;
  component: any;
  fileExtensions?: string[];
  MIMEType?: string[];
}

// 工具管理器
class ToolManager {
  private tools: Map<string, ToolConfig> = new Map();
  private fileExtensionMap: Map<string, string> = new Map();
  private MIMETypeMap: Map<string, string> = new Map();

  constructor() {
    this.registerDefaultTools();
  }

  // 注册默认工具
  private registerDefaultTools() {
    this.registerTool({
      id: 'image-viewer',
      name: '图片查看器',
      icon: 'file-image',
      component: ImageViewer,
      fileExtensions: ['.jpg', '.jpeg', '.png', '.gif', '.webp', '.bmp'],
      MIMEType: ['image/jpeg', 'image/png', 'image/gif', 'image/webp', 'image/bmp'],
    });

    this.registerTool({
      id: 'pdf-viewer',
      name: 'PDF查看器',
      icon: 'file-pdf',
      component: PdfViewer,
      fileExtensions: ['.pdf'],
      MIMEType: ['application/pdf'],
    });

    this.registerTool({
      id: 'text-editor',
      name: '文本编辑器',
      icon: 'file-text',
      component: TextEditor,
      fileExtensions: ['.txt', '.md', '.js', '.ts', '.html', '.css', '.json', '.xml'],
      MIMEType: [
        'text/plain',
        'text/markdown',
        'text/javascript',
        'text/typescript',
        'text/html',
        'text/css',
        'application/json',
        'application/xml',
      ],
    });

    this.registerTool({
      id: 'markdown-editor',
      name: 'Markdown编辑器',
      icon: 'file-text',
      component: MarkdownEditor,
      fileExtensions: ['.md', '.markdown'],
      MIMEType: ['text/markdown'],
    });
  }

  // 注册工具
  registerTool(tool: ToolConfig) {
    this.tools.set(tool.id, tool);

    // 注册文件扩展名绑定
    if (tool.fileExtensions) {
      tool.fileExtensions.forEach((ext) => {
        this.fileExtensionMap.set(ext.toLowerCase(), tool.id);
      });
    }

    // 注册MIME类型绑定
    if (tool.MIMEType) {
      tool.MIMEType.forEach((mime) => {
        this.MIMETypeMap.set(mime.toLowerCase(), tool.id);
      });
    }
  }

  // 获取所有工具
  getTools(): ToolConfig[] {
    return Array.from(this.tools.values());
  }

  // 根据ID获取工具
  getToolById(id: string): ToolConfig | undefined {
    return this.tools.get(id);
  }

  // 根据文件扩展名获取工具
  getToolByFileExtension(extension: string): ToolConfig | undefined {
    const toolId = this.fileExtensionMap.get(extension.toLowerCase());
    return toolId ? this.tools.get(toolId) : undefined;
  }

  // 根据MIME类型获取工具
  getToolByMIMEType(mimeType: string): ToolConfig | undefined {
    const toolId = this.MIMETypeMap.get(mimeType.toLowerCase());
    return toolId ? this.tools.get(toolId) : undefined;
  }

  // 获取工具配置
  getToolConfig(toolId: string): ToolConfig | undefined {
    return this.tools.get(toolId);
  }
}

// 导出单例
export const toolManager = new ToolManager();
