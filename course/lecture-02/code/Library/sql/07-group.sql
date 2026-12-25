SELECT Readers.Name, COUNT(Loans.Id) AS Taken
FROM Readers
LEFT JOIN Loans ON Loans.ReaderId = Readers.Id
GROUP BY Readers.Id
ORDER BY Taken DESC;
