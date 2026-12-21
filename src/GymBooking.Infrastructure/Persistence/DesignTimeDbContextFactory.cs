using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// Фабрика для інструментів EF Core (<c>dotnet ef migrations add</c>). Інструменту потрібен
/// екземпляр контексту, а застосунок MAUI запустити на машині розробника для цього не можна:
/// він збирається під Android чи iOS. Тому контекст для часу проєктування створюється тут напряму.
/// Файл бази, вказаний нижче, інструмент не відкриває: для генерації міграції достатньо моделі.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<GymBookingDbContext>
{
    public GymBookingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<GymBookingDbContext>()
            .UseSqlite("Data Source=gymbooking-design.db3")
            .Options;
        return new GymBookingDbContext(options);
    }
}
