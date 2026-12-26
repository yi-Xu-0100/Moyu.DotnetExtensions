# Moyu.DotnetExtensions 文档

> 莫语 .net 扩展集. 憋说话, 用就完了!

Moyu.DotnetExtensions 是一组面向 .NET 8+ 的优雅扩展方法库，提供 JSON 序列化、高性能日志、Modbus 通信和结构体工具等常用功能的简洁封装。

## 模块一览

| 模块 | NuGet 包 | 说明 |
|------|---------|------|
| [Moyu.JsonExtensions](./json-extensions.md) | `Moyu.JsonExtensions` | 基于 System.Text.Json 的序列化/反序列化封装，预设多种常用选项 |
| [Moyu.LogExtensions](./log-extensions.md) | `Moyu.LogExtension` | 普通日志与带文件名、行号、成员名的位置日志（2.9.0 新增） |
| [Moyu.ModbusExtensions](./modbus-extensions.md) | `Moyu.ModbusExtensions` | Modbus TCP 通信服务，内置连接池与重试机制 |
| [Moyu.StructExtensions](./struct-extensions.md) | `Moyu.StructExtensions` | 集合克隆与浮点数比较 |

## 快速开始

请参阅 [快速入门指南](./getting-started.md) 了解安装与基础用法。

## 许可证

本项目基于 [MIT License](../LICENSE) 开源。
