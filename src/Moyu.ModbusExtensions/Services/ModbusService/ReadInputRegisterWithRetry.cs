// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

namespace Moyu.ModbusExtensions.Services;

public partial class ModbusService
{
    /// <summary>
    /// 读取一个 ushort 类型输入寄存器
    /// </summary>
    /// <param name="startAddress">起始地址</param>
    /// <param name="maxRetries">最大重试次数</param>
    /// <param name="reTryTimeSpan">重试间隔</param>
    /// <param name="waitTimeout">等待超时时间</param>
    /// <param name="token">取消令牌</param>
    /// <returns>ushort 值</returns>
    public async Task<ushort> ReadInputRegisterAsync(
        ushort startAddress,
        int maxRetries = 3,
        TimeSpan? reTryTimeSpan = null,
        TimeSpan? waitTimeout = null,
        CancellationToken? token = null
    )
    {
        ushort[] result = await ExecuteRequestAsync(
            master => master.ReadInputRegistersAsync(_slaveAddress, startAddress, 1),
            maxRetries,
            reTryTimeSpan,
            waitTimeout,
            token
        );
        return result[0];
    }

    /// <summary>
    /// 读取多个 ushort 类型输入寄存器
    /// </summary>
    /// <param name="startAddress">起始地址</param>
    /// <param name="numberOfInputRegisters">ushort 类型输入寄存器读取个数</param>
    /// <param name="maxRetries">最大重试次数</param>
    /// <param name="reTryTimeSpan">重试间隔</param>
    /// <param name="waitTimeout">等待超时时间</param>
    /// <param name="token">取消令牌</param>
    /// <returns>ushort 数组</returns>
    public async Task<ushort[]> ReadInputRegistersAsync(
        ushort startAddress,
        ushort numberOfInputRegisters,
        int maxRetries = 3,
        TimeSpan? reTryTimeSpan = null,
        TimeSpan? waitTimeout = null,
        CancellationToken? token = null
    )
    {
        return await ExecuteRequestAsync(
            master => master.ReadInputRegistersAsync(_slaveAddress, startAddress, numberOfInputRegisters),
            maxRetries,
            reTryTimeSpan,
            waitTimeout,
            token
        );
    }
}
