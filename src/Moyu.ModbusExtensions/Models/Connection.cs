// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Moyu.LogExtensions.LogHelpers;
using Moyu.ModbusExtensions.Services;
using NModbus;

namespace Moyu.ModbusExtensions.Models;

internal sealed class Connection : IDisposable
{
    private readonly TcpClient _client;
    internal IModbusMaster Master { get; }
    internal long ReturnedAt { get; set; }

    private Connection(TcpClient client, IModbusMaster master)
    {
        _client = client;
        Master = master;
    }

    // 空闲连接不应有待读数据。被动检查既能发现 FIN/残留报文，也不依赖设备支持 0 号线圈。
    internal bool CanReuse()
    {
        try
        {
            return _client.Connected && !_client.Client.Poll(0, SelectMode.SelectRead);
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
        {
            return false;
        }
    }

    internal static async Task<Connection> CreateAsync(
        ModbusFactory factory,
        string host,
        ModbusServiceOptions options,
        ILogger logger,
        CancellationToken token
    )
    {
        using var connect = CancellationTokenSource.CreateLinkedTokenSource(token);
        connect.CancelAfter(options.ConnectTimeout);
        var client = new TcpClient(AddressFamily.InterNetwork);
        try
        {
            client.NoDelay = true;
            SetKeepAliveCrossPlatform(client.Client, true, logger);
            await client.ConnectAsync(host, options.Port, connect.Token).ConfigureAwait(false);
            client.ReceiveTimeout = (int)options.ReadTimeout.TotalMilliseconds;
            client.SendTimeout = (int)options.WriteTimeout.TotalMilliseconds;
            var master = factory.CreateMaster(client);
            master.Transport.ReadTimeout = client.ReceiveTimeout;
            master.Transport.WriteTimeout = client.SendTimeout;
            master.Transport.Retries = 0; // 仅由服务层决定是否允许重新发送。
            master.Transport.SlaveBusyUsesRetryCount = true; // 否则设备忙 (06) 会绕过 Retries 无限重发。
            return new Connection(client, master);
        }
        catch (OperationCanceledException ex) when (!token.IsCancellationRequested && connect.IsCancellationRequested)
        {
            client.Dispose();
            throw new TimeoutException($"连接 {host}:{options.Port} 超时 ({options.ConnectTimeout})", ex);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private static void SetKeepAliveCrossPlatform(
        Socket socket,
        bool enable,
        ILogger logger,
        uint keepAliveTimeMs = 5000,
        uint keepAliveIntervalMs = 1000
    )
    {
        try
        {
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);

            if (OperatingSystem.IsWindows())
            {
                byte[] inOptionValues = new byte[12];
                BitConverter.GetBytes(enable ? 1u : 0u).CopyTo(inOptionValues, 0);
                BitConverter.GetBytes(keepAliveTimeMs).CopyTo(inOptionValues, 4);
                BitConverter.GetBytes(keepAliveIntervalMs).CopyTo(inOptionValues, 8);
                socket.IOControl(IOControlCode.KeepAliveValues, inOptionValues, null);
            }
            else
            {
                // Linux/macOS 无法精确控制时间，只能开启 KeepAlive
                // 内核会使用系统默认的 keepalive_time 和 keepalive_interval
            }
        }
        catch (PlatformNotSupportedException)
        {
            // 安全回退：忽略，仍然可以连接
        }
        catch (Exception ex)
        {
            // 记录日志，但不阻塞连接
            logger.Warn($"设置 KeepAlive 失败: {ex.Message}");
        }
    }

    // NModbus 的同步网络读无法靠取消 Task 中断。不要在取消回调中等待 Master 的锁。
    internal void Abort() => _client.Dispose();

    public void Dispose()
    {
        Abort();
        Master.Dispose();
    }
}
