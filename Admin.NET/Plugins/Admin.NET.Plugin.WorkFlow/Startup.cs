// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WorkflowCore.Interface;
using WorkflowCore.Persistence.Oracle;

namespace Admin.NET.Plugin.WorkFlow;

[AppStartup(100)]
public class Startup : AppStartup
{
    private ILogger<Startup>? _logger;

    public void ConfigureServices(IServiceCollection services)
    {
        //// 注册 GoView 规范化处理提供器
        //services.AddUnifyProvider<WorkFlowResultProvider>("WorkFlow");

        // 初始化日志记录器
        _logger ??= App.GetService<ILogger<Startup>>();

        // 注册配置选项 - 使用 Configure 直接绑定配置
        services.Configure<WorkFlowOptions>(App.Configuration.GetSection("WorkFlow"));

        // 同时保留 AddConfigurableOptions 注册（用于其他依赖）
        services.AddConfigurableOptions<WorkFlowOptions>();

        // 配置 WorkflowCore - 复用框架的数据库连接配置
        DbConnectionConfig? dbConfig = null;
        try
        {
            // 从 Furion 框架的 DbConnectionOptions 获取默认库配置
            var dbOptions = App.GetOptions<DbConnectionOptions>();
            if (dbOptions?.ConnectionConfigs != null && dbOptions.ConnectionConfigs.Count > 0)
            {
                dbConfig = dbOptions.ConnectionConfigs
                    .FirstOrDefault(u => u.ConfigId?.ToString() == SqlSugarConst.MainConfigId)
                    ?? dbOptions.ConnectionConfigs[0];
            }
        }
        catch (Exception ex)
        {
            // 如果获取数据库配置失败，记录日志但不阻止服务注册
            _logger?.LogWarning(ex, "获取数据库配置失败");
        }

        // 注册 WorkflowCore 服务
        // 注意：WorkflowCore 需要数据库连接配置才能正常工作
        if (string.IsNullOrWhiteSpace(dbConfig?.ConnectionString))
        {
            _logger?.LogError("未找到数据库连接字符串，WorkflowCore 服务将无法启动。请确保在 Database.json 中正确配置了数据库连接字符串");
            // 不注册 WorkflowCore 服务，避免启动时出现空引用异常
        }
        else if (!IsSupportedWorkflowDbType(dbConfig.DbType))
        {
            _logger?.LogError("当前数据库类型 {DbType} 暂未配置 WorkflowCore 持久化 Provider，WorkflowCore 服务将无法启动。支持的数据库类型：{SupportedDbTypes}",
                dbConfig.DbType, SupportedWorkflowDbTypes);
        }
        else
        {
            services.AddWorkflow(options =>
            {
                try
                {
                    EnsureWorkflowCoreTables(dbConfig, _logger);

                    var providerName = dbConfig.DbType switch
                    {
                        SqlSugar.DbType.MySql or SqlSugar.DbType.MySqlConnector => ConfigureMySql(options, dbConfig.ConnectionString),
                        SqlSugar.DbType.SqlServer => ConfigureSqlServer(options, dbConfig.ConnectionString),
                        SqlSugar.DbType.PostgreSQL or SqlSugar.DbType.Dm or SqlSugar.DbType.Kdbndp or SqlSugar.DbType.GaussDB or SqlSugar.DbType.OpenGauss or SqlSugar.DbType.Vastbase => ConfigurePostgreSql(options, dbConfig.ConnectionString),
                        SqlSugar.DbType.Sqlite => ConfigureSqlite(options, dbConfig.ConnectionString),
                        SqlSugar.DbType.Oracle => ConfigureOracle(options, dbConfig.ConnectionString),
                        _ => throw new NotSupportedException($"WorkflowCore 暂不支持数据库类型：{dbConfig.DbType}")
                    };

                    // 注意：数据库持久化 Provider 会同时配置 WorkflowCore 的队列 Provider
                    _logger?.LogInformation("WorkflowCore {ProviderName} 持久化配置成功，ConfigId：{ConfigId}",
                        providerName, dbConfig.ConfigId);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "配置 WorkflowCore 数据库持久化失败，DbType：{DbType}", dbConfig.DbType);
                    throw; // 重新抛出异常，阻止服务注册
                }
            });

            // 注意：AddWorkflow 会自动将 IWorkflowHost 注册为 HostedService
            // 理论上不需要手动调用 Start()，但为了确保启动顺序，我们仍然手动启动

            _logger?.LogInformation("WorkflowCore 服务注册完成");
        }

        // 注册 WorkflowCore 事件订阅服务
        services.AddSingleton<WorkflowEventSubscriptionService>();

        // 注册 WorkflowCore 启动服务（用于在 WorkflowCore 启动后注册事件订阅）
        services.AddHostedService<WorkflowCoreStartupService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        // 初始化日志记录器
        _logger ??= app.ApplicationServices.GetService<ILogger<Startup>>();

        // 注意：AddWorkflow 会自动将 IWorkflowHost 注册为 HostedService
        // WorkflowCore 会在所有服务初始化完成后自动启动
        // 我们不再手动启动，避免在 Configure 阶段出现空引用异常
        _logger?.LogDebug("WorkflowCore 将作为 HostedService 自动启动");
    }

    private const string SupportedWorkflowDbTypes = "MySql、MySqlConnector、SqlServer、PostgreSQL、Sqlite、Oracle";

    private static bool IsSupportedWorkflowDbType(SqlSugar.DbType dbType)
    {
        return dbType is SqlSugar.DbType.MySql
            or SqlSugar.DbType.MySqlConnector
            or SqlSugar.DbType.SqlServer
            or SqlSugar.DbType.PostgreSQL
            or SqlSugar.DbType.Sqlite
            or SqlSugar.DbType.Oracle;
    }

    private static string ConfigureMySql(WorkflowCore.Models.WorkflowOptions options, string connectionString)
    {
        options.UseMySQL(connectionString, true, true);
        return "MySQL";
    }

    private static string ConfigureSqlServer(WorkflowCore.Models.WorkflowOptions options, string connectionString)
    {
        options.UseSqlServer(connectionString, true, true);
        return "SqlServer";
    }

    private static string ConfigurePostgreSql(WorkflowCore.Models.WorkflowOptions options, string connectionString)
    {
        options.UsePostgreSQL(connectionString, true, true);
        return "PostgreSQL";
    }

    private static string ConfigureSqlite(WorkflowCore.Models.WorkflowOptions options, string connectionString)
    {
        // 第二个参数为 true，启用 WorkflowCore 自动建表
        // SQLite 自增主键必须使用 INTEGER PRIMARY KEY AUTOINCREMENT
        options.UseSqlite(connectionString, true);
        return "Sqlite";
    }

    private static void EnsureWorkflowCoreTables(DbConnectionConfig dbConfig, ILogger? logger)
    {
        var scripts = dbConfig.DbType switch
        {
            SqlSugar.DbType.MySql or SqlSugar.DbType.MySqlConnector => WorkflowCoreMySqlCreateTableSql,
            SqlSugar.DbType.SqlServer => WorkflowCoreSqlServerCreateTableSql,
            SqlSugar.DbType.PostgreSQL => WorkflowCorePostgreSqlCreateTableSql,
            SqlSugar.DbType.Sqlite => WorkflowCoreSqliteCreateTableSql,
            SqlSugar.DbType.Oracle => WorkflowCoreOracleCreateTableSql,
            _ => []
        };

        if (scripts.Length == 0)
            return;

        using var db = new SqlSugarClient(new ConnectionConfig
        {
            DbType = dbConfig.DbType,
            ConnectionString = dbConfig.ConnectionString,
            IsAutoCloseConnection = true,
            InitKeyType = InitKeyType.Attribute
        });

        foreach (var sql in scripts)
        {
            try
            {
                db.Ado.ExecuteCommand(sql);
            }
            catch (Exception ex) when (dbConfig.DbType == SqlSugar.DbType.Oracle && IsOracleObjectAlreadyExists(ex))
            {
                logger?.LogDebug("WorkflowCore Oracle 引擎表已存在，跳过创建");
            }
        }

        logger?.LogInformation("WorkflowCore {DbType} 引擎表检查/创建完成", dbConfig.DbType);
    }

    private static bool IsOracleObjectAlreadyExists(Exception exception)
    {
        for (var current = exception; current != null; current = current.InnerException)
        {
            if (current.Message.Contains("ORA-00955", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static readonly string[] WorkflowCoreMySqlCreateTableSql =
    [
        """
        CREATE TABLE IF NOT EXISTS `Event`(
            `PersistenceId` BIGINT NOT NULL AUTO_INCREMENT,
            `EventId` varchar(200) NOT NULL,
            `EventName` varchar(200) NOT NULL,
            `EventKey` varchar(200) NOT NULL,
            `EventData` longtext NULL,
            `EventTime` datetime(6) NOT NULL,
            `IsProcessed` bit NOT NULL,
            PRIMARY KEY (`PersistenceId`)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
        """,
        """
        CREATE TABLE IF NOT EXISTS `ExecutionError`(
            `PersistenceId` BIGINT NOT NULL AUTO_INCREMENT,
            `WorkflowId` BIGINT NOT NULL,
            `ExecutionPointerId` varchar(50) NOT NULL,
            `ErrorTime` datetime(6) NOT NULL,
            `Message` varchar(500) NOT NULL,
            PRIMARY KEY (`PersistenceId`)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
        """,
        """
        CREATE TABLE IF NOT EXISTS `ExecutionPointer`(
            `PersistenceId` BIGINT NOT NULL AUTO_INCREMENT,
            `WorkflowId` BIGINT NOT NULL,
            `Id` varchar(50) NOT NULL,
            `StepId` int NOT NULL,
            `Active` bit NOT NULL,
            `SleepUntil` datetime(6) NULL,
            `PersistenceData` longtext NULL,
            `StartTime` datetime(6) NULL,
            `EndTime` datetime(6) NULL,
            `EventName` varchar(100) NULL,
            `EventKey` varchar(100) NULL,
            `EventPublished` bit NOT NULL,
            `EventData` longtext NULL,
            `StepName` varchar(100) NULL,
            `RetryCount` int NOT NULL,
            `Children` varchar(1000) NULL,
            `ContextItem` longtext NULL,
            `PredecessorId` varchar(100) NULL,
            `Outcome` longtext NULL,
            `Status` int NOT NULL,
            `Scope` longtext NULL,
            PRIMARY KEY (`PersistenceId`)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
        """,
        """
        CREATE TABLE IF NOT EXISTS `ExtensionAttribute`(
            `PersistenceId` BIGINT NOT NULL AUTO_INCREMENT,
            `ExecutionPointerId` BIGINT NOT NULL,
            `AttributeKey` varchar(100) NOT NULL,
            `AttributeValue` longtext NULL,
            PRIMARY KEY (`PersistenceId`)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
        """,
        """
        CREATE TABLE IF NOT EXISTS `Subscription`(
            `PersistenceId` BIGINT NOT NULL AUTO_INCREMENT,
            `SubscriptionId` varchar(200) NOT NULL,
            `WorkflowId` varchar(200) NOT NULL,
            `StepId` int NOT NULL,
            `ExecutionPointerId` varchar(200) NOT NULL,
            `EventName` varchar(200) NOT NULL,
            `EventKey` varchar(200) NOT NULL,
            `SubscribeAsOf` datetime(6) NOT NULL,
            `SubscriptionData` longtext NULL,
            `ExternalToken` varchar(200) NULL,
            `ExternalWorkerId` varchar(200) NULL,
            `ExternalTokenExpiry` datetime(6) NULL,
            PRIMARY KEY (`PersistenceId`)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
        """,
        """
        CREATE TABLE IF NOT EXISTS `Workflow`(
            `PersistenceId` BIGINT NOT NULL AUTO_INCREMENT,
            `InstanceId` varchar(200) NOT NULL,
            `Version` int NOT NULL,
            `WorkflowDefinitionId` varchar(200) NOT NULL,
            `Reference` varchar(200) NULL,
            `Description` varchar(500) NULL,
            `NextExecution` BIGINT NULL,
            `Data` longtext NULL,
            `CreateTime` datetime(6) NOT NULL,
            `CompleteTime` datetime(6) NULL,
            `Status` int NOT NULL,
            PRIMARY KEY (`PersistenceId`)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
        """
    ];

    private static readonly string[] WorkflowCoreSqlServerCreateTableSql =
    [
        """
        IF SCHEMA_ID(N'wfc') IS NULL
        EXEC(N'CREATE SCHEMA [wfc]')
        """,
        """
        IF OBJECT_ID(N'[wfc].[Event]', N'U') IS NULL
        CREATE TABLE [wfc].[Event](
            [PersistenceId] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_wfc_Event] PRIMARY KEY,
            [EventId] nvarchar(200) NOT NULL,
            [EventName] nvarchar(200) NOT NULL,
            [EventKey] nvarchar(200) NOT NULL,
            [EventData] nvarchar(max) NULL,
            [EventTime] datetime2 NOT NULL,
            [IsProcessed] bit NOT NULL
        )
        """,
        """
        IF OBJECT_ID(N'[wfc].[ExecutionError]', N'U') IS NULL
        CREATE TABLE [wfc].[ExecutionError](
            [PersistenceId] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_wfc_ExecutionError] PRIMARY KEY,
            [WorkflowId] bigint NOT NULL,
            [ExecutionPointerId] nvarchar(50) NOT NULL,
            [ErrorTime] datetime2 NOT NULL,
            [Message] nvarchar(500) NOT NULL
        )
        """,
        """
        IF OBJECT_ID(N'[wfc].[ExecutionPointer]', N'U') IS NULL
        CREATE TABLE [wfc].[ExecutionPointer](
            [PersistenceId] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_wfc_ExecutionPointer] PRIMARY KEY,
            [WorkflowId] bigint NOT NULL,
            [Id] nvarchar(50) NOT NULL,
            [StepId] int NOT NULL,
            [Active] bit NOT NULL,
            [SleepUntil] datetime2 NULL,
            [PersistenceData] nvarchar(max) NULL,
            [StartTime] datetime2 NULL,
            [EndTime] datetime2 NULL,
            [EventName] nvarchar(100) NULL,
            [EventKey] nvarchar(100) NULL,
            [EventPublished] bit NOT NULL,
            [EventData] nvarchar(max) NULL,
            [StepName] nvarchar(100) NULL,
            [RetryCount] int NOT NULL,
            [Children] nvarchar(1000) NULL,
            [ContextItem] nvarchar(max) NULL,
            [PredecessorId] nvarchar(100) NULL,
            [Outcome] nvarchar(max) NULL,
            [Status] int NOT NULL,
            [Scope] nvarchar(max) NULL
        )
        """,
        """
        IF OBJECT_ID(N'[wfc].[ExtensionAttribute]', N'U') IS NULL
        CREATE TABLE [wfc].[ExtensionAttribute](
            [PersistenceId] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_wfc_ExtensionAttribute] PRIMARY KEY,
            [ExecutionPointerId] bigint NOT NULL,
            [AttributeKey] nvarchar(100) NOT NULL,
            [AttributeValue] nvarchar(max) NULL
        )
        """,
        """
        IF OBJECT_ID(N'[wfc].[Subscription]', N'U') IS NULL
        CREATE TABLE [wfc].[Subscription](
            [PersistenceId] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_wfc_Subscription] PRIMARY KEY,
            [SubscriptionId] nvarchar(200) NOT NULL,
            [WorkflowId] nvarchar(200) NOT NULL,
            [StepId] int NOT NULL,
            [ExecutionPointerId] nvarchar(200) NOT NULL,
            [EventName] nvarchar(200) NOT NULL,
            [EventKey] nvarchar(200) NOT NULL,
            [SubscribeAsOf] datetime2 NOT NULL,
            [SubscriptionData] nvarchar(max) NULL,
            [ExternalToken] nvarchar(200) NULL,
            [ExternalWorkerId] nvarchar(200) NULL,
            [ExternalTokenExpiry] datetime2 NULL
        )
        """,
        """
        IF OBJECT_ID(N'[wfc].[Workflow]', N'U') IS NULL
        CREATE TABLE [wfc].[Workflow](
            [PersistenceId] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_wfc_Workflow] PRIMARY KEY,
            [InstanceId] nvarchar(200) NOT NULL,
            [Version] int NOT NULL,
            [WorkflowDefinitionId] nvarchar(200) NOT NULL,
            [Reference] nvarchar(200) NULL,
            [Description] nvarchar(500) NULL,
            [NextExecution] bigint NULL,
            [Data] nvarchar(max) NULL,
            [CreateTime] datetime2 NOT NULL,
            [CompleteTime] datetime2 NULL,
            [Status] int NOT NULL
        )
        """
    ];

    private static readonly string[] WorkflowCorePostgreSqlCreateTableSql =
    [
        """
        CREATE SCHEMA IF NOT EXISTS wfc
        """,
        """
        CREATE TABLE IF NOT EXISTS wfc."Event"(
            "PersistenceId" BIGSERIAL PRIMARY KEY,
            "EventId" varchar(200) NOT NULL,
            "EventName" varchar(200) NOT NULL,
            "EventKey" varchar(200) NOT NULL,
            "EventData" text NULL,
            "EventTime" timestamp with time zone NOT NULL,
            "IsProcessed" boolean NOT NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS wfc."ExecutionError"(
            "PersistenceId" BIGSERIAL PRIMARY KEY,
            "WorkflowId" bigint NOT NULL,
            "ExecutionPointerId" varchar(50) NOT NULL,
            "ErrorTime" timestamp with time zone NOT NULL,
            "Message" varchar(500) NOT NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS wfc."ExecutionPointer"(
            "PersistenceId" BIGSERIAL PRIMARY KEY,
            "WorkflowId" bigint NOT NULL,
            "Id" varchar(50) NOT NULL,
            "StepId" integer NOT NULL,
            "Active" boolean NOT NULL,
            "SleepUntil" timestamp with time zone NULL,
            "PersistenceData" text NULL,
            "StartTime" timestamp with time zone NULL,
            "EndTime" timestamp with time zone NULL,
            "EventName" varchar(100) NULL,
            "EventKey" varchar(100) NULL,
            "EventPublished" boolean NOT NULL,
            "EventData" text NULL,
            "StepName" varchar(100) NULL,
            "RetryCount" integer NOT NULL,
            "Children" varchar(1000) NULL,
            "ContextItem" text NULL,
            "PredecessorId" varchar(100) NULL,
            "Outcome" text NULL,
            "Status" integer NOT NULL,
            "Scope" text NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS wfc."ExtensionAttribute"(
            "PersistenceId" BIGSERIAL PRIMARY KEY,
            "ExecutionPointerId" bigint NOT NULL,
            "AttributeKey" varchar(100) NOT NULL,
            "AttributeValue" text NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS wfc."Subscription"(
            "PersistenceId" BIGSERIAL PRIMARY KEY,
            "SubscriptionId" varchar(200) NOT NULL,
            "WorkflowId" varchar(200) NOT NULL,
            "StepId" integer NOT NULL,
            "ExecutionPointerId" varchar(200) NOT NULL,
            "EventName" varchar(200) NOT NULL,
            "EventKey" varchar(200) NOT NULL,
            "SubscribeAsOf" timestamp with time zone NOT NULL,
            "SubscriptionData" text NULL,
            "ExternalToken" varchar(200) NULL,
            "ExternalWorkerId" varchar(200) NULL,
            "ExternalTokenExpiry" timestamp with time zone NULL
        )
        """,
        """
        CREATE TABLE IF NOT EXISTS wfc."Workflow"(
            "PersistenceId" BIGSERIAL PRIMARY KEY,
            "InstanceId" varchar(200) NOT NULL,
            "Version" integer NOT NULL,
            "WorkflowDefinitionId" varchar(200) NOT NULL,
            "Reference" varchar(200) NULL,
            "Description" varchar(500) NULL,
            "NextExecution" bigint NULL,
            "Data" text NULL,
            "CreateTime" timestamp with time zone NOT NULL,
            "CompleteTime" timestamp with time zone NULL,
            "Status" integer NOT NULL
        )
        """
    ];

    private static readonly string[] WorkflowCoreOracleCreateTableSql =
    [
        """
        CREATE TABLE "Event"(
            "PersistenceId" NUMBER(19) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
            "EventId" NVARCHAR2(200) NOT NULL,
            "EventName" NVARCHAR2(200) NOT NULL,
            "EventKey" NVARCHAR2(200) NOT NULL,
            "EventData" NCLOB NULL,
            "EventTime" TIMESTAMP(7) NOT NULL,
            "IsProcessed" NUMBER(1) NOT NULL,
            CONSTRAINT "PK_Event" PRIMARY KEY ("PersistenceId")
        )
        """,
        """
        CREATE TABLE "ExecutionError"(
            "PersistenceId" NUMBER(19) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
            "WorkflowId" NUMBER(19) NOT NULL,
            "ExecutionPointerId" NVARCHAR2(50) NOT NULL,
            "ErrorTime" TIMESTAMP(7) NOT NULL,
            "Message" NVARCHAR2(500) NOT NULL,
            CONSTRAINT "PK_ExecutionError" PRIMARY KEY ("PersistenceId")
        )
        """,
        """
        CREATE TABLE "ExecutionPointer"(
            "PersistenceId" NUMBER(19) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
            "WorkflowId" NUMBER(19) NOT NULL,
            "Id" NVARCHAR2(50) NOT NULL,
            "StepId" NUMBER(10) NOT NULL,
            "Active" NUMBER(1) NOT NULL,
            "SleepUntil" TIMESTAMP(7) NULL,
            "PersistenceData" NCLOB NULL,
            "StartTime" TIMESTAMP(7) NULL,
            "EndTime" TIMESTAMP(7) NULL,
            "EventName" NVARCHAR2(100) NULL,
            "EventKey" NVARCHAR2(100) NULL,
            "EventPublished" NUMBER(1) NOT NULL,
            "EventData" NCLOB NULL,
            "StepName" NVARCHAR2(100) NULL,
            "RetryCount" NUMBER(10) NOT NULL,
            "Children" NVARCHAR2(1000) NULL,
            "ContextItem" NCLOB NULL,
            "PredecessorId" NVARCHAR2(100) NULL,
            "Outcome" NCLOB NULL,
            "Status" NUMBER(10) NOT NULL,
            "Scope" NCLOB NULL,
            CONSTRAINT "PK_ExecutionPointer" PRIMARY KEY ("PersistenceId")
        )
        """,
        """
        CREATE TABLE "ExtensionAttribute"(
            "PersistenceId" NUMBER(19) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
            "ExecutionPointerId" NUMBER(19) NOT NULL,
            "AttributeKey" NVARCHAR2(100) NOT NULL,
            "AttributeValue" NCLOB NULL,
            CONSTRAINT "PK_ExtensionAttribute" PRIMARY KEY ("PersistenceId")
        )
        """,
        """
        CREATE TABLE "Subscription"(
            "PersistenceId" NUMBER(19) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
            "SubscriptionId" NVARCHAR2(200) NOT NULL,
            "WorkflowId" NVARCHAR2(200) NOT NULL,
            "StepId" NUMBER(10) NOT NULL,
            "ExecutionPointerId" NVARCHAR2(200) NOT NULL,
            "EventName" NVARCHAR2(200) NOT NULL,
            "EventKey" NVARCHAR2(200) NOT NULL,
            "SubscribeAsOf" TIMESTAMP(7) NOT NULL,
            "SubscriptionData" NCLOB NULL,
            "ExternalToken" NVARCHAR2(200) NULL,
            "ExternalWorkerId" NVARCHAR2(200) NULL,
            "ExternalTokenExpiry" TIMESTAMP(7) NULL,
            CONSTRAINT "PK_Subscription" PRIMARY KEY ("PersistenceId")
        )
        """,
        """
        CREATE TABLE "Workflow"(
            "PersistenceId" NUMBER(19) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
            "InstanceId" NVARCHAR2(200) NOT NULL,
            "Version" NUMBER(10) NOT NULL,
            "WorkflowDefinitionId" NVARCHAR2(200) NOT NULL,
            "Reference" NVARCHAR2(200) NULL,
            "Description" NVARCHAR2(500) NULL,
            "NextExecution" NUMBER(19) NULL,
            "Data" NCLOB NULL,
            "CreateTime" TIMESTAMP(7) NOT NULL,
            "CompleteTime" TIMESTAMP(7) NULL,
            "Status" NUMBER(10) NOT NULL,
            CONSTRAINT "PK_Workflow" PRIMARY KEY ("PersistenceId")
        )
        """
    ];

    private static readonly string[] WorkflowCoreSqliteCreateTableSql =
    [
        """
        CREATE TABLE IF NOT EXISTS "Event"(
        "PersistenceId" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
        "EventId" varchar(200) NOT NULL,
        "EventName" varchar(200) NOT NULL,
        "EventKey" varchar(200) NOT NULL,
        "EventData" text NULL,
        "EventTime" datetime NOT NULL,
        "IsProcessed" bit NOT NULL)
        """,
        """
        CREATE TABLE IF NOT EXISTS "ExecutionError"(
        "PersistenceId" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
        "WorkflowId" bigint NOT NULL,
        "ExecutionPointerId" varchar(50) NOT NULL,
        "ErrorTime" datetime NOT NULL,
        "Message" varchar(500) NOT NULL)
        """,
        """
        CREATE TABLE IF NOT EXISTS "ExecutionPointer"(
        "PersistenceId" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
        "WorkflowId" bigint NOT NULL,
        "Id" varchar(50) NOT NULL,
        "StepId" integer NOT NULL,
        "Active" bit NOT NULL,
        "SleepUntil" datetime NULL,
        "PersistenceData" text NULL,
        "StartTime" datetime NULL,
        "EndTime" datetime NULL,
        "EventName" varchar(100) NULL,
        "EventKey" varchar(100) NULL,
        "EventPublished" bit NOT NULL,
        "EventData" text NULL,
        "StepName" varchar(100) NULL,
        "RetryCount" integer NOT NULL,
        "Children" varchar(1000) NULL,
        "ContextItem" text NULL,
        "PredecessorId" varchar(100) NULL,
        "Outcome" text NULL,
        "Status" integer NOT NULL,
        "Scope" text NULL)
        """,
        """
        CREATE TABLE IF NOT EXISTS "ExtensionAttribute"(
        "PersistenceId" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
        "ExecutionPointerId" bigint NOT NULL,
        "AttributeKey" varchar(100) NOT NULL,
        "AttributeValue" text NULL)
        """,
        """
        CREATE TABLE IF NOT EXISTS "Subscription"(
        "PersistenceId" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
        "SubscriptionId" varchar(200) NOT NULL,
        "WorkflowId" varchar(200) NOT NULL,
        "StepId" integer NOT NULL,
        "ExecutionPointerId" varchar(200) NOT NULL,
        "EventName" varchar(200) NOT NULL,
        "EventKey" varchar(200) NOT NULL,
        "SubscribeAsOf" datetime NOT NULL,
        "SubscriptionData" text NULL,
        "ExternalToken" varchar(200) NULL,
        "ExternalWorkerId" varchar(200) NULL,
        "ExternalTokenExpiry" datetime NULL)
        """,
        """
        CREATE TABLE IF NOT EXISTS "Workflow"(
        "PersistenceId" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
        "InstanceId" varchar(200) NOT NULL,
        "Version" integer NOT NULL,
        "WorkflowDefinitionId" varchar(200) NOT NULL,
        "Reference" varchar(200) NULL,
        "Description" varchar(500) NULL,
        "NextExecution" bigint NULL,
        "Data" text NULL,
        "CreateTime" datetime NOT NULL,
        "CompleteTime" datetime NULL,
        "Status" integer NOT NULL)
        """
    ];

    private static string ConfigureOracle(WorkflowCore.Models.WorkflowOptions options, string connectionString)
    {
        options.UseOracle(connectionString, true, true);
        return "Oracle";
    }

    /// <summary>
    /// WorkflowCore 启动服务
    /// 用于在 WorkflowCore 启动后注册事件订阅
    /// </summary>
    private class WorkflowCoreStartupService : IHostedService
    {
        private readonly IWorkflowHost? _workflowHost;
        private readonly WorkflowEventSubscriptionService? _eventSubscriptionService;
        private readonly ILogger<WorkflowCoreStartupService>? _logger;

        public WorkflowCoreStartupService(
            IServiceProvider serviceProvider,
            ILogger<WorkflowCoreStartupService>? logger = null)
        {
            _workflowHost = serviceProvider.GetService<IWorkflowHost>();
            _eventSubscriptionService = serviceProvider.GetService<WorkflowEventSubscriptionService>();
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            // 在后台异步处理事件订阅，不阻塞应用启动
            // 这样应用可以立即启动，事件订阅在后台完成，不影响开发调试效率
            _ = Task.Run(async () =>
            {
                try
                {
                    if (_workflowHost != null)
                    {
                        // 检查 WorkflowHost 是否已启动
                        var hostType = _workflowHost.GetType();
                        var isStartedProperty = hostType.GetProperty("IsStarted",
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

                        bool isStarted = false;
                        if (isStartedProperty != null)
                        {
                            isStarted = (bool)(isStartedProperty.GetValue(_workflowHost) ?? false);
                        }

                        if (!isStarted)
                        {
                            // 后台等待 WorkflowCore 启动，最多等待 10 秒
                            // 每次检查间隔 200ms，不阻塞应用启动
                            for (int i = 0; i < 50; i++)
                            {
                                await Task.Delay(200, cancellationToken);
                                if (isStartedProperty != null)
                                {
                                    isStarted = (bool)(isStartedProperty.GetValue(_workflowHost) ?? false);
                                    if (isStarted)
                                    {
                                        _logger?.LogInformation("WorkflowCore 主机已启动");
                                        break;
                                    }
                                }
                            }

                            if (!isStarted)
                            {
                                _logger?.LogInformation("WorkflowCore 主机启动状态检测超时，但将继续尝试注册事件订阅");
                            }
                        }
                        else
                        {
                            _logger?.LogInformation("WorkflowCore 主机已启动");
                        }

                        // 注册事件订阅
                        if (_eventSubscriptionService != null)
                        {
                            try
                            {
                                _eventSubscriptionService.Subscribe();
                                _logger?.LogInformation("WorkflowCore 事件订阅注册成功");
                            }
                            catch (Exception ex)
                            {
                                _logger?.LogError(ex, "注册 WorkflowCore 事件订阅失败");
                            }
                        }
                    }
                    else
                    {
                        _logger?.LogWarning("WorkflowCore 服务未注册，跳过事件订阅");
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "WorkflowCore 启动服务异常");
                }
            }, cancellationToken);

            // 立即返回，不阻塞应用启动
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    // 清理孤立数据功能已禁用，避免启动时性能影响
    // 如需清理，可手动执行 SQL 或创建定时任务
}