namespace GymBooking.Screens.Lab.Step8;

/// <summary>Помилка сценарію: код для програми і повідомлення для людини.</summary>
public sealed record Error(string Code, string Message);

/// <summary>Форма реєстрації, зведена до суті: куди поставити повідомлення.</summary>
public sealed class RegisterForm
{
    private static readonly Dictionary<string, string> FieldByCode = new()
    {
        ["Membership.Name"] = "Ім'я",
        ["Membership.Phone"] = "Телефон",
        ["BR-13"] = "Телефон",
    };

    public Dictionary<string, string> FieldErrors { get; } = [];

    public string? FormError { get; private set; }

    public void Show(Error error)
    {
        if (FieldByCode.TryGetValue(error.Code, out var field))
        {
            FieldErrors[field] = error.Message;
        }
        else
        {
            FormError = error.Message;                 // нового коду не знаємо, але не мовчимо
        }
    }
}

public class FieldErrorTests
{
    [Theory]
    [InlineData("Membership.Name", "Ім'я")]
    [InlineData("Membership.Phone", "Телефон")]
    [InlineData("BR-13", "Телефон")]
    public void Known_code_goes_next_to_its_field(string code, string field)
    {
        var form = new RegisterForm();

        form.Show(new Error(code, "пояснення"));

        form.FieldErrors.ShouldContainKeyAndValue(field, "пояснення");
        form.FormError.ShouldBeNull();
    }

    [Fact]
    public void Unknown_code_is_shown_above_the_button()
    {
        var form = new RegisterForm();

        form.Show(new Error("BR-99", "Правило, якого форма ще не знає."));

        form.FieldErrors.ShouldBeEmpty();
        form.FormError.ShouldBe("Правило, якого форма ще не знає.");
    }
}
