// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using NModbus;

namespace Moyu.ModbusExtensions;

public static partial class ModbusMasterExtensions
{
    #region 返回 bool ReadInput

    /// <summary>
    /// 读取 Boolean 类型离散输入
    /// </summary>
    /// <param name="modbusMaster">实现接口 IModbusMaster</param>
    /// <param name="startAddress">起始地址</param>
    /// <returns>Boolean 值</returns>
    public static async Task<bool> ReadInputAsync(
        this IModbusMaster modbusMaster,
        byte slaveAddress,
        ushort startAddress
    )
    {
        bool[] registers = await modbusMaster.ReadInputsAsync(slaveAddress, startAddress, 1);
        return registers[0];
    }

    /// <summary>
    /// 读取 Boolean 类型离散输入 (从机地址 = 1)
    /// </summary>
    /// <param name="modbusMaster">实现接口 IModbusMaster</param>
    /// <param name="startAddress">起始地址</param>
    /// <returns>Boolean 值</returns>
    public static async Task<bool> ReadInputAsync(this IModbusMaster modbusMaster, ushort startAddress)
    {
        return await modbusMaster.ReadInputAsync(1, startAddress);
    }

    #endregion
}
