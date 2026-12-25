// Той самий код поводиться по-різному до і після вилучення невикористаного коду.
// Клас MorningReport ніхто не створює через new: його шукають за назвою.
var name = args.Length > 0 ? args[0] : Console.ReadLine() ?? "";
var type = Type.GetType(name);
Console.WriteLine(type is null
    ? $"Тип {name} не знайдено"
    : ((IReport)Activator.CreateInstance(type)!).Text());

public interface IReport
{
    string Text();
}

public sealed class MorningReport : IReport
{
    public string Text() => "Доброго ранку! Справ на сьогодні: 3";
}
