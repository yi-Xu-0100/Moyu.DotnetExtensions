# Moyu.JsonExtensions

> 莫语 .net Json 扩展集. 憋说话, 用就完了!

基于 System.Text.Json 的优雅 JSON 序列化/反序列化封装，预设多种常用配置选项。

## 安装

```bash
dotnet add package Moyu.JsonExtensions
```

## 初始化

一般应用不必额外初始化。如需自定义类型元数据，在首次序列化之前设置解析器，例如：

```csharp
using System.Text.Json.Serialization.Metadata;
using Moyu.JsonExtensions.STJ;

JsonHelper.InitJsonResolver(new DefaultJsonTypeInfoResolver());
```

> 请根据目标运行环境选择反射或源生成的类型元数据。设置解析器会清空预设缓存，但不会改变已取出的选项对象。

## JsonOptionType 预设选项

所有预设均使用 `JavaScriptEncoder.Create(UnicodeRanges.All)`，可以保留中文等字符。JSON 编码不能代替 HTML 上下文转义。

| 枚举值 | 缩进 | Enum 转字符串 | 序列化字段 | 典型场景 |
|--------|:----:|:------------:|:----------:|---------|
| `IndentEnc` | ✅ | ❌ | ❌ | 人类可读的调试输出 |
| `EncOnly` | ❌ | ❌ | ❌ | 最小化配置 |
| `EncFields` | ❌ | ❌ | ✅ | 需要序列化字段的场景 |
| `IndentEncEnumStr` | ✅ | ✅ | ❌ | 可读输出 + 枚举字符串 |
| `EncEnumStrFields` | ❌ | ✅ | ✅ | **默认选项**，适合大多数场景 |
| `IndentEncEnumStrFields` | ✅ | ✅ | ✅ | 完整功能 + 可读输出 |

**默认选项**：`EncEnumStrFields`（不缩进 + Enum 转字符串 + 序列化字段）。

## JsonHelper API

### 序列化为字符串

```csharp
string ToJson<T>(T obj, JsonOptionType optionType = JsonOptionType.EncEnumStrFields)
    where T : class

string ToJson<T>(T obj, JsonSerializerOptions options)
    where T : class
```

- 泛型 `T` 必须为引用类型（`class` 约束）
- 默认使用 `EncEnumStrFields` 选项

**示例**：

```csharp
var data = new { Name = "张三", Age = 30, Role = DayOfWeek.Friday };

var compact = JsonHelper.ToJson(data);
// {"Name":"张三","Age":30,"Role":"Friday"}

var readable = JsonHelper.ToJson(data, JsonOptionType.IndentEncEnumStrFields);
// {
//   "Name": "张三",
//   "Age": 30,
//   "Role": "Friday"
// }

var custom = JsonHelper.ToJson(data, JsonHelper.IndentEncOptions);
```

### 反序列化

```csharp
T? FromJson<T>(string json, JsonOptionType optionType = JsonOptionType.EncEnumStrFields)

T? FromJson<T>(string json, JsonSerializerOptions options)
```

- 返回 `T?`，JSON 的 `null` 可映射到可空类型；格式错误或类型不匹配通常抛出 `JsonException`
- 默认使用 `EncEnumStrFields` 选项

**示例**：

```csharp
var json = """{"Name":"张三","Age":30,"Role":"Friday"}""";

var data = JsonHelper.FromJson<UserData>(json);
var data2 = JsonHelper.FromJson<UserData>(json, JsonOptionType.IndentEncEnumStrFields);

public record UserData(string Name, int Age, DayOfWeek Role);
```

### 序列化为 JsonNode

```csharp
JsonNode? ToJsonNode(object obj, JsonOptionType optionType = JsonOptionType.EncEnumStrFields)

JsonNode? ToJsonNode(object obj, JsonSerializerOptions options)
```

- 参数类型为 `object`，无 `class` 约束
- 返回 `JsonNode?`，便于对 JSON 结构进行动态操作

**示例**：

```csharp
var node = JsonHelper.ToJsonNode(new { Name = "张三", Age = 30 });
var name = node?["Name"]?.GetValue<string>();
if (node is not null) node["Age"] = 31;
var modifiedJson = node?.ToJson();
```

### 预设选项属性

可以直接访问预设的 `JsonSerializerOptions` 实例：

```csharp
JsonHelper.IndentEncOptions
JsonHelper.EncOnlyOptions
JsonHelper.EncFieldsOptions
JsonHelper.IndentEncEnumStrOptions
JsonHelper.EncEnumStrFieldsOptions
JsonHelper.IndentEncEnumStrFieldsOptions
```

这些属性内部通过 `ConcurrentDictionary` 缓存，多次访问返回同一实例。

## StringHelper 扩展方法

`StringHelper` 提供了一个对 `IEnumerable<T>` 的扩展方法，用于将集合元素拼接为字符串：

```csharp
string ToString<T>(this IEnumerable<T> ts, Func<T, string?> func, string separator = ",")
```

**示例**：

```csharp
using Moyu.JsonExtensions.String;

var ids = new[] { 1, 2, 3 };

var result1 = ids.ToString(x => x.ToString());
// "1,2,3"

var result2 = ids.ToString(x => $"#{x}", " | ");
// "#1 | #2 | #3"

var users = new[] { new { Name = "Alice" }, new { Name = "Bob" } };
var names = users.ToString(u => u.Name, "; ");
// "Alice; Bob"
```

## 注意事项

- `ToJson<T>` 的泛型约束为 `class`，如需序列化值类型请使用 `ToJsonNode`
- `InitJsonResolver` 会清空内部缓存，调用后所有预设选项将重新创建
- 不要修改共享的预设选项；需要自定义时先复制为新的 `JsonSerializerOptions`
