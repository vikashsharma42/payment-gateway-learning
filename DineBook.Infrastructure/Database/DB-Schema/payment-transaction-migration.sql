/*
    Payment transaction details: the Cashfree transaction id, the payment method and the time a payment was confirmed.
    Run once on an existing DineBook database. Safe to run again.
    Existing paid payments get PaidDateTime from their last update. Their transaction id stays empty until
    the gateway details are fetched (this happens on the next status check of that order).
*/

IF COL_LENGTH('dbo.Payment', 'TransactionId') IS NULL
    ALTER TABLE dbo.Payment ADD TransactionId NVARCHAR(100) NULL;
GO

IF COL_LENGTH('dbo.Payment', 'PaymentMethod') IS NULL
    ALTER TABLE dbo.Payment ADD PaymentMethod NVARCHAR(50) NULL;
GO

IF COL_LENGTH('dbo.Payment', 'PaidDateTime') IS NULL
    ALTER TABLE dbo.Payment ADD PaidDateTime DATETIMEOFFSET NULL;
GO

UPDATE dbo.Payment
SET PaidDateTime = UpdatedDateTime
WHERE Status = N'Paid' AND PaidDateTime IS NULL;
GO

-- Review: paid payments that still have no transaction id (filled in when their status is next checked)
SELECT COUNT(*) AS PaidWithoutTransactionId FROM dbo.Payment WHERE Status = N'Paid' AND TransactionId IS NULL;
