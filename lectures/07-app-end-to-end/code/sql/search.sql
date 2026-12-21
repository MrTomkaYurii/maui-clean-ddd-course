SELECT "m"."Id", "m"."Name", "m"."Phone"
FROM "Members" AS "m"
WHERE instr("m"."SearchKey", @term) > 0
ORDER BY "m"."SortKey", "m"."Id"
LIMIT @limit;
