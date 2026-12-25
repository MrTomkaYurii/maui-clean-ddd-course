BEGIN TRANSACTION;
ALTER TABLE "Books" ADD "Shelf" TEXT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261224214832_AddShelf', '11.0.1');

COMMIT;
