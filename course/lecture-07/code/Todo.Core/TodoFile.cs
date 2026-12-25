using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Todo.Core;

/// <summary>Файл зі справами. Версія 1.0 писала голий масив, версія 2.0 пише номер формату поруч.</summary>
public static class TodoFile
{
    public const int CurrentFormat = 2;

    private static readonly JsonSerializerOptions Json = new()
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static IReadOnlyList<TodoItem> Read(string text)
    {
        var root = JsonNode.Parse(text)!;
        var format = root is JsonArray ? 1 : root["format"]!.GetValue<int>();
        if (format > CurrentFormat)
        {
            throw new NewerFormatException(format);
        }

        var items = format == 1 ? Upgrade1To2(root.AsArray()) : root["items"]!.AsArray();
        return items.Deserialize<List<TodoItem>>(Json)!;
    }

    public static string Write(IReadOnlyList<TodoItem> items) =>
        JsonSerializer.Serialize(new { format = CurrentFormat, items }, Json);

    /// <summary>Версія 1.0 позначала важливе знаком оклику на початку назви.</summary>
    private static JsonArray Upgrade1To2(JsonArray items)
    {
        foreach (var item in items)
        {
            var title = item!["Title"]!.GetValue<string>();
            if (title.StartsWith('!'))
            {
                item["Title"] = title.TrimStart('!', ' ');
                item["Priority"] = nameof(Priority.High);
            }
        }

        return items;
    }
}

/// <summary>Файл записала новіша програма. Краще не відкрити, ніж зіпсувати.</summary>
public sealed class NewerFormatException(int format)
    : IOException($"Файл має формат {format}, ця програма знає лише {TodoFile.CurrentFormat}.");
