# Admin.NET Pro v3 Web 前端开发规范

本文档适用于默认管理端 `Web/`。其他前端必须先阅读其现有结构，不默认套用本文件的所有组件和路径。

## 一、技术基线

- Vue 3.5、TypeScript、Composition API。
- Element Plus 2.14。
- Vite 8。
- vxe-table 4。
- pnpm 11，Node.js 22 及以上。

代码生成器当前 `FrontRootPath` 为 `Web`，默认前端目录为 `main`。

## 二、目录与 API

- 页面：`Web/src/views/{业务目录}/{moduleName}/`。
- 手写 API 包装：`Web/src/api/`。
- 生成客户端：`Web/src/api-services/`。
- 公共组件：`Web/src/components/`。
- Hook：`Web/src/hooks/`。
- 状态：`Web/src/stores/`。

`src/api-services/` 属于生成产物，不直接手工修改。新增页面时先查看相邻模块采用哪一种调用方式：

- 使用 `getAPI(...)` 或生成的 `ApiInstance` 调用生成客户端；或
- 使用 `src/api/` 中的业务包装函数。

同一模块内保持一种主要调用方式。GET 查询参数使用 `params` 语义，POST 请求体使用 `data` 语义，最终 URL 以生成客户端、Swagger 或后端显式路由为准。

## 三、列表页面

- 主列表优先使用 v3 代码生成模板的 `vxe-grid` 与 `useVxeTable`。
- 查询区沿用当前模板的关键字段和高级查询折叠模式。
- 查询、重置、分页和排序通过 `vxe-grid` 代理机制统一处理，不额外维护重复分页状态。
- 列配置、溢出提示、日期和字典展示复用现有工具与组件。
- 操作按钮必须具备相应 `v-auth`，同时后端仍需做授权和数据权限校验。
- 页面状态可使用集中 `reactive` 对象；独立 DOM 引用、组件实例和不可变常量可使用 `ref` 或模块常量，不机械禁止 `ref`。

## 四、权限

v3 当前代码生成模板采用斜杠格式：

```text
{moduleName}/page
{moduleName}/add
{moduleName}/update
{moduleName}/delete
{moduleName}/detail
```

- `v-auth`、菜单权限和后端返回的权限值必须完全一致。
- 不从旧项目迁移冒号格式权限，除非任务明确要求并同时迁移代码生成模板、菜单数据和所有引用页面。
- 菜单路径、组件路径、API URL 和按钮权限是不同概念，不互相推导。

## 五、表单与弹窗

- 当前 v3 代码生成模板使用 `el-dialog`，配置 `draggable` 和 `:close-on-click-modal="false"`。
- 表单使用 Element Plus `FormInstance` 校验，提交时处理 loading、防重复提交、成功提示和错误保留。
- 弹窗通过 `defineExpose({ openDialog })` 暴露打开方法，编辑前复制或重新获取详情，避免直接修改表格行对象。
- 提交成功后刷新列表；取消关闭不触发无意义刷新。
- 旧项目的 `AppDialog` 尚未迁入 v3，不得提前引用。后续如迁移，应同步公共组件、全局注册方式和代码生成模板。

## 六、字典

- `g-sys-dict` 已支持 `tag`、`select`、`radio`、`checkbox` 等渲染模式，优先复用。
- 字典数据通过用户状态中的缓存读取，不在每个页面重复请求相同字典。
- 需要维护的状态、类型、来源等配置不硬编码 `el-option`。
- 只有配置项存在额外业务字段、层级、负责人、权限或规则时，才建立独立实体和 CRUD。
- 字典编码与后端、种子数据或数据库配置保持一致。

## 七、样式与文案

- 保持页面现有响应式栅格、全局工具类和 scoped SCSS 风格。
- 优先使用已有公共 class，避免无必要的内联样式和全局选择器。
- 页面文案、校验提示和用户反馈默认使用中文；已有国际化页面沿用其 i18n 模式。
- 操作反馈应明确成功、失败和不可执行原因，不吞掉接口错误。

## 八、多前端边界

- 默认任务只修改 `Web`。
- 需要同步 `Web_Artd`、`Web_Desktop`、`App` 或 `GoView` 时，先确认这些前端是否提供同一业务能力及其技术栈。
- 不通过复制 `Web` 页面强行保持多个前端一致；共享 API 契约变化时，分别检查各调用端。

## 九、验证

- 默认检查 TypeScript 类型、导入路径、模板引用、权限值、API 方法和受影响页面逻辑。
- 可以执行不启动服务、不构建产物的只读检查。
- `pnpm dev`、`pnpm build`、部署和生成客户端命令需要用户在当前对话明确确认。
- 未运行页面联调时，只能报告静态检查结果。

