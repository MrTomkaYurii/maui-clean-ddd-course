using StorageLab;

// dotnet run --project lab            усі кроки
// dotnet run --project lab -- 3       лише крок 3
// dotnet run --project lab -- save    усі кроки, вивід записується в output/*.txt
var steps = new (string Name, Func<TextWriter, Task> Run)[]
{
    ("1", w => { Step1.Run(w); return Task.CompletedTask; }),
    ("2", w => { Step2.Run(w); return Task.CompletedTask; }),
    ("2b", w => { Step2b.Run(w); return Task.CompletedTask; }),
    ("3", w => { Step3.Run(w); return Task.CompletedTask; }),
    ("4", Step4.RunAsync),
    ("4b", Step4b.RunAsync),
    ("4c", Step4c.RunAsync),
    ("5", Step5.RunAsync),
    ("5b", Step5b.RunAsync),
    ("6", Step6.RunAsync),
    ("7", Step7.RunAsync),
    ("8", Step8.RunAsync),
    ("8b", Step8b.RunAsync),
    ("9", Step9.RunAsync),
    ("9b", Step9b.RunAsync),
};

Console.OutputEncoding = System.Text.Encoding.UTF8;
var save = args is ["save", ..];
foreach (var (name, run) in steps.Where(s => save || args.Length == 0 || args.Contains(s.Name)))
{
    using var text = new StringWriter { NewLine = "\n" };
    await run(text);
    Console.WriteLine($"===== Крок {name}\n{text}");
    if (save)
    {
        var folder = args.Length > 1 ? args[1] : "output";
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, $"step{name}.txt"), text.ToString().TrimEnd() + "\n");
    }
}
