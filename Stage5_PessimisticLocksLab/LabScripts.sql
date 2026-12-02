-- ============================================================================
-- Stage 5 實驗室：悲觀鎖實戰 (UPDLOCK / HOLDLOCK / ROWLOCK / READPAST)
-- ============================================================================

-- 0. 初始化：單據取號表 (模擬真實 Sys_DocNumberGen)
IF OBJECT_ID('dbo.Sys_DocNumberGen', 'U') IS NOT NULL
    DROP TABLE dbo.Sys_DocNumberGen;

CREATE TABLE dbo.Sys_DocNumberGen (
    DocType   VARCHAR(20) NOT NULL,
    DateKey   CHAR(8)     NOT NULL, -- 例如 '20261202'
    LastSeq   INT         NOT NULL,
    CONSTRAINT PK_Sys_DocNumberGen PRIMARY KEY (DocType, DateKey) -- ⚠️ 複合主鍵索引！鎖粒度的命脈
);
GO

-- ============================================================================
-- 實驗 5.1：單據取號安全寫法 (WITH (UPDLOCK, HOLDLOCK))
-- 情境：兩條請求在「換日第一筆 (20261202 尚無資料)」或「已有資料 (LastSeq=5)」同時進來取號
-- ============================================================================
/*
BEGIN TRAN;

DECLARE @DocType VARCHAR(20) = 'PO';
DECLARE @DateKey CHAR(8)     = '20261202';
DECLARE @NextSeq INT;

-- 1. 利用主鍵索引 + UPDLOCK + HOLDLOCK：
--    - 若資料已存在：直接掛上 U 鎖，別人讀不到也不能取號，且不會發生 S->X 死鎖
--    - 若資料不存在（換日首筆）：HOLDLOCK (SERIALIZABLE) 鎖住該 Key 的 Range，第二人想 INSERT 必須排隊！
SELECT @NextSeq = LastSeq + 1
FROM dbo.Sys_DocNumberGen WITH (UPDLOCK, HOLDLOCK)
WHERE DocType = @DocType AND DateKey = @DateKey;

IF @NextSeq IS NULL
BEGIN
    SET @NextSeq = 1;
    INSERT INTO dbo.Sys_DocNumberGen (DocType, DateKey, LastSeq)
    VALUES (@DocType, @DateKey, @NextSeq);
END
ELSE
BEGIN
    UPDATE dbo.Sys_DocNumberGen
    SET LastSeq = @NextSeq
    WHERE DocType = @DocType AND DateKey = @DateKey;
END

SELECT @DocType + @DateKey + RIGHT('0000' + CAST(@NextSeq AS VARCHAR(4)), 4) AS GeneratedDocNo;

COMMIT TRAN;
*/

-- ============================================================================
-- 實驗 5.2：多實例背景 Worker 搶單佇列 (WITH (UPDLOCK, READPAST))
-- ============================================================================
IF OBJECT_ID('dbo.Stage5_JobQueue', 'U') IS NOT NULL
    DROP TABLE dbo.Stage5_JobQueue;

CREATE TABLE dbo.Stage5_JobQueue (
    JobId   INT IDENTITY(1,1) PRIMARY KEY,
    Status  VARCHAR(20) NOT NULL, -- 'Pending', 'Processing', 'Done'
    Payload NVARCHAR(100) NOT NULL
);

INSERT INTO dbo.Stage5_JobQueue (Status, Payload)
VALUES ('Pending', N'任務 A'), ('Pending', N'任務 B'), ('Pending', N'任務 C');
GO

/*
-- Worker 1 與 Worker 2 同時執行此段：
-- Worker 1 鎖住 JobId=1 時，Worker 2 會自動跳過 JobId=1，直接領走 JobId=2！不互卡也不重複！
BEGIN TRAN;

;WITH NextJob AS (
    SELECT TOP (1) JobId, Status, Payload
    FROM dbo.Stage5_JobQueue WITH (UPDLOCK, ROWLOCK, READPAST)
    WHERE Status = 'Pending'
    ORDER BY JobId ASC
)
UPDATE NextJob
SET Status = 'Processing'
OUTPUT inserted.JobId, inserted.Payload;

COMMIT TRAN;
*/
