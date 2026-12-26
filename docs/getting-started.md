# 快速入门

## 环境要求

- .NET 8.0 或更高版本
- .NET 9.0 亦可

## 安装

### 方式一：安装 All-in-one 聚合包

包含 JsonExtensions、LogExtensions、StructExtensions 三个模块：

```bash
dotnet add package Moyu.DotnetExtensions
```

### 方式二：按需安装独立包

```bash
dotnet add package Moyu.JsonExtensions
dotnet add package Moyu.LogExtension
dotnet add package Moyu.ModbusExtensions
dotnet add package Moyu.StructExtensions
```

## 基础使用

以下示例分别独立使用，假设项目已启用隐式 `using`。位置日志需要 2.9.0 或更高版本。

### JSON 序列化与反序列化

```csharp
using Moyu.JsonExtensions.STJ;

var device = new Device("PLC-01", 502);
var json = JsonHelper.ToJson(device);
var parsed = JsonHelper.FromJson<Device>(json);
var indented = JsonHelper.ToJson(device, JsonOptionType.IndentEncEnumStrFields);

public record Device(string Name, int Port);
```

### 日志记录

```csharp
using Microsoft.Extensions.Logging;
using Moyu.LogExtensions.LogHelpers;

public static class DeviceLog
{
    public static void Connected(ILogger logger)
    {
        logger.Info("设备已连接");
        logger.InfoAt("设备已连接");
    }

    public static void Failed(ILogger logger, Exception ex) =>
        logger.ErrorAt(ex, "连接失败");
}
```

### Modbus 通信

使用通用主机时可在启动前注册设备。示例中的 `CDAB` 仅作演示，请核对设备手册。

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moyu.ModbusExtensions;
using Moyu.ModbusExtensions.Services;

public static class DeviceRegistration
{
    public static void AddDevice(IServiceCollection services, string host)
    {
        services.AddSingleton<IHostedService>(sp => new ModbusService(
            sp.GetRequiredService<ILoggerFactory>(), host,
            port: 502, slaveAddress: 1, endian: ModbusEndian.CDAB));
    }
}
```

### 克隆集合

```csharp
using Moyu.StructExtensions;
using Moyu.StructExtensions.Interface;

var orders = new List<Order> { new() { Id = "001", Items = ["A", "B"] } };
var copy = orders.Clone();
copy[0].Items.Add("C");
Console.WriteLine(orders[0].Items.Count); // 2
Console.WriteLine(copy[0].Items.Count);   // 3

public sealed class Order : ICloneable<Order>
{
    public string Id { get; init; } = "";
    public List<string> Items { get; init; } = [];

    public Order Clone() => new() { Id = Id, Items = [.. Items] };
}
```

## 下一步

- [JSON 扩展详细说明](./json-extensions.md)
- [日志扩展详细说明](./log-extensions.md)
- [Modbus 扩展详细说明](./modbus-extensions.md)
- [结构体扩展详细说明](./struct-extensions.md)
