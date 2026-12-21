Console.OutputEncoding = System.Text.Encoding.UTF8;
Run("1.4 Інверсія залежностей", Basics.Step14.Demo.Run);
Run("1.5 Порт і адаптери", Basics.Step15.Demo.Run);
Run("1.6 Корінь композиції", Basics.Step16.Demo.Run);
Run("1.7 Сторож правил", Basics.Step17.Demo.Run);

static void Run(string title, Action demo)
{
    Console.WriteLine(title);
    demo();
}

public static class Check
{
    public static void That(bool condition, string what)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"Не виконано: {what}");
        }

        Console.WriteLine($"  ok {what}");
    }
}
