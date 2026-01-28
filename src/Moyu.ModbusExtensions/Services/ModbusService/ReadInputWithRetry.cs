// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

namespace Moyu.ModbusExtensions.Services;

public partial class ModbusService
{
    /// <summary>
    /// 读取一个 bool 类型离散输入
    /// </summary>
    /// <param name="startAddress">起始地址</param>
    /// <param name="maxRetries">最大重试次数</param>
    /// <param name="reTryTimeSpan">重试间隔</param>
    /// <param name="waitTimeout">等待超时时间</param>
    /// <param name="token">取消令牌</param>
    /// <returns>bool 值</returns>
    public async Task<bool> ReadInputAsync(
        ushort startAddress,
        int maxRetries = 3,
        TimeSpan? reTryTimeSpan = null,
        TimeSpan? waitTimeout = null,
        CancellationToken? token = null
    )
    {
        bool[] result = await ExecuteRequestAsync(
            master => master.ReadInputsAsync(_slaveAddress, startAddress, 1),
            maxRetries,
            reTryTimeSpan,
            waitTimeout,
            token
        );
        return result[0];
    }

    /// <summary>
    /// 读取多个 bool 类型离散输入
    /// </summary>
    /// <param name="startAddress">起始地址</param>
    /// <param name="numberOfInputs">bool 类型离散输入读取个数</param>
    /// <param name="maxRetries">最大重试次数</param>
    /// <param name="reTryTimeSpan">重试间隔</param>
    /// <param name="waitTimeout">等待超时时间</param>
    /// <param name="token">取消令牌</param>
    /// <returns>bool 数组</returns>
    public async Task<bool[]> ReadInputsAsync(
        ushort startAddress,
        ushort numberOfInputs,
        int maxRetries = 3,
        TimeSpan? reTryTimeSpan = null,
        TimeSpan? waitTimeout = null,
        CancellationToken? token = null
    )
    {
        return await ExecuteRequestAsync(
            master => master.ReadInputsAsync(_slaveAddress, startAddress, numberOfInputs),
            maxRetries,
            reTryTimeSpan,
            waitTimeout,
            token
        );
    }
}
