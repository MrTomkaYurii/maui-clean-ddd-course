namespace Shop.Demos;

/// <summary>Маленька вихідна скринька: подія лежить поруч із замовленням, доки її не доставлено.</summary>
public sealed class Outbox(ICollection<string> warehouse)
{
    private sealed class Row(string text) { public string Text => text; public bool Sent { get; set; } }

    private readonly List<string> _orders = [];
    private readonly List<Row> _rows = [];

    /// <summary>Одна транзакція: або обидва рядки, або жодного.</summary>
    public void Save(string order)
    {
        _orders.Add(order);
        _rows.Add(new Row($"зібрати {order}"));
    }

    /// <param name="crashBeforeMark">Світло зникає після доставки, але до позначки «надіслано».</param>
    public void Deliver(bool crashBeforeMark = false)
    {
        foreach (var row in _rows.Where(r => !r.Sent))
        {
            warehouse.Add(row.Text);
            if (crashBeforeMark) return;
            row.Sent = true;
        }
    }

    public static void Run()
    {
        var naive = new List<string>();       // склад без пам'яті: збирає кожне повідомлення
        var careful = new HashSet<string>();  // склад, який пам'ятає, що вже збирав
        foreach (var (name, warehouse) in new (string, ICollection<string>)[] { ("звичайний", naive), ("ідемпотентний", careful) })
        {
            var outbox = new Outbox(warehouse);
            outbox.Save("замовлення 17");
            outbox.Deliver(crashBeforeMark: true);
            outbox.Deliver();                  // після ввімкнення світла
            outbox.Deliver();                  // і ще раз за хвилину
            Console.WriteLine($"{name} склад зібрав коробок: {warehouse.Count}");
        }
    }
}
