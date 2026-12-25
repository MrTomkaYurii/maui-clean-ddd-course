namespace Library;

public static class Integrity
{
    public static void Run(TextWriter output)
    {
        using var db = new Db();
        output.WriteLine("видати неіснуючу книжку:  " + db.Try("INSERT INTO Loans VALUES (9, 77, 1, '2027-02-01', NULL)"));
        output.WriteLine("вилучити читача з боргом: " + db.Try("DELETE FROM Readers WHERE Id = 1"));
        output.WriteLine("повторити ключ:           " + db.Try("INSERT INTO Books VALUES (1, 'Енеїда', 1798)"));
        output.WriteLine("книжка без назви:         " + db.Try("INSERT INTO Books VALUES (5, NULL, 1798)"));
        output.WriteLine("книжка 1200 року:         " + db.Try("INSERT INTO Books VALUES (5, 'Літопис', 1200)"));
        output.WriteLine("другий такий телефон:     " + db.Try("INSERT INTO Readers VALUES (4, 'Іван', '0501112233')"));
    }
}
