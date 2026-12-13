IF DB_ID('MaintenXDb') IS NULL
    CREATE DATABASE MaintenXDb;
GO
USE MaintenXDb;
GO

IF OBJECT_ID('dbo.MaintenanceAlerts', 'U') IS NOT NULL DROP TABLE dbo.MaintenanceAlerts;
IF OBJECT_ID('dbo.SensorReadings', 'U') IS NOT NULL DROP TABLE dbo.SensorReadings;
IF OBJECT_ID('dbo.Machines', 'U') IS NOT NULL DROP TABLE dbo.Machines;
GO

CREATE TABLE dbo.Machines (
    MachineId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Location NVARCHAR(100) NOT NULL,
    MachineType NVARCHAR(80) NOT NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Operational',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.SensorReadings (
    ReadingId BIGINT IDENTITY(1,1) PRIMARY KEY,
    MachineId INT NOT NULL FOREIGN KEY REFERENCES dbo.Machines(MachineId),
    Temperature DECIMAL(8,2) NOT NULL,
    Vibration DECIMAL(8,2) NOT NULL,
    Pressure DECIMAL(8,2) NOT NULL,
    RecordedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.MaintenanceAlerts (
    AlertId BIGINT IDENTITY(1,1) PRIMARY KEY,
    MachineId INT NOT NULL FOREIGN KEY REFERENCES dbo.Machines(MachineId),
    Severity NVARCHAR(20) NOT NULL,
    Message NVARCHAR(300) NOT NULL,
    IsResolved BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ResolvedAt DATETIME2 NULL
);

INSERT INTO dbo.Machines (Name, Location, MachineType, Status) VALUES
('Compressor A1', 'Factory Floor 1', 'Air Compressor', 'Operational'),
('Motor B2', 'Factory Floor 2', 'Electric Motor', 'Operational'),
('Pump C3', 'Utility Room', 'Water Pump', 'Operational');
GO
