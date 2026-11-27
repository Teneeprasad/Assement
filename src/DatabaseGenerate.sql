
IF DB_ID('OT_Assessment_DB') IS NULL
BEGIN
    CREATE DATABASE OT_Assessment_DB;
END
GO

USE OT_Assessment_DB;
GO

IF OBJECT_ID('dbo.CasinoWagers', 'U') IS NOT NULL
    DROP TABLE dbo.CasinoWagers;
GO

IF OBJECT_ID('dbo.Players', 'U') IS NOT NULL
    DROP TABLE dbo.Players;
GO

CREATE TABLE dbo.Players
(
    AccountId UNIQUEIDENTIFIER NOT NULL,
    Username NVARCHAR(100) NOT NULL,
    CreatedAt DATETIME2(3) NOT NULL
        CONSTRAINT DF_Players_CreatedAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_Players PRIMARY KEY (AccountId)
);
GO

CREATE TABLE dbo.CasinoWagers
(
    WagerId UNIQUEIDENTIFIER NOT NULL,
    AccountId UNIQUEIDENTIFIER NOT NULL,
    TransactionId UNIQUEIDENTIFIER NOT NULL,
    GameName NVARCHAR(200) NOT NULL,
    Provider NVARCHAR(200) NOT NULL,
    Amount DECIMAL(19,4) NOT NULL,
    CreatedDateTime DATETIMEOFFSET(3) NOT NULL,
    NumberOfBets INT NOT NULL,
    CreatedAt DATETIME2(3) NOT NULL
        CONSTRAINT DF_CasinoWagers_CreatedAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_CasinoWagers PRIMARY KEY (WagerId),

    CONSTRAINT FK_CasinoWagers_Players
        FOREIGN KEY (AccountId)
        REFERENCES dbo.Players(AccountId),

    CONSTRAINT CK_CasinoWagers_Amount
        CHECK (Amount >= 0),

    CONSTRAINT CK_CasinoWagers_NumberOfBets
        CHECK (NumberOfBets >= 0)
);
GO

CREATE INDEX IX_CasinoWagers_PlayerHistory
ON dbo.CasinoWagers
(
    AccountId,
    CreatedDateTime DESC,
    WagerId
)
INCLUDE (GameName, Provider, Amount);
GO

CREATE INDEX IX_CasinoWagers_TopSpenders
ON dbo.CasinoWagers
(
    AccountId
)
INCLUDE (Amount);
GO

CREATE OR ALTER PROCEDURE dbo.GetTopSpenders
    @Count INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Count)
        p.AccountId,
        p.Username,
        SUM(w.Amount) AS TotalAmountSpend
    FROM dbo.Players p
    INNER JOIN dbo.CasinoWagers w
        ON p.AccountId = w.AccountId
    GROUP BY
        p.AccountId,
        p.Username
    ORDER BY
        SUM(w.Amount) DESC,
        p.AccountId;
END;
GO
