-- Подивитися на базу застосунку очима SQL (лекція 5, крок 5.5).
-- sqlite3 gymbooking.db3 < look.sql
.mode box

-- 1. Скільки людей записано на найближчі заняття
SELECT s.Title AS "Заняття",
       datetime(s.Start / 10000000 - 62135596800, 'unixepoch', 'localtime') AS "Початок",
       s.Capacity AS "Місць",
       count(b.Id) AS "Записано"
FROM ClassSessions s
LEFT JOIN Bookings b ON b.ClassSessionId = s.Id AND b.Status = 'Active'
GROUP BY s.Id
ORDER BY s.Start
LIMIT 5;

-- 2. Хто саме записаний на повне заняття
SELECT m.Name AS "Клієнт", b.Status AS "Стан"
FROM Bookings b
JOIN Members m ON m.Id = b.MemberId
JOIN ClassSessions s ON s.Id = b.ClassSessionId
WHERE s.Title = 'Пілатес' AND s.Capacity = 4
ORDER BY m.SortKey;

-- 3. Чи користується розклад індексом
EXPLAIN QUERY PLAN
SELECT * FROM ClassSessions WHERE Start >= 0 ORDER BY Start;
