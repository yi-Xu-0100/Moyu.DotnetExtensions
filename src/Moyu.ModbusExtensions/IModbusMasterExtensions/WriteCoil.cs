// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using NModbus;

namespace Moyu.ModbusExtensions;

public static partial class ModbusMasterExtensions
{
    #region WriteCoil bool 写入单个线圈

    /// <summary>
    /// 写入 Boolean 类型线圈
    /// </summary>
    /// <param name="modbusMaster">实现接口 IModbusMaster</param>
    /// <param name="slaveAddress">从机地址</param>
    /// <param name="startAddress">起始地址</param>
    /// <param name="value">boolean 值</param>
    /// <returns></returns>
    public static async Task WriteCoilAsync(
        this IModbusMaster modbusMaster,
        byte slaveAddress,
        ushort startAddress,
        bool value
    )
    {
        await modbusMaster.WriteSingleCoilAsync(slaveAddress, startAddress, value);
    }

    /// <summary>
    /// 写入 Boolean 类型线圈 (从机地址 = 1)
    /// </summary>
    /// <param name="modbusMaster">实现接口 IModbusMaster</param>
    /// <param name="startAddress">起始地址</param>
    /// <param name="value">Boolean 值</param>
    /// <returns></returns>
    public static async Task WriteCoilAsync(this IModbusMaster modbusMaster, ushort startAddress, bool value) =>
        await modbusMaster.WriteCoilAsync(1, startAddress, value);

    #endregion

    #region WriteCoils bool[] 写入多个线圈

    /// <summary>
    /// 写入 Boolean 类型到多个线圈
    /// </summary>
    /// <param name="modbusMaster">实现接口 IModbusMaster</param>
    /// <param name="slaveAddress">从机地址</param>
    /// <param name="startAddress">起始地址</param>
    /// <param name="values">Boolean 数组</param>
    /// <returns></returns>
    public static async Task WriteCoilsAsync(
        this IModbusMaster modbusMaster,
        byte slaveAddress,
        ushort startAddress,
        bool[] values
    )
    {
        await modbusMaster.WriteMultipleCoilsAsync(slaveAddress, startAddress, values);
    }

    /// <summary>
    /// 写入 Boolean 类型到多个线圈 (1 boolean => 1 register) (从机地址 = 1)
    /// </summary>
    /// <param name="modbusMaster">实现接口 IModbusMaster</param>
    /// <param name="startAddress">起始地址</param>
    /// <param name="values">Boolean 数组</param>
    /// <returns></returns>
    public static async Task WriteCoilsAsync(this IModbusMaster modbusMaster, ushort startAddress, bool[] values) =>
        await modbusMaster.WriteCoilsAsync(1, startAddress, values);

    #endregion
}
