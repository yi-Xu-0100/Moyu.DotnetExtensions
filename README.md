# Moyu.DotnetExtensions

> 莫语 .net 扩展集. 憋说话, 用就完了!

适用于 .NET 8 / 9 的 JSON、日志、集合与数值扩展。聚合包 `Moyu.DotnetExtensions` 包含这三个模块；Modbus TCP 通信需单独安装 `Moyu.ModbusExtensions`。

[快速入门](docs/getting-started.md) · [模块文档](docs/README.md) · [位置日志与事件编号](docs/log-extensions.md)

## 2.10.0

`Moyu.ModbusExtensions` 修复 PLC 无响应时请求阻塞、连接池耗尽后无法重连和停服时连接残留。默认单次收发超时各 2 秒，请求总超时 10 秒。**写入和自定义委托默认不再自动重试**；写入超时不代表设备未执行。详见 [Modbus 升级说明](docs/modbus-extensions.md#重试和升级注意事项)。

## 2.9.0

`ILogger` 新增 `TraceAt` 到 `FatalAt` 六级位置日志，每级均支持传入异常。普通日志调用方式和输出不变。详见[日志示例](docs/log-extensions.md)。

## License

This project is licensed under the [MIT License](./LICENSE).
