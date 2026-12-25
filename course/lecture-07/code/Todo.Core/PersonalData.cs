namespace Todo.Core;

/// <summary>Право на копію і право на забуття: дві дії над тими самими файлами.</summary>
public sealed class PersonalData(string folder)
{
    private string Current => Path.Combine(folder, "todo.json");

    /// <summary>Копія для людини: лише те, що вона сама записала.</summary>
    public string Export() => File.Exists(Current) ? File.ReadAllText(Current) : "[]";

    /// <summary>Стерти все: і файл, і його резервну копію, і недописаний хвіст.</summary>
    public void Erase()
    {
        foreach (var file in Directory.EnumerateFiles(folder, "todo.json*"))
        {
            File.Delete(file);
        }
    }
}
