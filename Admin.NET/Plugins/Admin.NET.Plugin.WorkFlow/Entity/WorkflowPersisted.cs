//// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
////
//// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
////
//// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

//namespace Admin.NET.Plugin.WorkFlow.Entity;

//using SqlSugar;
//using System;

//    /// <summary>
//    /// 事件表
//    /// </summary>
//    [SugarTable("")]
//    public class PersistedEvent
//{
//        [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "PersistenceId")]
//        public long PersistenceId { get; set; }

//        [SugarColumn(ColumnName = "EventId", Length = 200, IsNullable = false)]
//        public string EventId { get; set; }

//        [SugarColumn(ColumnName = "EventName", Length = 200, IsNullable = false)]
//        public string EventName { get; set; }

//        [SugarColumn(ColumnName = "EventKey", Length = 200, IsNullable = false)]
//        public string EventKey { get; set; }

//        [SugarColumn(ColumnName = "EventData", IsNullable = true, ColumnDataType = "longtext")]
//        public string EventData { get; set; }

//        [SugarColumn(ColumnName = "EventTime", IsNullable = false)]
//        public DateTime EventTime { get; set; }

//        [SugarColumn(ColumnName = "IsProcessed", IsNullable = false)]
//        public bool IsProcessed { get; set; }
//    }

//    /// <summary>
//    /// 执行错误表
//    /// </summary>
//    [SugarTable("")]
//    public class PersistedExecutionError
//{
//        [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "PersistenceId")]
//        public long PersistenceId { get; set; }

//        [SugarColumn(ColumnName = "WorkflowId", IsNullable = false)]
//        public long WorkflowId { get; set; }

//        [SugarColumn(ColumnName = "ExecutionPointerId", Length = 50, IsNullable = false)]
//        public string ExecutionPointerId { get; set; }

//        [SugarColumn(ColumnName = "ErrorTime", IsNullable = false)]
//        public DateTime ErrorTime { get; set; }

//        [SugarColumn(ColumnName = "Message", Length = 500, IsNullable = false)]
//        public string Message { get; set; }
//    }

//    /// <summary>
//    /// 执行指针表
//    /// </summary>
//    [SugarTable("")]
//    public class PersistedExecutionPointer
//{
//        [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "PersistenceId")]
//        public long PersistenceId { get; set; }

//        [SugarColumn(ColumnName = "WorkflowId", IsNullable = false)]
//        public long WorkflowId { get; set; }

//        [SugarColumn(ColumnName = "Id", Length = 50, IsNullable = false)]
//        public string Id { get; set; }

//        [SugarColumn(ColumnName = "StepId", IsNullable = false)]
//        public int StepId { get; set; }

//        [SugarColumn(ColumnName = "Active", IsNullable = false)]
//        public bool Active { get; set; }

//        [SugarColumn(ColumnName = "SleepUntil", IsNullable = true)]
//        public DateTime? SleepUntil { get; set; }

//        [SugarColumn(ColumnName = "PersistenceData", IsNullable = true, ColumnDataType = "longtext")]
//        public string PersistenceData { get; set; }

//        [SugarColumn(ColumnName = "StartTime", IsNullable = true)]
//        public DateTime? StartTime { get; set; }

//        [SugarColumn(ColumnName = "EndTime", IsNullable = true)]
//        public DateTime? EndTime { get; set; }

//        [SugarColumn(ColumnName = "EventName", Length = 100, IsNullable = true)]
//        public string EventName { get; set; }

//        [SugarColumn(ColumnName = "EventKey", Length = 100, IsNullable = true)]
//        public string EventKey { get; set; }

//        [SugarColumn(ColumnName = "EventPublished", IsNullable = false)]
//        public bool EventPublished { get; set; }

//        [SugarColumn(ColumnName = "EventData", IsNullable = true, ColumnDataType = "longtext")]
//        public string EventData { get; set; }

//        [SugarColumn(ColumnName = "StepName", Length = 100, IsNullable = true)]
//        public string StepName { get; set; }

//        [SugarColumn(ColumnName = "RetryCount", IsNullable = false)]
//        public int RetryCount { get; set; }

//        [SugarColumn(ColumnName = "Children", Length = 1000, IsNullable = true)]
//        public string Children { get; set; }

//        [SugarColumn(ColumnName = "ContextItem", IsNullable = true, ColumnDataType = "longtext")]
//        public string ContextItem { get; set; }

//        [SugarColumn(ColumnName = "PredecessorId", Length = 100, IsNullable = true)]
//        public string PredecessorId { get; set; }

//        [SugarColumn(ColumnName = "Outcome", IsNullable = true, ColumnDataType = "longtext")]
//        public string Outcome { get; set; }

//        [SugarColumn(ColumnName = "Status", IsNullable = false)]
//        public int Status { get; set; }

//        [SugarColumn(ColumnName = "Scope", IsNullable = true, ColumnDataType = "longtext")]
//        public string Scope { get; set; }
//    }

//    /// <summary>
//    /// 扩展属性表
//    /// </summary>
//    [SugarTable("")]
//    public class PersistedExtensionAttribute
//{
//        [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "PersistenceId")]
//        public long PersistenceId { get; set; }

//        [SugarColumn(ColumnName = "ExecutionPointerId", IsNullable = false)]
//        public long ExecutionPointerId { get; set; }

//        [SugarColumn(ColumnName = "AttributeKey", Length = 100, IsNullable = false)]
//        public string AttributeKey { get; set; }

//        [SugarColumn(ColumnName = "AttributeValue", IsNullable = true, ColumnDataType = "longtext")]
//        public string AttributeValue { get; set; }
//    }

//    /// <summary>
//    /// 订阅表
//    /// </summary>
//    [SugarTable("")]
//    public class PersistedSubscription
//{
//        [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "PersistenceId")]
//        public long PersistenceId { get; set; }

//        [SugarColumn(ColumnName = "SubscriptionId", Length = 200, IsNullable = false)]
//        public string SubscriptionId { get; set; }

//        [SugarColumn(ColumnName = "WorkflowId", Length = 200, IsNullable = false)]
//        public string WorkflowId { get; set; }

//        [SugarColumn(ColumnName = "StepId", IsNullable = false)]
//        public int StepId { get; set; }

//        [SugarColumn(ColumnName = "ExecutionPointerId", Length = 200, IsNullable = false)]
//        public string ExecutionPointerId { get; set; }

//        [SugarColumn(ColumnName = "EventName", Length = 200, IsNullable = false)]
//        public string EventName { get; set; }

//        [SugarColumn(ColumnName = "EventKey", Length = 200, IsNullable = false)]
//        public string EventKey { get; set; }

//        [SugarColumn(ColumnName = "SubscribeAsOf", IsNullable = false)]
//        public DateTime SubscribeAsOf { get; set; }

//        [SugarColumn(ColumnName = "SubscriptionData", IsNullable = true, ColumnDataType = "longtext")]
//        public string SubscriptionData { get; set; }

//        [SugarColumn(ColumnName = "ExternalToken", Length = 200, IsNullable = true)]
//        public string ExternalToken { get; set; }

//        [SugarColumn(ColumnName = "ExternalWorkerId", Length = 200, IsNullable = true)]
//        public string ExternalWorkerId { get; set; }

//        [SugarColumn(ColumnName = "ExternalTokenExpiry", IsNullable = true)]
//        public DateTime? ExternalTokenExpiry { get; set; }
//    }

//    /// <summary>
//    /// 工作流表
//    /// </summary>
//    [SugarTable("")]
//    public class PersistedWorkflow
//{
//        [SugarColumn(IsPrimaryKey = true, IsIdentity = true, ColumnName = "PersistenceId")]
//        public long PersistenceId { get; set; }

//        [SugarColumn(ColumnName = "InstanceId", Length = 200, IsNullable = false)]
//        public string InstanceId { get; set; }

//        [SugarColumn(ColumnName = "Version", IsNullable = false)]
//        public int Version { get; set; }

//        [SugarColumn(ColumnName = "WorkflowDefinitionId", Length = 200, IsNullable = false)]
//        public string WorkflowDefinitionId { get; set; }

//        [SugarColumn(ColumnName = "Reference", Length = 200, IsNullable = true)]
//        public string Reference { get; set; }

//        [SugarColumn(ColumnName = "Description", Length = 500, IsNullable = true)]
//        public string Description { get; set; }

//        [SugarColumn(ColumnName = "NextExecution", IsNullable = true)]
//        public long? NextExecution { get; set; }

//        [SugarColumn(ColumnName = "Data", IsNullable = true, ColumnDataType = "longtext")]
//        public string Data { get; set; }

//        [SugarColumn(ColumnName = "CreateTime", IsNullable = false)]
//        public DateTime CreateTime { get; set; }

//        [SugarColumn(ColumnName = "CompleteTime", IsNullable = true)]
//        public DateTime? CompleteTime { get; set; }

//        [SugarColumn(ColumnName = "Status", IsNullable = false)]
//        public int Status { get; set; }
//    }