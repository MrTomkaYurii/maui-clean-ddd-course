namespace Shop.Solid;

/// <summary>Обіцянка: після Put(x) товар x лежить у кошику.</summary>
public interface ICart
{
    void Put(string item);
    IReadOnlyCollection<string> Items { get; }
}

public sealed class Cart : ICart
{
    private readonly List<string> _items = [];
    public void Put(string item) => _items.Add(item);
    public IReadOnlyCollection<string> Items => _items;
}

/// <summary>Підписано той самий інтерфейс, а обіцянку порушено: зайве мовчки зникає.</summary>
public sealed class SmallCart : ICart
{
    private readonly List<string> _items = [];
    public void Put(string item) { if (_items.Count < 2) _items.Add(item); }
    public IReadOnlyCollection<string> Items => _items;
}
