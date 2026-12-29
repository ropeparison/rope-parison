-- Read-only release inspection. Execute explicitly against the reviewed target.
-- Returns counts and schema metadata, never passwords or rope names.
SET NOCOUNT ON;
SELECT DB_NAME() AS DatabaseName;
SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
SELECT COUNT_BIG(*) AS RopeCount,
    COALESCE(SUM(CASE WHEN Name IS NULL OR LEN(LTRIM(RTRIM(Name))) = 0
        OR DATALENGTH(Name) > 300 THEN 1 ELSE 0 END), 0) AS InvalidNameCount
FROM dbo.Ropes;
SELECT COUNT_BIG(*) AS DuplicateNameGroups FROM (
    SELECT LTRIM(RTRIM(Name)) COLLATE Latin1_General_100_CI_AS AS NormalizedName
    FROM dbo.Ropes
    GROUP BY LTRIM(RTRIM(Name)) COLLATE Latin1_General_100_CI_AS
    HAVING COUNT_BIG(*) > 1
) AS DuplicateNames;
SELECT t.name AS TableName, c.name AS ColumnName, TYPE_NAME(c.user_type_id) AS TypeName
FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id
WHERE (t.name = 'Ropes' AND c.name IN ('RowVersion', 'NormalizedName'))
    OR (t.name = 'RopeEditSuggestions' AND c.name = 'SubmissionId');
