// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using Moyu.LogExtensions.LogHelpers;
using Moyu.ModbusExtensions.Models;
using NModbus;

namespace Moyu.ModbusExtensions.Services;

public partial class ModbusService
{
    private readonly Dictionary<string, PollingGroup> _pollingGroups = new();
    private Task _stoppingGroups = Task.CompletedTask;

    /// <summary>启动轮询组。委托默认不重发，只有启用 EnableWriteRetries 才使用 retries。</summary>
    public void CreatePollingGroup(string groupId, TimeSpan interval, int retries = 3, TimeSpan? retryInterval = null)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_shutdown != null, this);
            if (_pollingGroups.ContainsKey(groupId))
                return;
            var group = new PollingGroup(interval, retries, retryInterval);
            _pollingGroups.Add(groupId, group);
            group.Loop = Task.Run(() => PollAsync(groupId, group));
        }
    }

    /// <summary>添加轮询任务，重复委托只注册一次。</summary>
    public bool AddPollingTask(string groupId, Func<IModbusMaster, Task> task) =>
        AddTask(groupId, task, (master, _) => task(master));

    /// <summary>添加能响应请求超时和轮询组停止信号的任务。</summary>
    public bool AddPollingTask(string groupId, Func<IModbusMaster, CancellationToken, Task> task) =>
        AddTask(groupId, task, task);

    private bool AddTask(string id, Delegate key, Func<IModbusMaster, CancellationToken, Task> task)
    {
        lock (_gate)
        {
            if (_shutdown != null || !_pollingGroups.TryGetValue(id, out var group))
                return false;
            group.Add(key, task);
            return true;
        }
    }

    /// <summary>停止当前所有轮询组，不关闭前台服务。</summary>
    public Task StopPollingLoopAsync() => StopGroupsAsync().WaitAsync(_options.ShutdownTimeout);

    private Task StopGroupsAsync()
    {
        lock (_gate)
        {
            if (_pollingGroups.Count == 0)
                return _stoppingGroups;
            var stops = _pollingGroups.Values.Select(StopGroupAsync).ToArray();
            _pollingGroups.Clear();
            return _stoppingGroups = Task.WhenAll(_stoppingGroups, Task.WhenAll(stops));
        }
    }

    private static async Task StopGroupAsync(PollingGroup group)
    {
        try
        {
            await Task.WhenAll(group.Cts.CancelAsync(), group.Loop).ConfigureAwait(false);
        }
        finally
        {
            group.Cts.Dispose();
        }
    }

    private async Task PollAsync(string id, PollingGroup group)
    {
        var token = group.Cts.Token;
        try
        {
            while (!token.IsCancellationRequested)
            {
                foreach (var task in group.Snapshot())
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        await ExecuteCoreAsync(
                                async (master, ct) =>
                                {
                                    await task(master, ct).ConfigureAwait(false);
                                    return true;
                                },
                                group.RetryCount,
                                group.RetryInterval,
                                null,
                                token,
                                readOnly: false,
                                polling: true
                            )
                            .ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                        when (token.IsCancellationRequested || _lifetime.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (ObjectDisposedException) when (_shutdown != null)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(ex, $"Modbus 轮询组 {id} 执行失败");
                        break;
                    }
                }
                await Task.Delay(group.Interval, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }
}
