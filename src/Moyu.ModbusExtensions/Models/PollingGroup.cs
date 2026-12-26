// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using NModbus;

namespace Moyu.ModbusExtensions.Models;

internal sealed class PollingGroup(TimeSpan interval, int retryCount, TimeSpan? retryInterval)
{
    internal CancellationTokenSource Cts { get; } = new();
    internal Task Loop { get; set; } = Task.CompletedTask;
    internal TimeSpan Interval { get; } = interval;
    internal int RetryCount { get; } = retryCount;
    internal TimeSpan? RetryInterval { get; } = retryInterval;

    private readonly Dictionary<Delegate, Func<IModbusMaster, CancellationToken, Task>> _tasks = new();

    internal void Add(Delegate key, Func<IModbusMaster, CancellationToken, Task> task)
    {
        lock (_tasks)
            _tasks.TryAdd(key, task);
    }

    internal Func<IModbusMaster, CancellationToken, Task>[] Snapshot()
    {
        lock (_tasks)
            return [.. _tasks.Values];
    }
}
