SELECT Readers.Name, Loans.BookId
FROM Readers
LEFT JOIN Loans ON Loans.ReaderId = Readers.Id;
