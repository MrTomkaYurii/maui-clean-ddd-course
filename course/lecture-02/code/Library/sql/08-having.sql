SELECT Books.Title, COUNT(*) AS Authors
FROM Books
JOIN BookAuthors ON BookAuthors.BookId = Books.Id
GROUP BY Books.Id
HAVING COUNT(*) > 1;
