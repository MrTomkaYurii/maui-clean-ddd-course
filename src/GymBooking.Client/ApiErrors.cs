using GymBooking.Domain.SharedKernel;

namespace GymBooking.Client;

/// <summary>Чого не може сказати домен: помилки дороги до сервера, а не правил студії.</summary>
public static class ApiErrors
{
    /// <summary>Запит не дійшов. Повторити можна сміливо.</summary>
    public static readonly Error Offline = new(
        "Network.Offline",
        "Немає зв'язку із сервером студії. Перевірте інтернет і спробуйте ще раз.");

    /// <summary>Запит міг дійти, а відповідь загубилася. Повторювати наосліп небезпечно.</summary>
    public static readonly Error Unknown = new(
        "Network.Unknown",
        "Відповідь не надійшла, і дія могла виконатися. Оновіть екран, перш ніж повторити.");

    public static readonly Error Server = new(
        "Network.Server",
        "Сервер студії не зміг виконати запит. Спробуйте за кілька хвилин.");

    public static readonly Error SignedOut = new(
        "Auth.SignedOut", "Вхід застарів. Увійдіть ще раз.");

    public static readonly Error Forbidden = new(
        "Auth.Forbidden", "Це доступно лише адміністраторові.");
}
