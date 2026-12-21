namespace CourseChecks;

/// <summary>
/// Передумови самої перевірки: корінь репозиторію, назва продукту, файл порогів.
/// Цей тест належить до кожної лаби, бо без нього решта перевірок не має сенсу.
/// </summary>
public sealed class SetupChecks
{
    [Fact]
    [Trait("Lab", "1")] [Trait("Lab", "2")] [Trait("Lab", "3")] [Trait("Lab", "4")]
    [Trait("Lab", "5")] [Trait("Lab", "6")] [Trait("Lab", "7")] [Trait("Lab", "8")]
    [UpTo(1)]
    public void Знайдено_репозиторій_продукт_і_коректні_пороги()
    {
        var root = Repo.Root;
        var product = Repo.Product;
        TestContext.Current.SendDiagnosticMessage($"CourseChecks: корінь {root}, продукт {product}");

        Fail.IfAny(Thresholds.Problems(), "Файл checks/thresholds.json містить помилки (див. README перевірки, розділ «Пороги»):");

        foreach (var (key, value) in Thresholds.Overridden())
        {
            TestContext.Current.SendDiagnosticMessage($"Поріг змінено викладачем: {key} = {value} (типово {Thresholds.Defaults.GetValueOrDefault(key)})");
        }
    }
}
