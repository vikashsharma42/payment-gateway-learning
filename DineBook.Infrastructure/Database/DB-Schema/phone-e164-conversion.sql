-- Phone numbers are stored as the full international number with the plus sign, as the reference project does:
--   919876543210  ->  +919876543210
-- Run ONCE, after the application that writes the + form is deployed. Rows that already start with + are not changed.
-- Review before running. There is no migration for this change: the repo keeps its schema changes as scripts.

BEGIN TRANSACTION;

UPDATE [ApplicationUser]
SET    [Phone] = '+' + [Phone]
WHERE  [Phone] IS NOT NULL AND [Phone] <> '' AND [Phone] NOT LIKE '+%';

UPDATE [Restaurant]
SET    [Phone] = '+' + [Phone]
WHERE  [Phone] IS NOT NULL AND [Phone] <> '' AND [Phone] NOT LIKE '+%';

UPDATE [Location]
SET    [Phone] = '+' + [Phone]
WHERE  [Phone] IS NOT NULL AND [Phone] <> '' AND [Phone] NOT LIKE '+%';

-- Check before COMMIT: no stored phone should be left without the plus sign
SELECT 'ApplicationUser' AS [Table], COUNT(*) AS [NotConverted] FROM [ApplicationUser] WHERE [Phone] IS NOT NULL AND [Phone] <> '' AND [Phone] NOT LIKE '+%'
UNION ALL SELECT 'Restaurant', COUNT(*) FROM [Restaurant] WHERE [Phone] IS NOT NULL AND [Phone] <> '' AND [Phone] NOT LIKE '+%'
UNION ALL SELECT 'Location', COUNT(*) FROM [Location] WHERE [Phone] IS NOT NULL AND [Phone] <> '' AND [Phone] NOT LIKE '+%';

COMMIT TRANSACTION;
