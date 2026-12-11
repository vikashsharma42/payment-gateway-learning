-- Index for the reconciliation sweep and the reaper, which look for old pending payments. Run once before deploying.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Payment_Status_CreatedDateTime' AND object_id = OBJECT_ID('dbo.Payment'))
    CREATE INDEX IX_Payment_Status_CreatedDateTime ON dbo.Payment (Status, CreatedDateTime);
GO
