// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moyu.LogExtensions.LogHelpers;
using Moyu.ModbusExtensions.Models;

namespace Moyu.ModbusExtensions.Services;

/// <summary>提供 Modbus 通信、连接池及轮询管理。</summary>
public partial class ModbusService : IHostedService, IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly ModbusServiceOptions _options;
    private readonly string _host;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<ModbusService> _logger;
    private readonly byte _slaveAddress;
    private readonly ModbusEndian _endian;
    private readonly SemaphoreSlim _requestThrottler;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TaskCompletionSource _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private ConnectionPool? _connectionPool;
    private int _active;
    private Task? _shutdown;

    /// <summary>
    /// 初始化 ModbusService 实例。
    /// </summary>
    /// <param name="loggerFactory">日志记录工厂接口</param>
    /// <param name="host">Modbus 服务器主机</param>
    /// <param name="port">Modbus 端口，默认502</param>
    /// <param name="slaveAddress">Modbus 从机设备地址</param>
    /// <param name="endian">寄存器字节序</param>
    /// <param name="maxConnections">最大连接数, 默认5</param>
    /// <param name="maxConcurrentRequests">最大并发请求数, 默认10</param>
    /// <param name="connectTimeoutSeconds">连接超时时间(s), 默认5</param>
    public ModbusService(
        ILoggerFactory loggerFactory,
        string host,
        int port = 502,
        byte slaveAddress = 1,
        ModbusEndian endian = ModbusEndian.ABCD,
        int maxConnections = 5,
        int maxConcurrentRequests = 10,
        int connectTimeoutSeconds = 5
    )
        : this(
            loggerFactory,
            host,
            new ModbusServiceOptions
            {
                Port = port,
                SlaveAddress = slaveAddress,
                Endian = endian,
                MaxConnections = maxConnections,
                MaxConcurrentRequests = maxConcurrentRequests,
                ConnectTimeout = TimeSpan.FromSeconds(connectTimeoutSeconds),
            }
        ) { }

    /// <summary>使用独立的超时和写入重试策略创建服务。</summary>
    public ModbusService(ILoggerFactory loggerFactory, string host, ModbusServiceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        _options = options;
        _host = host;
        _loggerFactory = loggerFactory;
        _logger = loggerFactory.CreateLogger<ModbusService>();
        _slaveAddress = options.SlaveAddress;
        _endian = options.Endian;
        _requestThrottler = new(options.MaxConcurrentRequests, options.MaxConcurrentRequests);
    }

    /// <inheritdoc/>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_shutdown != null, this);
            _connectionPool ??= new ConnectionPool(_host, _options, _loggerFactory);
        }
        return Task.CompletedTask;
    }

    private ConnectionPool EnterRequest()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_shutdown != null, this);
            if (_connectionPool == null)
                throw new InvalidOperationException("请先启动 ModbusService");
            _active++;
            return _connectionPool;
        }
    }

    private void LeaveRequest()
    {
        lock (_gate)
        {
            if (--_active == 0 && _shutdown != null)
                _drained.TrySetResult();
        }
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        Task shutdown;
        lock (_gate)
        {
            if (_shutdown == null)
            {
                if (_active == 0)
                    _drained.TrySetResult();
                var cancel = _lifetime.CancelAsync();
                _shutdown = Task.Run(() => ShutdownAsync(cancel), CancellationToken.None);
            }
            shutdown = _shutdown;
        }
        // 宿主停止预算用尽也不取消清理工作。
        return shutdown.WaitAsync(cancellationToken);
    }

    private async Task ShutdownAsync(Task cancel)
    {
        var cleanup = DrainAsync(cancel);
        try
        {
            await cleanup.WaitAsync(_options.ShutdownTimeout).ConfigureAwait(false);
        }
        catch (TimeoutException) when (!cleanup.IsCompleted)
        {
            _logger.Warn($"Modbus 停止等待超过 {_options.ShutdownTimeout}，清理将在后台继续");
            _ = ObserveCleanupAsync(cleanup);
        }
    }

    private async Task ObserveCleanupAsync(Task task)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Modbus 后台清理失败");
        }
    }

    private async Task DrainAsync(Task cancel)
    {
        try
        {
            await Task.WhenAll(cancel, StopGroupsAsync(), _drained.Task).ConfigureAwait(false);
        }
        finally
        {
            _connectionPool?.Dispose();
            _requestThrottler.Dispose();
            _lifetime.Dispose();
        }
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync() => new(StopAsync(CancellationToken.None));
}
