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

## 连接池与超时

原构造函数仍然可用。只有需要调整默认值时才使用 `ModbusServiceOptions`；例如：

```csharp
var service = new ModbusService(loggerFactory, host, new ModbusServiceOptions
{
    ReadTimeout = TimeSpan.FromSeconds(3),
    RequestTimeout = TimeSpan.FromSeconds(12),
    EnableWriteRetries = false,
});
```

| 参数 | 默认值 | 适用范围 |
| --- | ---: | --- |
| `ConnectTimeout` | 5 秒 | 每次 TCP 建连，同时响应调用方取消 |
| `ReadTimeout` / `WriteTimeout` | 各 2 秒 | 底层单次接收 / 发送，等待写入应答也受读取超时约束 |
| `AcquireTimeout` | 5 秒 | 每次等待连接池额度 |
| `RequestTimeout` | 10 秒 | 单个请求总预算，包括前台排队、获取连接、建连、通信及重试间隔 |
| `ShutdownTimeout` | 3 秒 | 等待服务或轮询组停止 |

以上超时范围为 1 至 `Int32.MaxValue` 毫秒。原有 `waitTimeout` 仍只控制前台并发许可，默认 5 秒。慢设备应结合实测调整单次及总超时，否则可能提前失败。

前台和轮询共享连接额度。复用前被动检查断开或残留数据，不再主动读取 0 号线圈。TCP KeepAlive 不代替响应超时。每 30 秒清理空闲超过 1 分钟的连接。失败或取消的连接直接丢弃，重试重新租借。

## 重试和升级注意事项

- **默认禁止写入重试。** 即使旧调用程序已编译传入 `maxRetries: 3`，写入也只尝试一次。NModbus 自带重试（包括设备忙 06）已关闭。超时、断开、取消不能证明设备没有执行；先核对设备状态，不要盲目补发。
- 内置 `Read*Async` 在网络异常、超时或设备忙时可以重试。`maxRetries` 是包含首次的尝试上限，默认 3，设为 1 或更小只尝试一次。间隔 `reTryTimeSpan` 默认 2 秒。取消、总预算耗尽或非通信异常不重试。
- 无法判断自定义委托是否写设备，两个 `ExecuteRequestAsync` 重载和轮询委托均按可能写入处理。只有确认整个服务实例的相关操作均可安全重复，才设置 `EnableWriteRetries = true`，再用每次调用的 `maxRetries` 或轮询组的 `retries` 限制次数。开关不会阻止业务主动再次调用或下一轮定时执行。
- 单次尝试失败保留原异常（例如 `IOException`）；多次通信失败抛出 `MaxRetryException`，保留失败次数和内部异常。请求总预算耗尽或等待前台许可超时抛出 `TimeoutException`；调用方或服务取消抛出 `OperationCanceledException`。轮询业务应处理通信故障，避免未捕获异常让整个循环退出。

## 轮询和停止

`CreatePollingGroup(groupId, interval)` 创建并启动轮询组；`AddPollingTask` 在组不存在时返回 `false`。可使用 `(master, ct) => ...` 重载，将令牌传给其他异步工作。不要保存或跨任务共享 `master`，不要自行更改其重试配置。每项轮询任务独立租借连接，并独立计算总预算。

`StopPollingLoopAsync()` 只停止当前轮询组。`StopAsync` / `DisposeAsync` 共享关闭流程：拒绝新请求，取消排队和在途操作，中断连接，等待任务并清理资源。停止后请新建服务实例。宿主停止令牌取消仅中断本次等待，内部清理继续。库不能强制结束不响应取消的业务委托；此时会关闭套接字、隔离旧连接，待委托返回后释放其 Master。

## 依赖

`NModbus` 3.0.81、`Microsoft.Extensions.Hosting.Abstractions` 9.0.8 和 `Moyu.LogExtension`。
