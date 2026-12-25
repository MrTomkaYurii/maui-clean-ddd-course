namespace Cafe.Pages;

public partial class DialogsPage : ContentPage
{
    public DialogsPage()
    {
        InitializeComponent();
    }

    private async void OnCancel(object? sender, EventArgs e)
    {
        var yes = await DisplayAlertAsync("Скасувати замовлення?", "Каву вже почали готувати.",
            accept: "Скасувати", cancel: "Лишити");
        Answer.Text = yes ? "Скасовано" : "Лишили";
    }

    private async void OnPay(object? sender, EventArgs e) =>
        Answer.Text = await DisplayActionSheetAsync("Як оплатити?", cancel: "Назад", destruction: null,
            "Карткою", "Готівкою", "Бонусами");

    private async void OnName(object? sender, EventArgs e) =>
        Answer.Text = await DisplayPromptAsync("Ім'я на чашці", "Його вигукне бариста",
            accept: "Готово", cancel: "Без імені", maxLength: 12);
}
