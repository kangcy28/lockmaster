# 🔐 Stage 5：悲觀鎖實戰 (`UPDLOCK / HOLDLOCK / ROWLOCK / READPAST`)

本目錄聚焦 SQL Server 生產環境最核心的悲觀鎖實戰組合，完整腳本請見 [LabScripts.sql](LabScripts.sql)。

## 🎯 四大實戰組合技

| 鎖 Hint 組合 | 核心作用 | 典型實務場景 | 致命前提 |
| :--- | :--- | :--- | :--- |
| **`WITH (UPDLOCK, HOLDLOCK)`** | `UPDLOCK` 鎖住已存在列防死鎖；`HOLDLOCK` (`SERIALIZABLE`) 鎖住不存在的範圍防換日首筆重複 | **單據取號 (`Sys_DocNumberGen`)**、檢查不存在才新增 | **`WHERE` 欄位必須有索引！** 否則退化成整張表鎖死 |
| **`WITH (UPDLOCK, ROWLOCK)`** | 鎖住「已存在的來源明細列」直到交易結束，防止兩張轉單同時讀取同一個剩餘量 | **採購轉收貨防超收**、預算/庫存暫扣 | 不可使用 Upsert 吞掉重複，必須搭配 `UNIQUE` 約束兜底 |
| **`WITH (UPDLOCK, READPAST)`** | 跳過已被其他交易鎖住的列，只抓取「沒人鎖的下一筆」 | **多實例背景 Worker 搶單佇列** | 適合任務分派，不適合需要嚴格依序的取號 |
