-- Moves the change cutoff, deposit window and deposit retries to each location, and stores them on each booking.
-- Existing rows get the values the code used before (2 hours, 30 minutes, 2 retries).

IF COL_LENGTH('dbo.LocationSetting', 'ChangeCutoffHours') IS NULL
    ALTER TABLE dbo.LocationSetting ADD ChangeCutoffHours INT NOT NULL CONSTRAINT DF_LocationSetting_ChangeCutoffHours DEFAULT 2;
IF COL_LENGTH('dbo.LocationSetting', 'DepositWindowMinutes') IS NULL
    ALTER TABLE dbo.LocationSetting ADD DepositWindowMinutes INT NOT NULL CONSTRAINT DF_LocationSetting_DepositWindowMinutes DEFAULT 30;
IF COL_LENGTH('dbo.LocationSetting', 'MaxDepositRetries') IS NULL
    ALTER TABLE dbo.LocationSetting ADD MaxDepositRetries INT NOT NULL CONSTRAINT DF_LocationSetting_MaxDepositRetries DEFAULT 2;
GO

IF COL_LENGTH('dbo.Reservation', 'ChangeCutoffHours') IS NULL
    ALTER TABLE dbo.Reservation ADD ChangeCutoffHours INT NOT NULL CONSTRAINT DF_Reservation_ChangeCutoffHours DEFAULT 2;
IF COL_LENGTH('dbo.Reservation', 'DepositWindowMinutes') IS NULL
    ALTER TABLE dbo.Reservation ADD DepositWindowMinutes INT NOT NULL CONSTRAINT DF_Reservation_DepositWindowMinutes DEFAULT 30;
IF COL_LENGTH('dbo.Reservation', 'MaxDepositRetries') IS NULL
    ALTER TABLE dbo.Reservation ADD MaxDepositRetries INT NOT NULL CONSTRAINT DF_Reservation_MaxDepositRetries DEFAULT 2;
GO
