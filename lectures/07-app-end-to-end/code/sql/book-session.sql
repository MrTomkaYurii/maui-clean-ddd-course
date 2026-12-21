-- 1–3. Агрегат ClassSession: заняття, записи, лист очікування (AsSplitQuery)
SELECT "c"."Id", ..., "c"."Version" FROM "ClassSessions" AS "c" WHERE "c"."Id" = @id LIMIT 2;
SELECT "b"."Id", ... FROM (SELECT "c"."Id" FROM "ClassSessions" AS "c" WHERE "c"."Id" = @id LIMIT 1) AS "c0"
INNER JOIN "Bookings" AS "b" ON "c0"."Id" = "b"."ClassSessionId";
SELECT "w"."Id", ... FROM (...) AS "c1" INNER JOIN "WaitlistEntries" AS "w" ON ... ORDER BY "w"."Position";
-- 4–5. Шлюз абонементів: клієнт і його абонементи
SELECT "m"."Id", "m"."Name", ... FROM "Members" AS "m" WHERE "m"."Id" = @id LIMIT 2;
SELECT "m"."Id", "m"."RemainingVisits", ... FROM "Memberships" AS "m" WHERE "m"."MemberId" = @memberId;
-- 6–8. Одна транзакція
INSERT INTO "Bookings" ("Id", "BookedAt", "ClassSessionId", "ClosedAt", "MemberId", "Status") VALUES (...);
UPDATE "ClassSessions" SET "Version" = @p0 WHERE "Id" = @p1 AND "Version" = @p2 RETURNING 1;
INSERT INTO "OutboxMessages" ("Id", "Attempts", "Error", "OccurredAt", "Payload", "ProcessedAt", "Type") VALUES (...);
-- 9. Після фіксації: подію доставлено
UPDATE "OutboxMessages" AS "o" SET "ProcessedAt" = @p, "Attempts" = "o"."Attempts" + 1, "Error" = NULL
WHERE "o"."Id" = @messageId;
