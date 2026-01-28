// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using NModbus;

namespace Moyu.ModbusExtensions;

public static partial class ModbusMasterExtensions
{
    #region 返回 ushort ReadInputRegister

    /// <summary>
    /// 读取 ushort 类型输入寄存器
    /// </summary>
    /// <param name="modbusMaster">实现接口 IModbusMaster</param>
    /// <param name="startAddress">起始地址</param>
    /// <returns>ushort 值</returns>
    public static async Task<ushort> ReadInputRegisterAsync(
        this IModbusMaster modbusMaster,
        byte slaveAddress,
        ushort startAddress
    )
    {
        ushort[] registers = await modbusMaster.ReadInputRegistersAsync(slaveAddress, startAddress, 1);
        return registers[0];
    }

    /// <summary>
    /// 读取 ushort 类型输入寄存器 (从机地址 = 1)
    /// </summary>
    /// <param name="modbusMaster">实现接口 IModbusMaster</param>
    /// <param name="startAddress">起始地址</param>
    /// <returns>ushort 值</returns>
    public static async Task<ushort> ReadInputRegisterAsync(this IModbusMaster modbusMaster, ushort startAddress)
    {
        return await modbusMaster.ReadInputRegisterAsync(1, startAddress);
    }

    #endregion
}
