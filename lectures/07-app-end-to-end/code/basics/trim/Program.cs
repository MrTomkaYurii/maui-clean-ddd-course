// Той самий код поводиться по-різному до і після вилучення невикористаного коду.
// Клас WelcomeReport ніхто не створює через new: його шукають за назвою з аргументів або введення.
var name = args.Length > 0 ? args[0] : Console.ReadLine() ?? "";
var type = Type.GetType(name);
Console.WriteLine(type is null
    ? $"Тип {name} не знайдено"
    : ((IReport)Activator.CreateInstance(type)!).Text());

public interface IReport
{
    string Text();
}

public sealed class WelcomeReport : IReport
{
    public string Text() => "Студія відчинена, занять сьогодні: 3";
}
