-- Adds the email outbox table and the RefundPending payment status. Run once before deploying.

IF OBJECT_ID('dbo.OutboxMessage', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.OutboxMessage
    (
        Id                  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OutboxMessage PRIMARY KEY,
        ToAddress           NVARCHAR(320)  NOT NULL,
        Subject             NVARCHAR(300)  NOT NULL,
        HtmlBody            NVARCHAR(MAX)  NOT NULL,
        CreatedDateTime     DATETIMEOFFSET NOT NULL,
        NextAttemptDateTime DATETIMEOFFSET NOT NULL,
        SentDateTime        DATETIMEOFFSET NULL,
        Attempts            INT            NOT NULL CONSTRAINT DF_OutboxMessage_Attempts DEFAULT 0,
        LastError           NVARCHAR(1000) NULL
    );

    CREATE INDEX IX_OutboxMessage_SentDateTime_NextAttemptDateTime
        ON dbo.OutboxMessage (SentDateTime, NextAttemptDateTime);
END
GO

-- Payment.Status must accept RefundPending. The existing CHECK constraint is replaced.
DECLARE @check sysname =
(
    SELECT cc.name FROM sys.check_constraints cc
    WHERE cc.parent_object_id = OBJECT_ID('dbo.Payment') AND cc.definition LIKE '%Status%'
);

IF @check IS NOT NULL
    EXEC ('ALTER TABLE dbo.Payment DROP CONSTRAINT ' + @check);

ALTER TABLE dbo.Payment ADD CONSTRAINT CK_Payment_Status
    CHECK (Status IN ('Pending', 'Paid', 'Failed', 'Refunded', 'RefundPending'));
GO
