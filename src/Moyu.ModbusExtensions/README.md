# Moyu.ModbusExtensions

> 莫语 .net 数据扩展集. 憋说话, 用就完了!

Elegant Modbus extension methods for .NET 8+.

## 升级注意事项

- `ModbusService` 原有调用方式保留。默认 TCP 读写各 2 秒，单请求总预算 10 秒；`waitTimeout` 只限制等待前台并发许可。
- 默认仅内置读取自动重试。写入、`ExecuteRequestAsync` 和轮询委托即使传入 `maxRetries` / `retries` 也不自动重发。超时不代表写入未执行。
- 慢设备可使用 `ModbusServiceOptions` 调整超时。仅在确认操作可安全重复时才启用 `EnableWriteRetries`。
- [配置、重试与停止语义](https://github.com/yi-Xu-0100/Moyu.DotnetExtensions/blob/main/docs/modbus-extensions.md)

## License

This project is licensed under the [MIT License](../LICENSE).
