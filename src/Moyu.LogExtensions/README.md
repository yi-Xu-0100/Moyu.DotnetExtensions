# Moyu.LogExtension

在 .NET 8 和 .NET 9 中为 `ILogger` 添加普通日志与带调用位置的日志。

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

`Info` 保持原有输出。自 2.9.0 起，`TraceAt`、`DebugAt`、`InfoAt`、`WarnAt`、`ErrorAt` 和 `FatalAt` 都支持传入异常，正文示例：`[DeviceLog.cs:10][Connected] 设备已连接`。

[完整示例和事件编号](https://github.com/yi-Xu-0100/Moyu.DotnetExtensions/blob/main/docs/log-extensions.md) · [MIT](https://github.com/yi-Xu-0100/Moyu.DotnetExtensions/blob/main/LICENSE)
