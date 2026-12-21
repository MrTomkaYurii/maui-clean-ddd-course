namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Маркер доменної події: факт, що вже стався в домені і має значення для експертів.
/// Назву події дають у минулому часі мовою свого контексту (MemberBooked, VisitConsumed).
/// </summary>
public interface IDomainEvent;
