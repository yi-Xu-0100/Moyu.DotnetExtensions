// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using Microsoft.Extensions.Logging;
using Moyu.LogExtensions.LogHelpers;
using Xunit;

namespace Moyu.LogExtensions.Tests;

public sealed class LocationTests
{
    [Fact]
    public void InfoKeepsItsOriginalOutput()
    {
        var logger = new Recorder();
        logger.Info("ready");
        var entry = Assert.Single(logger.Entries);
        Assert.Equal("ready", entry.Text);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.DoesNotContain("FileName", entry.Fields.Keys);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LevelsAndExceptionsUseTheActualCallSite(bool enabled)
    {
        var logger = new Recorder { Enabled = enabled };
        var ex = new InvalidOperationException("timeout");
        const string text = "ready {port}";
#line 101
        logger.TraceAt(text);
        logger.TraceAt(ex, text);
        logger.DebugAt(text);
        logger.DebugAt(ex, text);
        logger.InfoAt(text);
        logger.InfoAt(ex, text);
        logger.WarnAt(text);
        logger.WarnAt(ex, text);
        logger.ErrorAt(text);
        logger.ErrorAt(ex, text);
        logger.FatalAt(text);
        logger.FatalAt(ex, text);
#line default
        if (!enabled)
        {
            Assert.Empty(logger.Entries);
            return;
        }

        string[] names = ["TraceAt", "DebugAt", "InfoAt", "WarnAt", "ErrorAt", "FatalAt"];
        Assert.Equal(12, logger.Entries.Count);
        for (int i = 0; i < logger.Entries.Count; i++)
        {
            var entry = logger.Entries[i];
            int line = 101 + i;
            const string member = nameof(LevelsAndExceptionsUseTheActualCallSite);
            Assert.Equal((LogLevel)(i / 2), entry.Level);
            Assert.Equal(1000 + i / 2, entry.Id.Id);
            Assert.Equal(names[i / 2], entry.Id.Name);
            Assert.Same(i % 2 == 0 ? null : ex, entry.Exception);
            Assert.Equal($"[LocationTests.cs:{line}][{member}] {text}", entry.Text);
            Assert.Equal("LocationTests.cs", entry.Fields["FileName"]);
            Assert.Equal(line, entry.Fields["Line"]);
            Assert.Equal(member, entry.Fields["Member"]);
            Assert.Equal(text, entry.Fields["Message"]);
        }
    }

    [Theory]
    [InlineData(@"C:\private\logs\Connect.cs")]
    [InlineData("/private/logs/Connect.cs")]
    public void ExplicitCallerCanForwardLocationWithoutDirectories(string path)
    {
        var logger = new Recorder();
        logger.WarnAt("retry", "Connect", path, 37);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal("[Connect.cs:37][Connect] retry", entry.Text);
        Assert.Equal("Connect.cs", entry.Fields["FileName"]);
        Assert.DoesNotContain(path, entry.Fields.Values);
    }

    private sealed record Entry(
        LogLevel Level,
        EventId Id,
        Exception? Exception,
        string Text,
        Dictionary<string, object?> Fields
    );

    private sealed class Recorder : ILogger
    {
        public bool Enabled { get; init; } = true;
        public List<Entry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => Enabled;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            var fields = Assert.IsAssignableFrom<IEnumerable<KeyValuePair<string, object?>>>(state);
            Entries.Add(new Entry(logLevel, eventId, exception, formatter(state, exception), fields.ToDictionary()));
        }
    }
}
