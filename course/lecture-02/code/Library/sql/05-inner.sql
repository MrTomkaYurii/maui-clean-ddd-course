SELECT Readers.Name, Loans.BookId
FROM Readers
JOIN Loans ON Loans.ReaderId = Readers.Id;
