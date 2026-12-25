INSERT INTO Readers (Id, Name, Phone) VALUES
    (1, 'Ганна Лисенко', '0501112233'),
    (2, 'Петро Коваль',  '0672223344'),
    (3, 'Софія Мороз',   NULL);

INSERT INTO Books (Id, Title, Year) VALUES
    (1, 'Кобзар', 1840),
    (2, 'Лісова пісня', 1911),
    (3, 'Тигролови', 1944),
    (4, 'Дванадцять стільців', 1928);

INSERT INTO Authors (Id, Name) VALUES
    (1, 'Тарас Шевченко'), (2, 'Леся Українка'), (3, 'Іван Багряний'),
    (4, 'Ілля Ільф'), (5, 'Євген Петров');

INSERT INTO BookAuthors (BookId, AuthorId) VALUES (1, 1), (2, 2), (3, 3), (4, 4), (4, 5);

INSERT INTO Loans (Id, BookId, ReaderId, TakenOn, ReturnedOn) VALUES
    (1, 1, 1, '2027-01-11', '2027-01-20'),
    (2, 2, 1, '2027-01-20', NULL),
    (3, 1, 2, '2027-01-21', NULL),
    (4, 3, 2, '2027-01-05', '2027-01-19');
