// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using System.Net.Sockets;
using Moyu.LogExtensions.LogHelpers;
using Moyu.ModbusExtensions.Exceptions;
using NModbus;

namespace Moyu.ModbusExtensions.Services;

public partial class ModbusService
{
    /// <summary>
    /// 执行 Modbus 请求（无返回值）。
    /// </summary>
    /// <param name="request">请求委托</param>
    /// <param name="maxRetries">最大重试次数</param>
    /// <param name="reTryTimeSpan">重试间隔</param>
    /// <param name="waitTimeout">等待超时时间</param>
    /// <param name="cancellationToken">取消令牌</param>
    public async Task ExecuteRequestAsync(
        Func<IModbusMaster, Task> request,
        int maxRetries = 3,
        TimeSpan? reTryTimeSpan = null,
        TimeSpan? waitTimeout = null,
        CancellationToken? cancellationToken = null
    )
    {
        await ExecuteCoreAsync(
                AsResult(request),
                maxRetries,
                reTryTimeSpan,
                waitTimeout,
                cancellationToken ?? default,
                readOnly: false
            )
            .ConfigureAwait(false);
    }

    /// <summary>
    /// 执行 Modbus 请求（带返回值）。
    /// </summary>
    /// <typeparam name="T">返回值类型</typeparam>
    /// <param name="request">请求委托</param>
    /// <param name="maxRetries">最大重试次数</param>
    /// <param name="reTryTimeSpan">重试间隔</param>
    /// <param name="waitTimeout">等待超时时间</param>
    /// <param name="token">取消令牌</param>
    /// <returns>请求结果</returns>
    public async Task<T> ExecuteRequestAsync<T>(
        Func<IModbusMaster, Task<T>> request,
        int maxRetries = 3,
        TimeSpan? reTryTimeSpan = null,
        TimeSpan? waitTimeout = null,
        CancellationToken? token = null
    )
    {
        return await ExecuteCoreAsync(
                (master, _) => request(master),
                maxRetries,
                reTryTimeSpan,
                waitTimeout,
                token ?? default,
                readOnly: false
            )
            .ConfigureAwait(false);
    }

    // 仅内置只读方法可以自动重试。不能根据委托是否有返回值推断是否会写 PLC。
    private Task<T> ExecuteReadAsync<T>(
        Func<IModbusMaster, Task<T>> request,
        int maxRetries,
        TimeSpan? delay,
        TimeSpan? waitTimeout,
        CancellationToken? token
    ) =>
        ExecuteCoreAsync(
            (master, _) => request(master),
            maxRetries,
            delay,
            waitTimeout,
            token ?? default,
            readOnly: true
        );

    private static Func<IModbusMaster, CancellationToken, Task<bool>> AsResult(Func<IModbusMaster, Task> request) =>
        async (master, _) =>
        {
            await request(master).ConfigureAwait(false);
            return true;
        };

    private async Task<T> ExecuteCoreAsync<T>(
        Func<IModbusMaster, CancellationToken, Task<T>> request,
        int maxRetries,
        TimeSpan? delay,
        TimeSpan? waitTimeout,
        CancellationToken caller,
        bool readOnly,
        bool polling = false
    )
    {
        caller.ThrowIfCancellationRequested();
        var pool = EnterRequest();
        try
        {
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(caller, _lifetime.Token);
            budget.CancelAfter(_options.RequestTimeout);
            var token = budget.Token;
            bool hasPermit = false;
            try
            {
                if (!polling)
                {
                    var wait = waitTimeout ?? TimeSpan.FromSeconds(5);
                    hasPermit = await _requestThrottler.WaitAsync(wait, token).ConfigureAwait(false);
                    if (!hasPermit)
                        throw new TimeoutException($"等待前台请求许可超过 {wait}");
                }

                int attempts = readOnly || _options.EnableWriteRetries ? Math.Max(1, maxRetries) : 1;
                for (int attempt = 1; ; attempt++)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        return await pool.RunAsync(master => request(master, token), token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!token.IsCancellationRequested && IsCommunicationFailure(ex))
                    {
                        if (attempt >= attempts)
                        {
                            if (attempts == 1)
                                throw;
                            throw new MaxRetryException(
                                attempt,
                                $"Modbus 通信尝试 {attempt} 次后失败: {ex.Message}",
                                ex
                            );
                        }
                        var interval = delay ?? TimeSpan.FromSeconds(2);
                        _logger.Warn(ex, $"Modbus 第 {attempt} 次通信失败，{interval} 后重试");
                        await Task.Delay(interval, token).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception ex) when (token.IsCancellationRequested)
            {
                caller.ThrowIfCancellationRequested();
                _lifetime.Token.ThrowIfCancellationRequested();
                string hint = readOnly ? "" : "，已发出的写入结果未知";
                throw new TimeoutException($"Modbus 请求总耗时超过 {_options.RequestTimeout}{hint}", ex);
            }
            finally
            {
                if (hasPermit)
                    _requestThrottler.Release();
            }
        }
        finally
        {
            LeaveRequest();
        }
    }

    private static bool IsCommunicationFailure(Exception ex) =>
        ex is IOException or SocketException or TimeoutException or SlaveException { SlaveExceptionCode: 6 };
}
