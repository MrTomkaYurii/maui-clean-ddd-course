SELECT Readers.Name, Books.Title, Loans.TakenOn
FROM Loans
JOIN Readers ON Readers.Id = Loans.ReaderId
JOIN Books   ON Books.Id = Loans.BookId
WHERE Loans.ReturnedOn IS NULL;
