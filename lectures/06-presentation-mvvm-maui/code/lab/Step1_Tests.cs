namespace GymBooking.Screens.Lab.Step1;

public class NotificationTests
{
    [Fact]
    public void Silent_card_leaves_the_old_text_on_the_screen()
    {
        var card = new SilentCard();
        var label = new TinyLabel(card, nameof(card.FreeText));

        card.Book();

        card.FreeText.ShouldBe("Вільно: 0");     // дані правильні
        label.Text.ShouldBe("Вільно: 1");        // а на екрані старий напис
    }

    [Fact]
    public void Card_with_notification_updates_the_label()
    {
        var card = new CardByHand();
        var label = new TinyLabel(card, nameof(card.FreeText));

        card.Book();

        label.Text.ShouldBe("Вільно: 0");
        label.Reads.ShouldBe(2);                 // перше читання і рівно одне після зміни
    }

    [Fact]
    public void Changing_the_field_directly_is_silent()
    {
        var card = new CardByHand();
        var label = new TinyLabel(card, nameof(card.FreeText));

        card.BookAndForget();

        card.FreeText.ShouldBe("Вільно: 0");
        label.Text.ShouldBe("Вільно: 1");
    }
}
