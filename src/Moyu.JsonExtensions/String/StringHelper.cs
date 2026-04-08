// Copyright © 2025-present yi-Xu-0100.
// This file is licensed under the MIT License. See LICENSE for details.

namespace Moyu.JsonExtensions.String;

/// <summary>
/// 提供字符串操作的辅助方法。
/// </summary>
public static class StringHelper
{
    /// <summary>
    /// 将集合中的元素转换为字符串，并使用指定的分隔符连接这些字符串。
    /// </summary>
    /// <typeparam name="T">集合中元素的类型。</typeparam>
    /// <param name="ts">要转换为字符串的集合。</param>
    /// <param name="func">用于转换集合中每个元素的转换函数。</param>
    /// <param name="separator">用于分隔元素的分隔符，默认为逗号（`,`）。</param>
    /// <returns>返回一个由指定分隔符连接的字符串。</returns>
    public static string ToString<T>(this IEnumerable<T> ts, Func<T, string?> func, string separator = ",")
    {
        return string.Join(separator, ts.Select(func));
    }
}
