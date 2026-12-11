-- Keeps the raw Cashfree responses on each payment: the order, the successful attempt, and the last webhook.
-- Run once before deploying.

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Payment') AND name = 'GatewayOrderJson')
    ALTER TABLE dbo.Payment ADD GatewayOrderJson NVARCHAR(MAX) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Payment') AND name = 'GatewayPaymentJson')
    ALTER TABLE dbo.Payment ADD GatewayPaymentJson NVARCHAR(MAX) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Payment') AND name = 'GatewayWebhookJson')
    ALTER TABLE dbo.Payment ADD GatewayWebhookJson NVARCHAR(MAX) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Payment') AND name = 'GatewayUpdatedDateTime')
    ALTER TABLE dbo.Payment ADD GatewayUpdatedDateTime DATETIMEOFFSET NULL;
GO
