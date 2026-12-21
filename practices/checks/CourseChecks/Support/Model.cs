using System.Reflection;
using System.Runtime.CompilerServices;

namespace CourseChecks.Support;

/// <summary>
/// Пошук будівельних блоків моделі за конвенціями FRAME §4.1 — за НАЗВОЮ базового типу
/// або інтерфейсу, у будь-якому просторі імен, без огляду на кількість параметрів-типів.
/// </summary>
public static class Names
{
    /// <summary>Назва типу без `1 (Entity`1 → Entity).</summary>
    public static string Bare(Type t)
    {
        var name = t.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        return tick < 0 ? name : name[..tick];
    }

    public static Type? FindBase(Type t, string name)
    {
        for (var b = t.BaseType; b is not null; b = b.BaseType)
        {
            if (Bare(b) == name)
            {
                return b;
            }
        }

        return null;
    }

    public static bool DerivesFrom(Type t, string name) => FindBase(t, name) is not null;

    public static IEnumerable<Type> InterfacesNamed(Type t, string name)
    {
        Type[] interfaces;
        try
        {
            interfaces = t.GetInterfaces();
        }
        catch (Exception)
        {
            return [];
        }

        return interfaces.Where(i => Bare(i) == name);
    }

    public static bool Implements(Type t, string name) => InterfacesNamed(t, name).Any();

    public static bool IsStatic(Type t) => t.IsAbstract && t.IsSealed;

    public static bool IsConcreteClass(Type t) => t.IsClass && !t.IsAbstract && !t.IsGenericTypeDefinition;

    /// <summary>record або record struct: компілятор генерує PrintMembers (і &lt;Clone&gt;$ для класів).</summary>
    public static bool IsRecord(Type t) =>
        t.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Any(m => m.Name == "<Clone>$" ||
                      (m.Name == "PrintMembers" && m.GetCustomAttribute<CompilerGeneratedAttribute>() is not null));

    /// <summary>Усі типи, що трапляються в типі (аргументи generic, елементи масивів, Nullable).</summary>
    public static IEnumerable<Type> Flatten(Type t)
    {
        yield return t;
        if (t.HasElementType && t.GetElementType() is { } element)
        {
            foreach (var inner in Flatten(element))
            {
                yield return inner;
            }
        }

        if (t.IsGenericType)
        {
            foreach (var arg in t.GetGenericArguments())
            {
                foreach (var inner in Flatten(arg))
                {
                    yield return inner;
                }
            }
        }
    }

    public static string Short(Type t) => t.IsGenericType
        ? $"{Bare(t)}<{string.Join(", ", t.GetGenericArguments().Select(Short))}>"
        : t.Name;
}

/// <summary>Класифікація типів доменного шару студента.</summary>
public sealed class DomainModel
{
    private DomainModel(Assembly assembly)
    {
        Assembly = assembly;
        Types = Repo.TypesOf(assembly);

        Entities = Types.Where(t => Names.IsConcreteClass(t) &&
                                    (Names.DerivesFrom(t, "Entity") || Names.DerivesFrom(t, "AggregateRoot"))).ToList();
        Aggregates = Entities.Where(t => Names.DerivesFrom(t, "AggregateRoot")).ToList();
        DomainEvents = Types.Where(t => !t.IsAbstract && !t.IsInterface && !t.IsGenericTypeDefinition &&
                                        Names.Implements(t, "IDomainEvent")).ToList();

        StrongIds = Types.Where(t => t.IsValueType && !t.IsEnum && t.Name.EndsWith("Id", StringComparison.Ordinal) &&
                                     t.Name.Length > 2 && Names.IsRecord(t))
            .Union(Entities.Select(IdTypeOf).Where(id => id is { IsValueType: true, IsPrimitive: false } && id != typeof(Guid))!)
            .Where(t => t is not null && t.Assembly == assembly)
            .Distinct()
            .ToList()!;

        ValueObjects = Types.Where(IsValueObjectCandidate).ToList();
        ValueObjectsWithFactory = ValueObjects.Where(HasResultFactory).ToList();

        ErrorType = Types.FirstOrDefault(t => t.Name == "Error" && !t.IsGenericType);
        ResultTypes = Types.Where(t => Names.Bare(t) == "Result").ToList();
    }

    public Assembly Assembly { get; }

    public IReadOnlyList<Type> Types { get; }

    public IReadOnlyList<Type> Entities { get; }

    public IReadOnlyList<Type> Aggregates { get; }

    public IReadOnlyList<Type> DomainEvents { get; }

    public IReadOnlyList<Type> StrongIds { get; }

    public IReadOnlyList<Type> ValueObjects { get; }

    public IReadOnlyList<Type> ValueObjectsWithFactory { get; }

    public Type? ErrorType { get; }

    public IReadOnlyList<Type> ResultTypes { get; }

    private static readonly Dictionary<int, DomainModel> Cache = [];

    public static DomainModel Load(int lab)
    {
        lock (Cache)
        {
            var assembly = Repo.Require("Domain", lab);
            var key = assembly.GetHashCode();
            if (!Cache.TryGetValue(key, out var model))
            {
                model = new DomainModel(assembly);
                Cache[key] = model;
            }

            return model;
        }
    }

    /// <summary>Тип ідентифікатора сутності: аргумент Entity&lt;TId&gt; / AggregateRoot&lt;TId&gt;.</summary>
    public static Type? IdTypeOf(Type entity)
    {
        var baseType = Names.FindBase(entity, "AggregateRoot") ?? Names.FindBase(entity, "Entity");
        if (baseType is { IsGenericType: true })
        {
            return baseType.GetGenericArguments()[0];
        }

        return entity.GetProperty("Id", BindingFlags.Instance | BindingFlags.Public)?.PropertyType;
    }

    /// <summary>Простори імен контекстів: &lt;Product&gt;.Domain.&lt;X&gt;, крім SharedKernel та Integration/ACL.</summary>
    public IReadOnlyList<string> Contexts(string product)
    {
        var prefix = product + ".Domain.";
        return Types.Select(t => t.Namespace)
            .Where(ns => ns is not null && ns.StartsWith(prefix, StringComparison.Ordinal))
            .Select(ns => ns![prefix.Length..].Split('.')[0])
            .Where(c => !IsSharedOrIntegration(c))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(c => c, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Сегмент простору імен, якому дозволено знати про кілька контекстів.</summary>
    public static bool IsSharedOrIntegration(string segment) =>
        segment.Equals("SharedKernel", StringComparison.Ordinal) ||
        segment.Contains("Integration", StringComparison.OrdinalIgnoreCase) ||
        segment.Contains("AntiCorruption", StringComparison.OrdinalIgnoreCase) ||
        segment.Equals("Acl", StringComparison.OrdinalIgnoreCase);

    /// <summary>Відкриті сеттери (не init) у всіх типах Domain.</summary>
    public IReadOnlyList<string> PublicSetters()
    {
        var found = new List<string>();
        foreach (var t in Types)
        {
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                var setter = p.SetMethod;
                if (setter is not { IsPublic: true })
                {
                    continue;
                }

                var isInit = setter.ReturnParameter.GetRequiredCustomModifiers().Any(m => m.Name == "IsExternalInit");
                if (!isInit)
                {
                    found.Add($"{t.FullName}.{p.Name}");
                }
            }
        }

        return found;
    }

    /// <summary>Каталог помилок: статичні поля/властивості типу Error і статичні методи, що повертають Error.</summary>
    public IReadOnlyList<string> ErrorCatalogEntries()
    {
        if (ErrorType is null)
        {
            return [];
        }

        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var entries = new List<string>();
        foreach (var t in Types.Where(t => t != ErrorType))
        {
            entries.AddRange(t.GetFields(flags).Where(f => f.FieldType == ErrorType && !f.Name.Contains('<', StringComparison.Ordinal)).Select(f => $"{t.Name}.{f.Name}"));
            entries.AddRange(t.GetProperties(flags).Where(p => p.PropertyType == ErrorType).Select(p => $"{t.Name}.{p.Name}"));
            entries.AddRange(t.GetMethods(flags).Where(m => m.ReturnType == ErrorType && !m.IsSpecialName && !m.Name.Contains('<', StringComparison.Ordinal)).Select(m => $"{t.Name}.{m.Name}()"));
        }

        return entries.Distinct().ToList();
    }

    /// <summary>Агрегати, що містять дочірні сутності (поле, тип якого містить сутність, яка не є коренем).</summary>
    public IReadOnlyList<string> AggregatesWithChildren()
    {
        var childEntities = Entities.Except(Aggregates).ToHashSet();
        var result = new List<string>();
        foreach (var aggregate in Aggregates)
        {
            var children = new HashSet<string>();
            for (var t = aggregate; t is not null && t != typeof(object); t = t.BaseType)
            {
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    foreach (var inner in Names.Flatten(f.FieldType).Where(childEntities.Contains))
                    {
                        children.Add(inner.Name);
                    }
                }
            }

            if (children.Count > 0)
            {
                result.Add($"{aggregate.Name} ({string.Join(", ", children)})");
            }
        }

        return result;
    }

    private bool IsValueObjectCandidate(Type t)
    {
        if (t.IsInterface || t.IsEnum || t.IsAbstract || t.IsGenericTypeDefinition || Names.IsStatic(t))
        {
            return false;
        }

        if (!(Names.IsRecord(t) || Names.DerivesFrom(t, "ValueObject")))
        {
            return false;
        }

        if (Entities.Contains(t) || DomainEvents.Contains(t) || StrongIds.Contains(t) || typeof(Exception).IsAssignableFrom(t))
        {
            return false;
        }

        if (t.Name is "Error" || Names.Bare(t) == "Result" || Names.DerivesFrom(t, "Result"))
        {
            return false;
        }

        return t.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance) is null;
    }

    private static bool HasResultFactory(Type vo) =>
        vo.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Any(m => m.ReturnType.IsGenericType && Names.Bare(m.ReturnType) == "Result" &&
                      m.ReturnType.GetGenericArguments()[0] == vo);
}
