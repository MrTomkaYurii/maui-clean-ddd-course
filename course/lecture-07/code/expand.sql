-- Випуск 1. Розширити: новий стовпець поруч, код пише в обидва.
ALTER TABLE items ADD COLUMN text TEXT;
UPDATE items SET text = title WHERE text IS NULL;

-- Випуск 2. Код читає й пише лише text. База не змінюється.

-- Випуск 3. Звузити: старого коду вже немає.
ALTER TABLE items DROP COLUMN title;
