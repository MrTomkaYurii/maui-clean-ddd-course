using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>Одне запитання Розкладу до Абонементів, поставлене мовою Розкладу.</summary>
public interface IMembershipGateway
{
    bool CanAttend(MemberId member, DateOnly sessionDate);
}
