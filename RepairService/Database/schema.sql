/* ============================================================
   RepairServiceDb — схема БД «Сервис-центр: учёт заявок на ремонт».
   Скрипт идемпотентный: каждый объект создаётся, только если его нет,
   поэтому его можно выполнять повторно без повреждения данных.
   ============================================================ */

IF DB_ID(N'RepairServiceDb') IS NULL
    CREATE DATABASE RepairServiceDb;
GO
USE RepairServiceDb;
GO

/* ------------------- Таблицы ------------------- */

IF OBJECT_ID(N'dbo.DeviceTypes', N'U') IS NULL
CREATE TABLE dbo.DeviceTypes
(
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    Description NVARCHAR(300) NULL,
    CONSTRAINT UQ_DeviceTypes_Name UNIQUE (Name)
);
GO

IF OBJECT_ID(N'dbo.Masters', N'U') IS NULL
CREATE TABLE dbo.Masters
(
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    FullName  NVARCHAR(150) NOT NULL,
    Specialty NVARCHAR(100) NOT NULL,
    Phone     NVARCHAR(20)  NULL,
    IsActive  BIT NOT NULL CONSTRAINT DF_Masters_Active DEFAULT(1)
);
GO

IF OBJECT_ID(N'dbo.Clients', N'U') IS NULL
CREATE TABLE dbo.Clients
(
    Id       INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(150) NOT NULL,
    Phone    NVARCHAR(20)  NOT NULL,
    Email    NVARCHAR(100) NULL,
    CONSTRAINT UQ_Clients_Phone UNIQUE (Phone)
);
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users
(
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    Login        NVARCHAR(50) NOT NULL,
    PasswordHash NVARCHAR(64) NOT NULL,
    Role         NVARCHAR(10) NOT NULL,
    ClientId     INT NULL,
    MasterId     INT NULL,
    CONSTRAINT UQ_Users_Login UNIQUE (Login),
    CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Master', N'Client')),
    CONSTRAINT FK_Users_Clients FOREIGN KEY (ClientId) REFERENCES dbo.Clients(Id),
    CONSTRAINT FK_Users_Masters FOREIGN KEY (MasterId) REFERENCES dbo.Masters(Id)
);
GO

IF OBJECT_ID(N'dbo.RepairRequests', N'U') IS NULL
CREATE TABLE dbo.RepairRequests
(
    Id                 INT IDENTITY(1,1) PRIMARY KEY,
    ClientId           INT NOT NULL,
    DeviceTypeId       INT NOT NULL,
    DeviceModel        NVARCHAR(100) NOT NULL,
    ProblemDescription NVARCHAR(500) NULL,
    MasterId           INT NULL,
    Status             NVARCHAR(20) NOT NULL CONSTRAINT DF_Requests_Status DEFAULT(N'Новая'),
    CreatedDate        DATETIME2 NOT NULL CONSTRAINT DF_Requests_Created DEFAULT(SYSUTCDATETIME()),
    DueDate            DATE NOT NULL,
    CompletedDate      DATETIME2 NULL,
    Price              DECIMAL(10,2) NULL,
    Comment            NVARCHAR(300) NULL,
    CONSTRAINT FK_Requests_Clients     FOREIGN KEY (ClientId) REFERENCES dbo.Clients(Id),
    CONSTRAINT FK_Requests_DeviceTypes FOREIGN KEY (DeviceTypeId) REFERENCES dbo.DeviceTypes(Id),
    CONSTRAINT FK_Requests_Masters     FOREIGN KEY (MasterId) REFERENCES dbo.Masters(Id),
    CONSTRAINT CK_Requests_Price  CHECK (Price IS NULL OR Price >= 0),
    CONSTRAINT CK_Requests_Status CHECK (Status IN
        (N'Новая', N'В диагностике', N'В ремонте', N'Готова', N'Выдана', N'Отклонена'))
);
GO

IF OBJECT_ID(N'dbo.RequestAuditLog', N'U') IS NULL
CREATE TABLE dbo.RequestAuditLog
(
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    RequestId       INT NOT NULL,
    OldStatus       NVARCHAR(20)  NULL,
    NewStatus       NVARCHAR(20)  NULL,
    OldPrice        DECIMAL(10,2) NULL,
    NewPrice        DECIMAL(10,2) NULL,
    OldMasterId     INT NULL,
    NewMasterId     INT NULL,
    ChangedByUserId INT NULL,
    ChangedAt       DATETIME2 NOT NULL CONSTRAINT DF_Audit_ChangedAt DEFAULT(SYSUTCDATETIME()),
    CONSTRAINT FK_Audit_Requests FOREIGN KEY (RequestId) REFERENCES dbo.RepairRequests(Id) ON DELETE CASCADE,
    CONSTRAINT FK_Audit_Users    FOREIGN KEY (ChangedByUserId) REFERENCES dbo.Users(Id)
);
GO

/* Тип таблицы для массового импорта клиентов (табличный параметр) */
IF TYPE_ID(N'dbo.ClientTableType') IS NULL
BEGIN
    CREATE TYPE dbo.ClientTableType AS TABLE
    (
        Phone    NVARCHAR(20)  NOT NULL,
        FullName NVARCHAR(150) NOT NULL,
        Email    NVARCHAR(100) NULL
    );
END
GO

/* --------------- Хранимые процедуры ---------------
   Бизнес-правила проверяются на стороне БД, поэтому их
   соблюдение не зависит от клиентского приложения.
   Ошибки выбрасываются THROW с кодами 50000+ — клиент
   перехватывает их и показывает текст пользователю. */

CREATE OR ALTER PROCEDURE dbo.sp_CreateRequest
    @ClientId           INT,
    @DeviceTypeId       INT,
    @DeviceModel        NVARCHAR(100),
    @ProblemDescription NVARCHAR(500) = NULL,
    @DueDate            DATE,
    @NewId              INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRAN;

        IF NOT EXISTS (SELECT 1 FROM dbo.Clients WHERE Id = @ClientId)
            THROW 50001, N'Клиент с указанным идентификатором не найден.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.DeviceTypes WHERE Id = @DeviceTypeId)
            THROW 50002, N'Вид техники с указанным идентификатором не найден.', 1;
        IF ISNULL(@DeviceModel, N'') = N''
            THROW 50003, N'Модель устройства не указана.', 1;
        IF @DueDate < CAST(GETDATE() AS DATE)
            THROW 50004, N'Срок готовности не может быть в прошлом.', 1;

        INSERT INTO dbo.RepairRequests
            (ClientId, DeviceTypeId, DeviceModel, ProblemDescription, Status, CreatedDate, DueDate)
        VALUES
            (@ClientId, @DeviceTypeId, @DeviceModel, @ProblemDescription,
             N'Новая', SYSUTCDATETIME(), @DueDate);

        SET @NewId = SCOPE_IDENTITY();
        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_AssignMaster
    @RequestId INT,
    @MasterId  INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRAN;

        IF NOT EXISTS (SELECT 1 FROM dbo.RepairRequests WHERE Id = @RequestId)
            THROW 50010, N'Заявка не найдена.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.Masters WHERE Id = @MasterId AND IsActive = 1)
            THROW 50011, N'Мастер не найден или не активен.', 1;
        IF EXISTS (SELECT 1 FROM dbo.RepairRequests
                   WHERE Id = @RequestId AND Status IN (N'Выдана', N'Отклонена'))
            THROW 50012, N'По закрытой заявке нельзя назначать мастера.', 1;

        UPDATE dbo.RepairRequests SET MasterId = @MasterId WHERE Id = @RequestId;
        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

/* Смена статуса. Допустимые переходы:
   Новая -> В диагностике | В ремонте | Готова | Отклонена
   В диагностике -> В ремонте | Готова | Отклонена
   В ремонте -> Готова | Отклонена
   Готова -> Выдана
   Выдана и Отклонена — конечные статусы, изменения запрещены. */
CREATE OR ALTER PROCEDURE dbo.sp_ChangeRequestStatus
    @RequestId INT,
    @NewStatus NVARCHAR(20),
    @UserId    INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRAN;

        DECLARE @Old NVARCHAR(20), @Price DECIMAL(10,2), @Allowed INT = 0;

        SELECT @Old = Status, @Price = Price
        FROM dbo.RepairRequests
        WHERE Id = @RequestId;

        IF @Old IS NULL
            THROW 50020, N'Заявка не найдена.', 1;
        IF @NewStatus IS NULL OR @NewStatus NOT IN
            (N'Новая', N'В диагностике', N'В ремонте', N'Готова', N'Выдана', N'Отклонена')
            THROW 50021, N'Недопустимый статус.', 1;
        IF @Old IN (N'Выдана', N'Отклонена')
            THROW 50022, N'Заявка уже закрыта — смена статуса запрещена.', 1;
        IF @NewStatus = N'Готова' AND @Price IS NULL
            THROW 50023, N'Нельзя завершить ремонт: сначала укажите стоимость работ.', 1;

        IF @Old = N'Новая'         AND @NewStatus IN (N'В диагностике', N'В ремонте', N'Готова', N'Отклонена')
            SET @Allowed = 1;
        IF @Old = N'В диагностике' AND @NewStatus IN (N'В ремонте', N'Готова', N'Отклонена')
            SET @Allowed = 1;
        IF @Old = N'В ремонте'     AND @NewStatus IN (N'Готова', N'Отклонена')
            SET @Allowed = 1;
        IF @Old = N'Готова'        AND @NewStatus = N'Выдана'
            SET @Allowed = 1;

        IF @Allowed = 0
            THROW 50024, N'Недопустимый переход статуса для этой заявки.', 1;

        UPDATE dbo.RepairRequests
        SET Status = @NewStatus,
            CompletedDate = CASE WHEN @NewStatus = N'Готова' THEN SYSUTCDATETIME() ELSE CompletedDate END
        WHERE Id = @RequestId;

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

/* Цена задаётся только по «живым» заявкам */
CREATE OR ALTER PROCEDURE dbo.sp_SetRequestPrice
    @RequestId INT,
    @Price     DECIMAL(10,2),
    @UserId    INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRAN;

        DECLARE @Old NVARCHAR(20);
        SELECT @Old = Status FROM dbo.RepairRequests WHERE Id = @RequestId;

        IF @Old IS NULL
            THROW 50030, N'Заявка не найдена.', 1;
        IF @Old IN (N'Выдана', N'Отклонена')
            THROW 50031, N'По закрытой заявке цену изменить нельзя.', 1;
        IF @Price IS NULL OR @Price < 0
            THROW 50032, N'Цена не может быть отрицательной.', 1;

        UPDATE dbo.RepairRequests SET Price = @Price WHERE Id = @RequestId;

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

/* Массовый импорт клиентов: табличный параметр + отчёт о пропусках.
   Дубликаты телефонов не вставляются (уникальность дополнительно
   гарантирует ограничение UQ_Clients_Phone). */
CREATE OR ALTER PROCEDURE dbo.sp_ImportClients
    @Clients  dbo.ClientTableType READONLY,
    @Inserted INT OUTPUT,
    @Skipped  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRAN;

        SET @Skipped  = (SELECT COUNT(*) FROM @Clients c
                         WHERE EXISTS (SELECT 1 FROM dbo.Clients x WHERE x.Phone = c.Phone));
        SET @Inserted = (SELECT COUNT(*) FROM @Clients c
                         WHERE NOT EXISTS (SELECT 1 FROM dbo.Clients x WHERE x.Phone = c.Phone));

        INSERT INTO dbo.Clients (FullName, Phone, Email)
        SELECT c.FullName, c.Phone, c.Email
        FROM @Clients c
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Clients x WHERE x.Phone = c.Phone);

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

/* -------- Триггер аудита изменений заявок --------
   Записывает в журнал: что было, что стало и кто изменил.
   Идентификатор пользователя клиент передаёт через SESSION_CONTEXT(N'UserId')
   перед вызовом хранимых процедур (см. RequestService.RunWithUser). */
CREATE OR ALTER TRIGGER dbo.trg_RequestAudit
ON dbo.RepairRequests
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @UserId INT = TRY_CAST(SESSION_CONTEXT(N'UserId') AS INT);

    INSERT INTO dbo.RequestAuditLog
        (RequestId, OldStatus, NewStatus, OldPrice, NewPrice,
         OldMasterId, NewMasterId, ChangedByUserId)
    SELECT d.Id, d.Status, i.Status, d.Price, i.Price,
           d.MasterId, i.MasterId, @UserId
    FROM inserted i
    JOIN deleted d ON d.Id = i.Id
    WHERE ISNULL(d.Status,   N'') <> ISNULL(i.Status,   N'')
       OR ISNULL(d.Price,    -1) <> ISNULL(i.Price,    -1)
       OR ISNULL(d.MasterId, -1) <> ISNULL(i.MasterId, -1);
END
GO

/* ------------------- Представления ------------------- */

CREATE OR ALTER VIEW dbo.v_RequestFull
AS
SELECT r.Id, r.ClientId, c.FullName AS ClientName, c.Phone,
       r.DeviceTypeId, t.Name AS DeviceTypeName, r.DeviceModel,
       r.ProblemDescription, r.MasterId, m.FullName AS MasterName,
       r.Status, r.Price, r.Comment,
       r.CreatedDate, r.DueDate, r.CompletedDate
FROM dbo.RepairRequests r
JOIN dbo.Clients c        ON c.Id = r.ClientId
JOIN dbo.DeviceTypes t    ON t.Id = r.DeviceTypeId
LEFT JOIN dbo.Masters m   ON m.Id = r.MasterId;
GO

CREATE OR ALTER VIEW dbo.v_OverdueRequests
AS
SELECT v.Id, v.ClientName, v.DeviceTypeName, v.DeviceModel, v.Status,
       v.MasterName, v.DueDate,
       DATEDIFF(DAY, v.DueDate, CAST(GETDATE() AS DATE)) AS DaysOverdue
FROM dbo.v_RequestFull v
WHERE v.Status NOT IN (N'Выдана', N'Отклонена')
  AND v.DueDate < CAST(GETDATE() AS DATE);
GO

CREATE OR ALTER VIEW dbo.v_MastersWorkload
AS
SELECT m.Id AS MasterId, m.FullName AS MasterName, m.Specialty,
       COUNT(r.Id) AS ActiveRequests,
       SUM(CASE WHEN r.Status = N'В ремонте' THEN 1 ELSE 0 END) AS InRepair,
       SUM(CASE WHEN r.Status = N'Готова'    THEN 1 ELSE 0 END) AS ReadyForIssue
FROM dbo.Masters m
LEFT JOIN dbo.RepairRequests r
       ON r.MasterId = m.Id
      AND r.Status IN (N'В диагностике', N'В ремонте', N'Готова')
GROUP BY m.Id, m.FullName, m.Specialty;
GO

CREATE OR ALTER VIEW dbo.v_ClientsSummary
AS
SELECT c.Id AS ClientId, c.FullName, c.Phone,
       COUNT(r.Id) AS TotalRequests,
       SUM(CASE WHEN r.Status IN (N'Готова', N'Выдана') THEN 1 ELSE 0 END) AS CompletedRequests,
       SUM(CASE WHEN r.Status IN (N'Новая', N'В диагностике', N'В ремонте') THEN 1 ELSE 0 END) AS ActiveRequests,
       ISNULL(AVG(r.Price), 0) AS AvgPrice,
       ISNULL(SUM(r.Price), 0) AS TotalPrice
FROM dbo.Clients c
LEFT JOIN dbo.RepairRequests r ON r.ClientId = c.Id
GROUP BY c.Id, c.FullName, c.Phone;
GO

CREATE OR ALTER VIEW dbo.v_StatusDynamics
AS
SELECT FORMAT(r.CreatedDate, N'yyyy-MM') AS Month,
       COUNT(*) AS Created,
       SUM(CASE WHEN r.CompletedDate IS NOT NULL THEN 1 ELSE 0 END) AS Completed
FROM dbo.RepairRequests r
GROUP BY FORMAT(r.CreatedDate, N'yyyy-MM');
GO
