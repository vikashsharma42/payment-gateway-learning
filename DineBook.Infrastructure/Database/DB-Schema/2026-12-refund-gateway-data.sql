-- The latest refund response from Cashfree, stored on the payment it refunds.
-- Run once before deploying.

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Payment') AND name = 'GatewayRefundJson')
    ALTER TABLE dbo.Payment ADD GatewayRefundJson NVARCHAR(MAX) NULL;
GO
