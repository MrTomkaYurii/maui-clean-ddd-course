namespace Todo.Core;

/// <summary>Запис, який або вдався цілком, або не торкнувся старого файлу.</summary>
public static class SafeFile
{
    public static void Replace(string path, string text)
    {
        var next = path + ".new";
        File.WriteAllText(next, text);
        if (File.Exists(path))
        {
            File.Copy(path, path + ".bak", overwrite: true);
        }

        File.Move(next, path, overwrite: true);
    }
}
