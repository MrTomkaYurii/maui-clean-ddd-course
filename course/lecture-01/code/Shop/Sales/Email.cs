using Shop.Common;

namespace Shop.Sales;

public sealed record Email
{
    public string Value { get; }

    private Email(string value) => Value = value;

    public static Result<Email> Create(string? text)
    {
        var value = (text ?? "").Trim().ToLowerInvariant();
        var at = value.IndexOf('@');

        return at > 0 && at < value.Length - 1
            ? Result<Email>.Success(new Email(value))
            : Result<Email>.Failure(new Error("Email.Invalid", "Адреса має вигляд ім'я@домен"));
    }
}
