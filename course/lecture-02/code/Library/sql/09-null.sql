SELECT
    (SELECT COUNT(*) FROM Readers WHERE Phone = NULL)  AS "= NULL",
    (SELECT COUNT(*) FROM Readers WHERE Phone IS NULL) AS "IS NULL",
    (SELECT COUNT(*) FROM Readers WHERE Phone <> '0501112233') AS "інший телефон";
