// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Reflection;

namespace Admin.NET.Plugin.WorkFlow;

/// <summary>
/// 业务模块字段服务
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 40, Description = "业务模块字段管理")]
[Route("api/workflow")]
public class BusinessModuleFieldService : IDynamicApiController, ITransient
{
    private static readonly ConcurrentDictionary<string, Type?> EntityTypeCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, List<BusinessModuleFieldOutput>> FieldCache = new(StringComparer.OrdinalIgnoreCase);

    private readonly ILogger<BusinessModuleFieldService> _logger;
    private readonly WorkFlowOptions _workFlowOptions;

    public BusinessModuleFieldService(ILogger<BusinessModuleFieldService> logger, IOptions<WorkFlowOptions> workFlowOptions)
    {
        _logger = logger;
        _workFlowOptions = workFlowOptions.Value;
    }

    /// <summary>
    /// 获取业务模块字段定义列表
    /// </summary>
    /// <param name="businessModule">业务模块名称</param>
    /// <returns>字段定义列表</returns>
    [HttpGet("businessModule/{businessModule}/fields")]
    [DisplayName("获取业务模块字段定义")]
    public List<BusinessModuleFieldOutput> GetBusinessModuleFields(string businessModule)
    {
        if (string.IsNullOrWhiteSpace(businessModule))
            throw Oops.Bah("业务模块名称不能为空");

        businessModule = businessModule.Trim();

        try
        {
            var fields = FieldCache.GetOrAdd(businessModule, BuildBusinessModuleFields);
            return fields;
        }
        catch (AppFriendlyException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取业务模块字段定义失败 - BusinessModule: {BusinessModule}", businessModule);
            throw Oops.Oh($"获取业务模块字段定义失败：{ex.Message}");
        }
    }

    private List<BusinessModuleFieldOutput> BuildBusinessModuleFields(string businessModule)
    {
        // 根据业务模块名称查找实体类型
        // 实体类通常在 Plugins.NET.Application.Entity.Demo 命名空间下，类名与业务模块名称相同
        var entityType = FindEntityTypeByBusinessModule(businessModule);

        if (entityType == null)
            throw Oops.Bah($"未找到业务模块 '{businessModule}' 对应的实体类");

        // 获取标注了 WorkflowFieldAttribute 的属性
        var properties = entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<WorkflowFieldAttribute>() != null)
            .ToList();

        var fields = new List<BusinessModuleFieldOutput>();

        foreach (var prop in properties)
        {
            var attr = prop.GetCustomAttribute<WorkflowFieldAttribute>();
            if (attr == null || !attr.Enabled)
                continue;

            var propertyType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            var field = new BusinessModuleFieldOutput
            {
                Name = prop.Name,
                Label = attr.Label,
                Type = MapFieldType(attr.FieldType, propertyType)
            };

            // 如果是选择类型，尝试获取枚举选项
            if (attr.FieldType == WorkflowFieldTypeEnum.Select || propertyType.IsEnum)
            {
                field.Options = GetFieldOptions(propertyType);
            }

            fields.Add(field);
        }

        return fields;
    }

    /// <summary>
    /// 根据业务模块名称查找实体类型
    /// </summary>
    private Type? FindEntityTypeByBusinessModule(string businessModule)
    {
        if (string.IsNullOrWhiteSpace(businessModule))
            return null;

        return EntityTypeCache.GetOrAdd(businessModule.Trim(), ResolveEntityTypeByBusinessModule);
    }

    private Type? ResolveEntityTypeByBusinessModule(string businessModule)
    {
        // 从 Plugins.NET.Application/Configuration/Workflow.json -> WorkflowOptions 节点读取配置
        // var options = App.GetConfig<WorkflowOptions>("WorkflowOptions");
        var entityTypeName = businessModule;

        // 所有满足基础条件的实体类型
        var effectiveTypes = App.EffectiveTypes
            .Where(t => t.IsClass && !t.IsAbstract && typeof(Core.EntityBase).IsAssignableFrom(t))
            .ToList();

        // 1. 根据配置的程序集前缀和命名空间后缀构造候选命名空间
        var candidateNamespaces = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(_workFlowOptions.BusinessModuleAssemblyPrefix))
        {
            var assemblyPrefix = _workFlowOptions.BusinessModuleAssemblyPrefix!;
            var nsSuffix = _workFlowOptions.BusinessModuleEntityNamespaceSuffix ?? ".Entity.Demo";

            var nsFromAssemblies = effectiveTypes
                .Where(t =>
                    t.Assembly.GetName().Name != null &&
                    t.Assembly.GetName().Name.StartsWith(assemblyPrefix, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(t.Namespace) &&
                    t.Namespace.EndsWith(nsSuffix, StringComparison.Ordinal))
                .Select(t => t.Namespace!)
                .Distinct();

            foreach (var ns in nsFromAssemblies)
                candidateNamespaces.Add(ns);

            // 如果根据程序集前缀没有找到任何命名空间，则按“前缀+后缀”组合一个默认命名空间加入候选
            if (candidateNamespaces.Count == 0)
            {
                var combined = assemblyPrefix + nsSuffix;
                candidateNamespaces.Add(combined);
            }
        }

        // 2. 追加额外自定义命名空间
        if (_workFlowOptions.AdditionalEntityNamespaces != null)
        {
            foreach (var ns in _workFlowOptions.AdditionalEntityNamespaces.Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                candidateNamespaces.Add(ns);
            }
        }

        // 3. 兼容旧版本：如果没有任何配置命名空间，则退回到原来的默认命名空间
        if (candidateNamespaces.Count == 0)
        {
            candidateNamespaces.Add("Plugins.NET.Application.Entity.Demo");
        }

        // 4. 在候选命名空间中查找匹配的实体类型
        var entityType = effectiveTypes
            .FirstOrDefault(t =>
                !string.IsNullOrWhiteSpace(t.Namespace) &&
                candidateNamespaces.Contains(t.Namespace!) &&
                string.Equals(t.Name, entityTypeName, StringComparison.OrdinalIgnoreCase));

        return entityType;
    }

    /// <summary>
    /// 映射字段类型到前端可识别的类型字符串
    /// </summary>
    private string MapFieldType(WorkflowFieldTypeEnum fieldType, Type propertyType)
    {
        return fieldType switch
        {
            WorkflowFieldTypeEnum.String => "string",
            WorkflowFieldTypeEnum.Number => "number",
            WorkflowFieldTypeEnum.DateTime => "datetime",
            WorkflowFieldTypeEnum.Bool => "bool",
            WorkflowFieldTypeEnum.Select => propertyType.IsEnum ? "select" : "string",
            _ => "string"
        };
    }

    /// <summary>
    /// 获取字段选项（用于枚举类型）
    /// </summary>
    private List<FieldOption>? GetFieldOptions(Type propertyType)
    {
        propertyType = Nullable.GetUnderlyingType(propertyType) ?? propertyType;

        if (!propertyType.IsEnum)
            return null;

        var options = new List<FieldOption>();
        var enumValues = Enum.GetValues(propertyType);
        var enumNames = Enum.GetNames(propertyType);

        for (int i = 0; i < enumValues.Length; i++)
        {
            var enumValue = enumValues.GetValue(i);
            var enumName = enumNames[i];
            var enumField = propertyType.GetField(enumName);
            var descriptionAttr = enumField?.GetCustomAttribute<DescriptionAttribute>();

            options.Add(new FieldOption
            {
                Label = descriptionAttr?.Description ?? enumName,
                Value = Convert.ChangeType(enumValue, Enum.GetUnderlyingType(propertyType))
            });
        }

        return options;
    }
}