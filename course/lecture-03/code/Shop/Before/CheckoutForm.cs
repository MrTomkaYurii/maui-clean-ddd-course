using System.Globalization;

namespace Shop.Before;

/// <summary>Швидка версія: форма робить усе сама.</summary>
public sealed class CheckoutForm
{
    public string Message { get; private set; } = "";

    public void OnPayClicked(string customer, string cardNumber,
        Dictionary<string, (decimal Price, int Quantity)> cart)
    {
        if (cart.Count == 0) { Message = "Кошик порожній"; return; }

        var total = cart.Values.Sum(x => x.Price * x.Quantity);
        if (total > 2000) total *= 0.95m;                                   // знижка
        if (DateTime.Now.Hour is >= 22 or < 8) { Message = "Приймаємо з 8 до 22"; return; }

        var bank = new HttpClient { BaseAddress = new Uri("https://bank.example/") };
        var answer = bank.PostAsync($"pay?card={cardNumber}&sum={total}", null).Result;
        if (!answer.IsSuccessStatusCode) { Message = "Оплата не пройшла"; return; }

        File.AppendAllText("orders.csv",
            $"{customer};{total.ToString(CultureInfo.InvariantCulture)}\n");
        Message = $"Дякуємо! Сплачено {total} грн";
    }
}
