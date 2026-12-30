-- Run as one batch in the intended database, before releasing the application that uses it.
-- Applies 20261230123000_RopeHistory. It only adds an empty table. Safe to rerun.
IF @@TRANCOUNT <> 0 THROW 51023, 'Use a fresh session without an open transaction.', 1;
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME() NOT IN (N'RopeParisonData', N'RopeParison_Local') AND DB_NAME() NOT LIKE N'RopeParison[_]Tests[_]%'
    THROW 51024, 'Unexpected database. Select the RopeParison database.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261229174500_RemoveLegacyCalculations')
    OR EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId > N'20261230123000_RopeHistory')
    THROW 51025, 'Unexpected migration baseline. Check migration history.', 1;

BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261230123000_RopeHistory')
BEGIN
    CREATE TABLE dbo.RopeHistory (
        RopeHistoryEntryId bigint IDENTITY(1, 1) NOT NULL CONSTRAINT PK_RopeHistory PRIMARY KEY,
        OccurredAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        Action nvarchar(30) NOT NULL,
        RopeId int NOT NULL,
        RopeName nvarchar(150) NOT NULL,
        SubmissionId uniqueidentifier NULL,
        Changes nvarchar(max) NOT NULL
    );
    INSERT dbo.__EFMigrationsHistory (MigrationId, ProductVersion) VALUES (N'20261230123000_RopeHistory', N'10.0.16');
END;
IF OBJECT_ID(N'dbo.RopeHistory', N'U') IS NULL
    THROW 51026, 'The history table is missing.', 1;
COMMIT;
EXEC(N'SELECT DB_NAME() AS DatabaseName, (SELECT COUNT(*) FROM dbo.Ropes) AS Ropes, COUNT(*) AS HistoryEntries FROM dbo.RopeHistory;');
PRINT 'Rope history table is in place and committed.';
