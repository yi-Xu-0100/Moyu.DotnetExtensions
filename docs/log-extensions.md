# Moyu.LogExtensions

安装包名是 `Moyu.LogExtension`（单数），扩展方法在 `Moyu.LogExtensions.LogHelpers`。无需把静态类注册到依赖注入容器。

```bash
dotnet add package Moyu.LogExtension
```

## 普通日志与位置日志

从 2.9.0 起，调用带 `At` 后缀的方法即可记录调用位置。已有调用保持原来的格式和签名。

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

假设两条消息分别位于 `DeviceLog.cs` 的第 9、10 行，不计日志提供程序添加的时间和级别，正文为：

```text
设备已连接
[DeviceLog.cs:10][Connected] 设备已连接
```

## 级别、异常与事件编号

| 级别 | 普通方法 | 位置方法 | 位置事件 ID |
| --- | --- | --- | ---: |
| Trace | `Trace` | `TraceAt` | 1000 |
| Debug | `Debug` | `DebugAt` | 1001 |
| Information | `Info` | `InfoAt` | 1002 |
| Warning | `Warn` | `WarnAt` | 1003 |
| Error | `Error` | `ErrorAt` | 1004 |
| Critical | `Fatal` | `FatalAt` | 1005 |

- 普通方法均支持 `(message)`，其中 `Warn`、`Error` 和 `Fatal` 还支持 `(ex, message)`。
- 六个位置方法均支持 `(message)` 和 `(ex, message)`，两个重载共用表中的事件编号。事件名与方法名一致。异常单独传给日志提供程序，不拼入正文。
- 位置方法按 `[{FileName}:{Line}][{Member}] {Message}` 记录四个结构化字段。`Message` 是正文，里面的花括号不会被再次解释成模板。

## 调用位置从哪里来

编译器提供成员名、文件路径和行号；写入日志前只取文件名。若外层还有自己的日志封装，应由封装方法捕获并转传 `member`、`file`、`line`，否则记录的是封装内部的位置。

位置方法先检查 `IsEnabled`，再提取文件名并调用 `[LoggerMessage]` 源生成的方法。调用表达式本身仍会执行；若消息构造昂贵，在调用前判断相应级别是否启用。
