// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

namespace Moyu.ModbusExtensions.Services;

/// <summary>Modbus TCP 通信参数。超时为正值，写入和未知委托默认只执行一次。</summary>
public sealed class ModbusServiceOptions
{
    /// <summary>TCP 端口。</summary>
    public int Port { get; init; } = 502;

    /// <summary>从站地址。</summary>
    public byte SlaveAddress { get; init; } = 1;

    /// <summary>多寄存器数据字节序。</summary>
    public ModbusEndian Endian { get; init; } = ModbusEndian.ABCD;

    /// <summary>前台与轮询共用的连接上限。</summary>
    public int MaxConnections { get; init; } = 5;

    /// <summary>前台并发请求上限。</summary>
    public int MaxConcurrentRequests { get; init; } = 10;

    /// <summary>单次建连上限。</summary>
    public TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>单次底层接收上限。</summary>
    public TimeSpan ReadTimeout { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>单次底层发送上限。</summary>
    public TimeSpan WriteTimeout { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>等待空闲连接额度的上限。</summary>
    public TimeSpan AcquireTimeout { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>单个请求的总预算，含排队、建连和重试。</summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>停止时等待后台任务退出的上限。</summary>
    public TimeSpan ShutdownTimeout { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>允许按调用参数重试写入及自定义委托。仅在确认所有相关操作可重复时开启。</summary>
    public bool EnableWriteRetries { get; init; }

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(Port, 1, nameof(Port));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Port, 65535, nameof(Port));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxConnections, nameof(MaxConnections));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxConcurrentRequests, nameof(MaxConcurrentRequests));
        Check(ConnectTimeout, nameof(ConnectTimeout));
        Check(ReadTimeout, nameof(ReadTimeout));
        Check(WriteTimeout, nameof(WriteTimeout));
        Check(AcquireTimeout, nameof(AcquireTimeout));
        Check(RequestTimeout, nameof(RequestTimeout));
        Check(ShutdownTimeout, nameof(ShutdownTimeout));

        static void Check(TimeSpan value, string name)
        {
            if (value.TotalMilliseconds is < 1 or > int.MaxValue)
                throw new ArgumentOutOfRangeException(name, value, "超时必须介于 1 和 Int32.MaxValue 毫秒之间");
        }
    }
}
