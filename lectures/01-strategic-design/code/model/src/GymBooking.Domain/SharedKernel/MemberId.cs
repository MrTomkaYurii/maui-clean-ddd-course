namespace GymBooking.Domain.SharedKernel;

/// <summary>Хто це. Єдине, що Розклад і Абонементи знають про людину однаково.</summary>
public readonly record struct MemberId(long Value);
