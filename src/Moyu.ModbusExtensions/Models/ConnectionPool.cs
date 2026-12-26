// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using Microsoft.Extensions.Logging;
using Moyu.ModbusExtensions.Services;
using NModbus;

namespace Moyu.ModbusExtensions.Models;

internal sealed class ConnectionPool : IDisposable
{
    private readonly ModbusFactory _factory = new();
    private readonly string _host;
    private readonly ModbusServiceOptions _options;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _slots;
    private readonly Stack<Connection> _idle = new();
    private readonly Timer _cleanup;
    private bool _closed;

    internal ConnectionPool(string host, ModbusServiceOptions options, ILoggerFactory loggerFactory)
    {
        _host = host;
        _options = options;
        _logger = loggerFactory.CreateLogger<Connection>();
        _slots = new(options.MaxConnections, options.MaxConnections);
        var period = TimeSpan.FromSeconds(30);
        _cleanup = new Timer(_ => Cleanup(), null, period, period);
    }

    // 每个已获取的额度只属于一次尝试。所有失败路径都经 finally 释放，不单独维护连接计数。
    internal async Task<T> RunAsync<T>(Func<IModbusMaster, Task<T>> request, CancellationToken token)
    {
        if (!await _slots.WaitAsync(_options.AcquireTimeout, token).ConfigureAwait(false))
            throw new TimeoutException($"等待 Modbus 连接额度超过 {_options.AcquireTimeout}");

        Connection? connection = null;
        try
        {
            connection =
                TakeIdle()
                ?? await Connection.CreateAsync(_factory, _host, _options, _logger, token).ConfigureAwait(false);
            T result;
            // 注册即为当前租约的中断句柄。先注销并等待回调结束，再决定能否归还。
            using (token.UnsafeRegister(static state => ((Connection)state!).Abort(), connection))
            {
                token.ThrowIfCancellationRequested();
                var master = connection.Master;
                var work = Task.Run(() => request(master), token);
                try
                {
                    result = await work.WaitAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    // 自定义委托可能不遵守取消，不能把它持有的 Master 交给下一位调用者。
                    connection.Abort();
                    _ = DisposeAfterCompletionAsync(work, connection);
                    connection = null;
                    throw;
                }
            }
            token.ThrowIfCancellationRequested();
            lock (_idle)
            {
                if (!_closed)
                {
                    connection.ReturnedAt = Environment.TickCount64;
                    _idle.Push(connection);
                    connection = null;
                }
            }
            return result;
        }
        finally
        {
            try
            {
                connection?.Dispose();
            }
            finally
            {
                _slots.Release();
            }
        }
    }

    private static async Task DisposeAfterCompletionAsync(Task work, Connection connection)
    {
        await work.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        connection.Dispose();
    }

    private Connection? TakeIdle()
    {
        lock (_idle)
        {
            ObjectDisposedException.ThrowIf(_closed, this);
            while (_idle.TryPop(out var connection))
            {
                if (connection.CanReuse())
                    return connection;
                connection.Dispose();
            }
            return null;
        }
    }

    private void Cleanup()
    {
        lock (_idle)
        {
            var keep = new Stack<Connection>();
            while (_idle.TryPop(out var connection))
            {
                if (Environment.TickCount64 - connection.ReturnedAt >= 60000)
                    connection.Dispose();
                else
                    keep.Push(connection);
            }
            while (keep.TryPop(out var connection))
                _idle.Push(connection);
        }
    }

    // 服务先取消所有在途租约，再等待 RunAsync 退出，最后销毁信号量。
    public void Dispose()
    {
        lock (_idle)
        {
            if (_closed)
                return;
            _closed = true;
            _cleanup.Dispose();
            while (_idle.TryPop(out var connection))
                connection.Dispose();
            _slots.Dispose();
        }
    }
}
