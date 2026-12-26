// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace Moyu.LogExtensions.LogHelpers;

public static partial class LogHelper
{
    private const string LocationTemplate = "[{FileName}:{Line}][{Member}] {Message}";

    // 调用方和日志服务可能运行在不同平台，兼容两种路径分隔符。
    private static string FileNameOnly(string file) => file[(file.AsSpan().LastIndexOfAny('/', '\\') + 1)..];

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Trace"/> 日志。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void TraceAt(
        this ILogger logger,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    ) => TraceAt(logger, null, message, member, file, line);

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Trace"/> 日志，并保留异常对象。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="ex">要记录的异常。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void TraceAt(
        this ILogger logger,
        Exception? ex,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    )
    {
        if (logger.IsEnabled(LogLevel.Trace))
            WriteTraceAt(logger, FileNameOnly(file), line, member, message, ex);
    }

    [LoggerMessage(1000, LogLevel.Trace, LocationTemplate, EventName = nameof(TraceAt), SkipEnabledCheck = true)]
    private static partial void WriteTraceAt(
        ILogger logger,
        string fileName,
        int line,
        string member,
        string message,
        Exception? ex
    );

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Debug"/> 日志。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void DebugAt(
        this ILogger logger,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    ) => DebugAt(logger, null, message, member, file, line);

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Debug"/> 日志，并保留异常对象。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="ex">要记录的异常。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void DebugAt(
        this ILogger logger,
        Exception? ex,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    )
    {
        if (logger.IsEnabled(LogLevel.Debug))
            WriteDebugAt(logger, FileNameOnly(file), line, member, message, ex);
    }

    [LoggerMessage(1001, LogLevel.Debug, LocationTemplate, EventName = nameof(DebugAt), SkipEnabledCheck = true)]
    private static partial void WriteDebugAt(
        ILogger logger,
        string fileName,
        int line,
        string member,
        string message,
        Exception? ex
    );

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Information"/> 日志。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void InfoAt(
        this ILogger logger,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    ) => InfoAt(logger, null, message, member, file, line);

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Information"/> 日志，并保留异常对象。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="ex">要记录的异常。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void InfoAt(
        this ILogger logger,
        Exception? ex,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    )
    {
        if (logger.IsEnabled(LogLevel.Information))
            WriteInfoAt(logger, FileNameOnly(file), line, member, message, ex);
    }

    [LoggerMessage(1002, LogLevel.Information, LocationTemplate, EventName = nameof(InfoAt), SkipEnabledCheck = true)]
    private static partial void WriteInfoAt(
        ILogger logger,
        string fileName,
        int line,
        string member,
        string message,
        Exception? ex
    );

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Warning"/> 日志。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void WarnAt(
        this ILogger logger,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    ) => WarnAt(logger, null, message, member, file, line);

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Warning"/> 日志，并保留异常对象。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="ex">要记录的异常。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void WarnAt(
        this ILogger logger,
        Exception? ex,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    )
    {
        if (logger.IsEnabled(LogLevel.Warning))
            WriteWarnAt(logger, FileNameOnly(file), line, member, message, ex);
    }

    [LoggerMessage(1003, LogLevel.Warning, LocationTemplate, EventName = nameof(WarnAt), SkipEnabledCheck = true)]
    private static partial void WriteWarnAt(
        ILogger logger,
        string fileName,
        int line,
        string member,
        string message,
        Exception? ex
    );

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Error"/> 日志。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void ErrorAt(
        this ILogger logger,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    ) => ErrorAt(logger, null, message, member, file, line);

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Error"/> 日志，并保留异常对象。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="ex">要记录的异常。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void ErrorAt(
        this ILogger logger,
        Exception? ex,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    )
    {
        if (logger.IsEnabled(LogLevel.Error))
            WriteErrorAt(logger, FileNameOnly(file), line, member, message, ex);
    }

    [LoggerMessage(1004, LogLevel.Error, LocationTemplate, EventName = nameof(ErrorAt), SkipEnabledCheck = true)]
    private static partial void WriteErrorAt(
        ILogger logger,
        string fileName,
        int line,
        string member,
        string message,
        Exception? ex
    );

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Critical"/> 日志。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void FatalAt(
        this ILogger logger,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    ) => FatalAt(logger, null, message, member, file, line);

    /// <summary>
    /// 记录包含调用文件名、行号和成员名的 <see cref="LogLevel.Critical"/> 日志，并保留异常对象。
    /// </summary>
    /// <param name="logger">日志记录器。</param>
    /// <param name="ex">要记录的异常。</param>
    /// <param name="message">日志正文。</param>
    /// <param name="member">调用成员名，默认由编译器提供。</param>
    /// <param name="file">调用文件路径，仅记录文件名。</param>
    /// <param name="line">调用行号，默认由编译器提供。</param>
    public static void FatalAt(
        this ILogger logger,
        Exception? ex,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "",
        [CallerLineNumber] int line = 0
    )
    {
        if (logger.IsEnabled(LogLevel.Critical))
            WriteFatalAt(logger, FileNameOnly(file), line, member, message, ex);
    }

    [LoggerMessage(1005, LogLevel.Critical, LocationTemplate, EventName = nameof(FatalAt), SkipEnabledCheck = true)]
    private static partial void WriteFatalAt(
        ILogger logger,
        string fileName,
        int line,
        string member,
        string message,
        Exception? ex
    );
}
