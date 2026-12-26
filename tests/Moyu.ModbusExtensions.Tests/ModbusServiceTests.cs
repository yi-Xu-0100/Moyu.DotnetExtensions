// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using Moyu.ModbusExtensions.Exceptions;
using Moyu.ModbusExtensions.Services;
using Xunit;

namespace Moyu.ModbusExtensions.Tests;

public sealed class ModbusServiceTests : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(4);

    public ModbusServiceTests() => _listener.Start();

    public void Dispose() => _listener.Dispose();

    private async Task<ModbusService> StartAsync(
        bool retryWrites = false,
        int capacity = 1,
        int readMs = 2000,
        int totalMs = 5000,
        int acquireMs = 2000
    )
    {
        var service = new ModbusService(
            NullLoggerFactory.Instance,
            "127.0.0.1",
            new ModbusServiceOptions
            {
                Port = ((IPEndPoint)_listener.LocalEndpoint).Port,
                MaxConnections = capacity,
                EnableWriteRetries = retryWrites,
                ReadTimeout = TimeSpan.FromMilliseconds(readMs),
                RequestTimeout = TimeSpan.FromMilliseconds(totalMs),
                AcquireTimeout = TimeSpan.FromMilliseconds(acquireMs),
            }
        );
        await service.StartAsync(default);
        return service;
    }

    private Task<TcpClient> AcceptAsync() => _listener.AcceptTcpClientAsync().WaitAsync(Limit);

    private static async Task<byte[]> ReceiveAsync(TcpClient peer, byte function = 1)
    {
        var frame = new byte[12];
        await peer.GetStream().ReadExactlyAsync(frame).AsTask().WaitAsync(Limit);
        Assert.Equal(function, frame[7]);
        return frame;
    }

    private static async Task RespondAsync(TcpClient peer)
    {
        var frame = await ReceiveAsync(peer);
        frame[5] = 4;
        frame[8] = 1;
        frame[9] = 1;
        await peer.GetStream().WriteAsync(frame.AsMemory(0, 10));
    }

    private static async Task AssertClosedAsync(TcpClient peer)
    {
        try
        {
            Assert.Equal(0, await peer.GetStream().ReadAsync(new byte[12]).AsTask().WaitAsync(Limit));
        }
        catch (IOException ex) when (ex.InnerException is SocketException)
        { /* TCP reset */
        }
    }

    [Fact]
    public async Task LostWriteResponseIsNotReplayedOnSameOrNewSocket()
    {
        await using var service = await StartAsync(readMs: 200);
        var write = service.WriteCoilAsync(1, true, maxRetries: 3, reTryTimeSpan: TimeSpan.Zero);
        using var peer = await AcceptAsync();
        await ReceiveAsync(peer, 5);
        var error = await Record.ExceptionAsync(() => write.WaitAsync(Limit));
        Assert.IsAssignableFrom<IOException>(error);
        await AssertClosedAsync(peer);
        Assert.False(_listener.Pending());
    }

    [Fact]
    public async Task WriteRetryRequiresOptInAndFreshConnection()
    {
        await using var service = await StartAsync(retryWrites: true);
        var write = service.WriteCoilAsync(1, true, maxRetries: 2, reTryTimeSpan: TimeSpan.Zero);
        using (var first = await AcceptAsync())
            await ReceiveAsync(first, 5);
        using var next = await AcceptAsync();
        var frame = await ReceiveAsync(next, 5);
        await next.GetStream().WriteAsync(frame);
        await write.WaitAsync(Limit);
    }

    [Fact]
    public async Task ReadRecoversOnFreshConnectionAndReusesItWithoutProbe()
    {
        await using var service = await StartAsync();
        var read = service.ReadCoilAsync(0, 2, TimeSpan.Zero);
        using (var first = await AcceptAsync())
            await ReceiveAsync(first);
        using var next = await AcceptAsync();
        await RespondAsync(next);
        Assert.True(await read.WaitAsync(Limit));
        var second = service.ReadCoilAsync(2, 1);
        await RespondAsync(next);
        Assert.True(await second.WaitAsync(Limit));
    }

    [Fact]
    public async Task CanceledWaiterAndAbortedReadDoNotLeakSlot()
    {
        await using var service = await StartAsync();
        using var active = new CancellationTokenSource();
        var read = service.ReadCoilAsync(0, token: active.Token);
        using var peer = await AcceptAsync();
        await ReceiveAsync(peer);
        using var waiting = new CancellationTokenSource();
        var blocked = service.ReadCoilAsync(0, token: waiting.Token);
        waiting.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => blocked.WaitAsync(Limit));
        Assert.False(_listener.Pending());
        active.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read.WaitAsync(TimeSpan.FromMilliseconds(500)));
        await AssertClosedAsync(peer);
        var after = service.ReadCoilAsync(0);
        using var next = await AcceptAsync();
        await RespondAsync(next);
        Assert.True(await after.WaitAsync(Limit));
    }

    [Fact]
    public async Task AcquisitionHasIndependentDeadline()
    {
        await using var service = await StartAsync(acquireMs: 150);
        var read = service.ReadCoilAsync(0);
        using var peer = await AcceptAsync();
        await ReceiveAsync(peer);
        await Assert.ThrowsAsync<TimeoutException>(() =>
            service.ReadCoilAsync(0, 1).WaitAsync(TimeSpan.FromSeconds(1))
        );
        Assert.False(_listener.Pending());
        await service.StopAsync(default);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
    }

    [Fact]
    public async Task RequestDeadlineInterruptsSilentSocket()
    {
        await using var service = await StartAsync(totalMs: 350);
        var read = service.ReadCoilAsync(0);
        using var peer = await AcceptAsync();
        await ReceiveAsync(peer);
        var error = await Assert.ThrowsAsync<TimeoutException>(() => read.WaitAsync(Limit));
        Assert.NotNull(error.InnerException);
        await AssertClosedAsync(peer);
        Assert.False(_listener.Pending());
    }

    [Fact]
    public async Task StopCancelsPollingAndForegroundIncludingQueuedRequests()
    {
        await using var service = await StartAsync(capacity: 3);
        for (int i = 0; i < 2; i++)
        {
            var id = $"group{i}";
            service.CreatePollingGroup(id, TimeSpan.FromMilliseconds(10));
            Assert.True(service.AddPollingTask(id, m => m.ReadCoilsAsync(1, 0, 1)));
        }
        var read = service.ReadCoilAsync(1);
        using var a = await AcceptAsync();
        using var b = await AcceptAsync();
        using var c = await AcceptAsync();
        await Task.WhenAll(ReceiveAsync(a), ReceiveAsync(b), ReceiveAsync(c));
        var queued = service.ReadCoilAsync(2);
        await Task.WhenAll(service.StopAsync(default), service.DisposeAsync().AsTask()).WaitAsync(Limit);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => queued);
        await Task.WhenAll(AssertClosedAsync(a), AssertClosedAsync(b), AssertClosedAsync(c));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => service.ReadCoilAsync(1));
        await service.StopAsync(default);
    }

    [Fact]
    public async Task UnknownDelegatesAreNotReplayedEvenWithResult()
    {
        await using var service = await StartAsync();
        int calls = 0;
        await Assert.ThrowsAsync<IOException>(() =>
            service.ExecuteRequestAsync<int>(
                _ =>
                {
                    Interlocked.Increment(ref calls);
                    throw new IOException("ack lost");
                },
                reTryTimeSpan: TimeSpan.Zero
            )
        );
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task RetryLimitReportsActualAttemptCountAndCause()
    {
        await using var service = await StartAsync();
        var read = service.ReadCoilAsync(0, 2, TimeSpan.Zero);
        for (int i = 0; i < 2; i++)
        {
            using var peer = await AcceptAsync();
            await ReceiveAsync(peer);
        }
        var error = await Assert.ThrowsAsync<MaxRetryException>(() => read.WaitAsync(Limit));
        Assert.Equal(2, error.MaxRetryCount);
        Assert.NotNull(error.InnerException);
        Assert.False(_listener.Pending());
    }

    [Fact]
    public async Task SlaveBusyCannotBypassWriteRetryPolicy()
    {
        await using var service = await StartAsync();
        var write = service.WriteCoilAsync(7, true);
        using var peer = await AcceptAsync();
        var response = await ReceiveAsync(peer, 5);
        response[5] = 3;
        response[7] = 0x85;
        response[8] = 6;
        await peer.GetStream().WriteAsync(response.AsMemory(0, 9));
        var busy = await Assert.ThrowsAsync<NModbus.SlaveException>(() => write.WaitAsync(Limit));
        Assert.Equal(6, busy.SlaveExceptionCode);
        await AssertClosedAsync(peer);
        Assert.False(_listener.Pending());
    }

    [Fact]
    public async Task PollingDeadlineReachesCallbackAndGroupCanStopIndependently()
    {
        await using var service = await StartAsync(totalMs: 400);
        var canceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        service.CreatePollingGroup("deadline", TimeSpan.FromMilliseconds(10));
        Assert.True(
            service.AddPollingTask(
                "deadline",
                async (_, ct) =>
                {
                    try
                    {
                        await Task.Delay(Timeout.Infinite, ct);
                    }
                    finally
                    {
                        if (ct.IsCancellationRequested)
                            canceled.TrySetResult();
                    }
                }
            )
        );
        using var peer = await AcceptAsync();
        await canceled.Task.WaitAsync(Limit);
        await service.StopPollingLoopAsync().WaitAsync(Limit);
        await AssertClosedAsync(peer);
        var read = service.ReadCoilAsync(0);
        using var next = await AcceptAsync();
        await RespondAsync(next);
        Assert.True(await read.WaitAsync(Limit));
    }

    [Fact]
    public async Task AbandonedDelegateCannotKeepSocketOrPreventStop()
    {
        await using var service = await StartAsync();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = service.ExecuteRequestAsync(_ =>
        {
            entered.TrySetResult();
            return gate.Task;
        });
        using var peer = await AcceptAsync();
        try
        {
            await entered.Task.WaitAsync(Limit);
            await service.StopAsync(default).WaitAsync(Limit);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
            await AssertClosedAsync(peer);
        }
        finally
        {
            gate.TrySetResult();
        }
    }

    [Fact]
    public async Task RepeatedDisconnectsDoNotExhaustSingleSlot()
    {
        await using var service = await StartAsync();
        for (int i = 0; i < 1000; i++)
        {
            var read = service.ReadCoilAsync(1, 1);
            using (var peer = await AcceptAsync())
                await ReceiveAsync(peer);
            await Assert.ThrowsAnyAsync<IOException>(() => read.WaitAsync(Limit));
        }
        var recovered = service.ReadCoilAsync(0);
        using var next = await AcceptAsync();
        await RespondAsync(next);
        Assert.True(await recovered.WaitAsync(Limit));
    }
}
