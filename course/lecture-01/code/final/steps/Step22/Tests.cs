namespace GymBooking.Steps.Step22;

public class Step22Tests
{
    [Fact]
    public void Two_namesakes_are_one_person_when_compared_by_fields()
    {
        var older = new ClientByFields("Олександр Бойко", "рецепція");
        var younger = new ClientByFields("Олександр Бойко", "рецепція");

        older.ShouldBe(younger);   // двоє людей злилися в одну
    }

    [Fact]
    public void One_person_is_two_when_the_phone_changes()
    {
        var before = new ClientByFields("Олена Шевчук", "067 111 22 33");
        var after = before with { Phone = "050 444 55 66" };

        after.ShouldNotBe(before);   // та сама Олена стала іншою
    }

    [Fact]
    public void One_client_loaded_twice_is_two_when_compared_by_reference()
    {
        var id = Guid.NewGuid();
        var fromSchedule = new ClientByReference(id, "Олена");
        var fromList = new ClientByReference(id, "Олена");

        fromSchedule.Equals(fromList).ShouldBeFalse();
        new HashSet<ClientByReference> { fromSchedule, fromList }.Count.ShouldBe(2);
    }

    [Fact]
    public void Entity_is_the_same_while_its_id_is_the_same()
    {
        var id = MemberId.New();
        var before = new Client(id, "Олена Шевчук", "067 111 22 33");
        var after = new Client(id, "Олена Шевчук", "067 111 22 33");
        after.ChangePhone("050 444 55 66");

        after.ShouldBe(before);
        new HashSet<Client> { before, after }.Count.ShouldBe(1);
    }

    [Fact]
    public void Namesakes_stay_two_people()
    {
        var older = new Client(MemberId.New(), "Олександр Бойко", "рецепція");
        var younger = new Client(MemberId.New(), "Олександр Бойко", "рецепція");

        older.ShouldNotBe(younger);
    }
}
