# Moyu.StructExtensions

> 莫语 .net 数据扩展集. 憋说话, 用就完了!

提供泛型深拷贝接口与数学工具，用于类型安全的对象克隆和数值计算。

## 安装

```bash
dotnet add package Moyu.StructExtensions
```

## ICloneable\<T\> — 泛型深拷贝接口

`Moyu.StructExtensions.Interface.ICloneable<out T>` 定义了 `T Clone()`。`out` 表示协变：对于引用类型，若 `Dog` 继承 `Animal`，则 `ICloneable<Dog>` 可赋给 `ICloneable<Animal>`。它不同于返回 `object` 的 `System.ICloneable`。

## 克隆包含引用成员的对象

集合扩展在 `Moyu.StructExtensions` 下。下面的例子复制了列表和订单；订单里的字符串不可变，所以复制 `Items` 列表就足够了。

```csharp
using Moyu.StructExtensions;
using Moyu.StructExtensions.Interface;

var orders = new List<Order> { new() { Id = "001", Items = ["A", "B"] } };
var copy = orders.Clone();
copy[0].Items.Add("C");
Console.WriteLine(orders[0].Items.Count); // 2
Console.WriteLine(copy[0].Items.Count);   // 3

public sealed class Order : ICloneable<Order>
{
    public string Id { get; init; } = "";
    public List<string> Items { get; init; } = [];

    public Order Clone() => new() { Id = Id, Items = [.. Items] };
}
```

如果 `Items` 中放的是可变对象，`[.. Items]` 仍会共享元素。是否深拷贝取决于你实现的 `Clone()`，接口不会自动复制对象图。

## 支持的集合

`List<T>`、`HashSet<T>`、`ObservableCollection<T>`、`Queue<T>`、`Stack<T>`、`SortedSet<T>` 均提供 `Clone()` 扩展。元素需要实现 `ICloneable<T>`。`Dictionary<TKey, TValue>` 要求键和值分别实现对应的克隆接口，会同时克隆键和值。

## MathHelper — 浮点数比较

`float` 和 `double` 都支持 `IsEqual` 和 `Sign`。请传入正的绝对容差 `epsilon`，且与待比较的值使用相同单位。

```csharp
using Moyu.StructExtensions;

double delta = 0.0001;
Console.WriteLine(delta.IsEqual(0.0, 0.001)); // True
Console.WriteLine(delta.Sign(0.001));         // 0
Console.WriteLine(delta.Sign(0.0001));        // 1
```

比较使用严格小于：`|a - b| < epsilon` 才视为相等，`|value| < epsilon` 时 `Sign` 返回 0，超出或等于容差时按正负返回 1 或 -1。
