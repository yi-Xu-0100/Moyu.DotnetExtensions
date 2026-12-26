# Moyu.ModbusExtensions

> 莫语 .net 数据扩展集. 憋说话, 用就完了!

基于 NModbus 的 Modbus TCP 通信服务，内置连接池管理、并发控制和自动重试机制，可作为 .NET 通用主机的托管服务运行。

## 安装

```bash
dotnet add package Moyu.ModbusExtensions
```

## ModbusService — 核心服务

`ModbusService` 实现了 `IHostedService` + `IAsyncDisposable`，可作为 .NET 通用主机的托管服务注册。

### 构造函数参数

| 参数 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `loggerFactory` | `ILoggerFactory` | — | 日志工厂（必需） |
| `host` | `string` | — | Modbus 设备 IP 地址（必需） |
| `port` | `int` | `502` | Modbus TCP 端口 |
| `slaveAddress` | `byte` | `1` | 从站地址 |
| `endian` | `ModbusEndian` | `ABCD` | 字节序 |
| `maxConnections` | `int` | `5` | 连接池最大连接数 |
| `maxConcurrentRequests` | `int` | `10` | 最大并发请求数 |
| `connectTimeoutSeconds` | `int` | `5` | 连接超时（秒） |

### 注册为托管服务

以下代码供使用 .NET 通用主机的应用调用。主机提供日志服务，`host` 和字节序请按设备配置填写。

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

### 读写操作

`ModbusService` 位于 `Moyu.ModbusExtensions.Services`。主机启动服务之后，才能使用连接池。以下是单点方法；批量方法通常使用复数形式，如 `ReadHoldingRegistersAsync`。

| 类型 | 读取 | 写入 |
| --- | --- | --- |
| 线圈 | `ReadCoilAsync` | `WriteCoilAsync` |
| 离散输入 | `ReadInputAsync` | — |
| 输入寄存器 | `ReadInputRegisterAsync` | — |
| 保持寄存器（ushort） | `ReadHoldingRegisterAsync` | `WriteHoldingRegisterAsync` |
| 浮点数 | `ReadFloatHoldingRegisterAsync` | `WriteFloatHoldingRegisterAsync` |
| 双精度浮点数 | `ReadDoubleHoldingRegisterAsync` | `WriteDoubleHoldingRegisterAsync` |
| 信号 | `ReadSignalHoldingRegisterAsync` | `WriteSignalHoldingRegisterAsync` |

```csharp
using Moyu.ModbusExtensions.Services;

public static class DeviceReader
{
    public static Task<ushort> ReadAsync(ModbusService device, ushort address, CancellationToken ct) =>
        device.ReadHoldingRegisterAsync(address, maxRetries: 3, token: ct);
}
```

## ModbusEndian — 字节序

不同 Modbus 设备可能使用不同的字节序来存储多字节数据。`ModbusEndian` 枚举定义了 4 种常见字节序：

| 枚举值 | 说明 | 适用场景 |
|--------|------|---------|
| `ABCD` | 标准顺序（大端） | 默认，多数设备 |
| `BADC` | 字节交换 | 每对字节内部交换 |
| `CDAB` | 寄存器交换 | 字交换 |
| `DCBA` | 每 4 字节反转 | 寄存器 + 字节交换 |

`ModbusHelper.ReorderBytes(raw, endian)` 按两个 4 字节块处理 8 字节输入。传入 `ABCD` 时直接返回原数组；其他三种模式会访问下标 0 至 7，不要传入仅 4 字节的数据。

## 连接池机制

`ModbusService` 内部维护一个连接池，核心特性：

- **基于 `ConcurrentBag`** 实现，线程安全
- **最大连接数限制**：默认 5，通过 `maxConnections` 参数配置
- **空闲连接清理**：每 30 秒定时清理超过 1 分钟的空闲连接
- **健康检查**：获取连接时通过 `ReadCoilsAsync(slaveAddress, 0, 1)` 验证有效性
- **连接创建**：异步建立 TCP 连接，自动设置 TCP KeepAlive
  - Windows 平台：精确控制 KeepAlive 时间
  - Linux/macOS：仅开启 KeepAlive

## 前台请求与重试

- `ExecuteRequestAsync` 先等待并发许可（默认 5 秒，超时抛出 `TimeoutException`），再从连接池取连接。等待许可与建连不在请求重试循环内。
- `maxRetries` 默认为 3，表示最多尝试 3 次，包含首次。设为 1 或更小时直接执行一次。重试间隔默认 2 秒，可用 `reTryTimeSpan` 调整。
- 启用重试后，耗尽次数的无返回值请求抛出 `MaxRetryException`，有返回值请求抛出 `InvalidOperationException`。不要假定异常始终包含原始 `InnerException`。
- 写请求若超时，设备可能已经执行；非幂等操作应按设备协议决定是否允许重试。

## 轮询和停止

`CreatePollingGroup(groupId, interval)` 创建并启动轮询组；`AddPollingTask` 在组不存在时返回 `false`。`StopPollingLoopAsync()` 停止所有轮询组。主机在 `StopAsync` 中停止轮询并释放连接池。

## 依赖

`NModbus` 3.0.81、`Microsoft.Extensions.Hosting.Abstractions` 9.0.8 和 `Moyu.LogExtension`。
