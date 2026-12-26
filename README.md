# Moyu.DotnetExtensions

> 莫语 .net 扩展集. 憋说话, 用就完了!

适用于 .NET 8 / 9 的 JSON、日志、集合与数值扩展。聚合包 `Moyu.DotnetExtensions` 包含这三个模块；Modbus TCP 通信需单独安装 `Moyu.ModbusExtensions`。

[快速入门](docs/getting-started.md) · [模块文档](docs/README.md) · [位置日志与事件编号](docs/log-extensions.md)

## 2.9.0

`ILogger` 新增 `TraceAt` 到 `FatalAt` 六级位置日志，每级均支持传入异常。普通日志调用方式和输出不变。详见[日志示例](docs/log-extensions.md)。

## License

This project is licensed under the [MIT License](./LICENSE).
