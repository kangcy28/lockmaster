-- ============================================================================
-- Stage 4 實驗室：SQL Server 鎖種類、讀取異常與隔離級別 (雙視窗實戰腳本)
-- 使用方式：在 SSMS 或 Azure Data Studio 開啟兩個查詢視窗 (Session A & Session B)
-- ============================================================================

-- 0. 初始化測試資料表 (請在測試資料庫執行)
IF OBJECT_ID('dbo.Stage4_Inventory', 'U') IS NOT NULL
    DROP TABLE dbo.Stage4_Inventory;

CREATE TABLE dbo.Stage4_Inventory (
    ItemId   INT PRIMARY KEY,
    ItemName NVARCHAR(50) NOT NULL,
    Qty      INT NOT NULL
);

INSERT INTO dbo.Stage4_Inventory (ItemId, ItemName, Qty)
VALUES (1, N'機械鍵盤', 10),
       (2, N'無線滑鼠', 5);
GO

-- ============================================================================
-- 實驗 4.1：觀察交易持有的鎖 (S / X / IX)
-- ============================================================================
-- 【Session A】開啟交易並更新一筆資料（暫不 COMMIT）
/*
BEGIN TRAN;
UPDATE dbo.Stage4_Inventory SET Qty = 9 WHERE ItemId = 1;

-- 查看目前這個 Session 持有哪些鎖 (會看到 OBJECT 上的 IX 與 KEY 上的 X 鎖)
SELECT resource_type, request_mode, request_status, resource_description
FROM sys.dm_tran_locks
WHERE request_session_id = @@SPID;

-- 觀察完畢後記得復原：
-- ROLLBACK TRAN;
*/

-- ============================================================================
-- 實驗 4.2：見證 WITH (NOLOCK) 的髒讀 (Dirty Read) 災難
-- ============================================================================
-- 【Session A】扣減庫存但尚未 COMMIT（等一下會 ROLLBACK）
/*
BEGIN TRAN;
UPDATE dbo.Stage4_Inventory SET Qty = 0 WHERE ItemId = 1;
-- 先停在這裡，去執行 Session B！
-- 10 秒後再執行：
ROLLBACK TRAN;
*/

-- 【Session B】使用 WITH (NOLOCK) 查詢（讀取到根本沒成立的假庫存 0！）
/*
SELECT ItemId, ItemName, Qty
FROM dbo.Stage4_Inventory WITH (NOLOCK)
WHERE ItemId = 1;
*/

-- ============================================================================
-- 實驗 4.3：不可重複讀 (Non-Repeatable Read) vs REPEATABLE READ
-- ============================================================================
-- 【Session A】在預設 READ COMMITTED 下，同一筆交易讀兩次居然拿到不同結果
/*
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
BEGIN TRAN;
SELECT Qty FROM dbo.Stage4_Inventory WHERE ItemId = 1; -- 第一次讀：10
-- 此時去 Session B 執行 UPDATE dbo.Stage4_Inventory SET Qty = 8 WHERE ItemId = 1; COMMIT;
SELECT Qty FROM dbo.Stage4_Inventory WHERE ItemId = 1; -- 第二次讀：變成 8！
COMMIT TRAN;
*/
