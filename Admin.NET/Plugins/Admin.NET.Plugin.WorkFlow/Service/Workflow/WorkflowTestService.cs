// Admin.NET 项目的版权、商标、专利和其他相关权利均受相应法律法规的保护。使用本项目应遵守相关法律法规和许可证的要求。
//
// 本项目主要遵循 MIT 许可证和 Apache 许可证（版本 2.0）进行分发和使用。许可证位于源代码树根目录中的 LICENSE-MIT 和 LICENSE-APACHE 文件。
//
// 不得利用本项目从事危害国家安全、扰乱社会秩序、侵犯他人合法权益等法律法规禁止的活动！任何基于本项目二次开发而产生的一切法律纠纷和责任，我们不承担任何责任！

using Microsoft.Extensions.Logging;

namespace Admin.NET.Plugin.WorkFlow;

#if DEBUG
/// <summary>
/// 工作流测试服务（用于测试任务节点）
/// </summary>
[ApiDescriptionSettings(WorkFlowConst.GroupName, Order = 999, Description = "工作流测试接口")]
[Route("api/workflow/test")]
public class WorkflowTestService : IDynamicApiController, ITransient
{
    private readonly ILogger<WorkflowTestService> _logger;

    public WorkflowTestService()
    {
        _logger = App.GetService<ILogger<WorkflowTestService>>();
    }

    /// <summary>
    /// 测试任务节点1
    /// </summary>
    [HttpPost("task1")]
    [AllowAnonymous]
    public Task<object> Task1([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点1被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点1被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点1执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点2
    /// </summary>
    [HttpPost("task2")]
    [AllowAnonymous]
    public Task<object> Task2([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点2被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点2被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点2执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点3
    /// </summary>
    [HttpPost("task3")]
    [AllowAnonymous]
    public Task<object> Task3([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点3被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点3被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点3执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点4
    /// </summary>
    [HttpPost("task4")]
    [AllowAnonymous]
    public Task<object> Task4([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点4被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点4被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点4执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点5
    /// </summary>
    [HttpPost("task5")]
    [AllowAnonymous]
    public Task<object> Task5([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点5被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点5被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点5执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点6
    /// </summary>
    [HttpPost("task6")]
    [AllowAnonymous]
    public Task<object> Task6([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点6被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点6被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点6执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点7
    /// </summary>
    [HttpPost("task7")]
    [AllowAnonymous]
    public Task<object> Task7([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点7被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点7被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点7执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点8
    /// </summary>
    [HttpPost("task8")]
    [AllowAnonymous]
    public Task<object> Task8([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点8被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点8被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点8执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点9
    /// </summary>
    [HttpPost("task9")]
    [AllowAnonymous]
    public Task<object> Task9([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点9被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点9被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点9执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试任务节点10
    /// </summary>
    [HttpPost("task10")]
    [AllowAnonymous]
    public Task<object> Task10([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 任务节点10被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 任务节点10被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "任务节点10执行成功", timestamp = DateTime.Now });
    }

    /// <summary>
    /// 测试失败任务节点（用于测试异常场景）
    /// </summary>
    [HttpPost("fail")]
    [AllowAnonymous]
    public Task<object> Fail([FromBody] object? data = null)
    {
        _logger?.LogWarning("[工作流测试] 失败任务节点被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 失败任务节点被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        // 模拟失败，返回错误
        throw new Exception("模拟任务节点执行失败");
    }

    /// <summary>
    /// 测试通知接口
    /// </summary>
    [HttpPost("notify")]
    [AllowAnonymous]
    public Task<object> Notify([FromBody] object? data = null)
    {
        _logger?.LogInformation("[工作流测试] 通知接口被执行 - 时间: {Time}, 数据: {Data}",
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null");

        Console.WriteLine($"[工作流测试] ========== 通知接口被执行 ==========");
        Console.WriteLine($"[工作流测试] 时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"[工作流测试] 数据: {(data != null ? System.Text.Json.JsonSerializer.Serialize(data) : "null")}");
        Console.WriteLine($"[工作流测试] ======================================");

        return Task.FromResult<object>(new { success = true, message = "通知发送成功", timestamp = DateTime.Now });
    }
}
#endif

