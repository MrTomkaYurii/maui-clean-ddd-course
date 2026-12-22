using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Membership;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace StorageLab;

/// <summary>Дві реєстрації з одним телефоном: спершу одна за одною, потім навперемін.</summary>
public static class Step8b
{
    public static async Task RunAsync(TextWriter console)
    {
        ArgumentNullException.ThrowIfNull(console);
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        await app.MemberAsync("Олена Шевчук", 1);
        try
        {
            await app.MemberAsync("Олена Ш.", 1);
        }
        catch (InvalidOperationException ex)
        {
            console.WriteLine($"одна за одною: {ex.Message}");
        }

        var conflict = await InParallelAsync(app);
        var inner = (SqliteException)conflict.InnerException!.InnerException!;
        console.WriteLine($"одночасно:     {conflict.Message}");
        console.WriteLine($"  під ним:     {conflict.InnerException.GetType().Name}");
        console.WriteLine($"  ще глибше:   {inner.GetType().Name}, код {inner.SqliteExtendedErrorCode}: {inner.Message}");
    }

    public static async Task<ConcurrencyConflictException> InParallelAsync(LabApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        await using var first = app.NewScope();
        await using var second = app.NewScope();
        var phone = PhoneNumber.Create("+380671234567").Value;
        foreach (var scope in new[] { first, second })
        {
            var members = scope.ServiceProvider.GetRequiredService<IMemberRepository>();
            if (await members.GetByPhoneAsync(phone) is null)      // обидва бачать, що телефон вільний
            {
                members.Add(Member.Register(PersonName.Create("Ігор Мельник").Value, phone, app.Clock.GetUtcNow()));
            }
        }

        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        try
        {
            await second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }
        catch (ConcurrencyConflictException ex)
        {
            return ex;
        }

        throw new InvalidOperationException("Індекс не спрацював");
    }
}
