# 🗄️ Stage 4：SQL Server 鎖種類與隔離級別 (DB Locks & Isolation)

本目錄提供可在 SSMS / Azure Data Studio 中雙視窗對練的 T-SQL 腳本 [LabScripts.sql](LabScripts.sql)，帶你親眼觀察 SQL Server 的鎖狀態與讀取異常。

## 🎯 核心知識地圖

### 1. 五大基礎鎖
* **`S` (Shared 共享鎖)**：讀資料時取得（`READ COMMITTED` 下讀完即釋放）。多個交易可同時持有 `S` 鎖。
* **`X` (Exclusive 獨佔鎖)**：寫入（`INSERT / UPDATE / DELETE`）時取得，直到交易結束（`COMMIT / ROLLBACK`）才釋放。與任何鎖都互斥！
* **`U` (Update 更新鎖)**：準備修改資料的「預約鎖」（防止兩個交易同時拿到 `S` 鎖、又同時想升級成 `X` 鎖而互卡死鎖）。
* **`IS / IX` (Intent 意向鎖)**：加在「資料表（OBJECT）」或「分頁（PAGE）」層級的預告牌，讓想鎖整張表的交易不用逐列檢查就能立刻知道底下有沒有人鎖著某幾列。
* **`Key-Range` (範圍鎖)**：`SERIALIZABLE` 下鎖住索引鍵之間的間隙，防止「幻讀（Phantom Read）」。

### 2. 鎖相容矩陣（核心 3 鎖）
| 請求鎖 \ 已被持有 | `S` (共享) | `U` (更新) | `X` (獨佔) |
| :--- | :---: | :---: | :---: |
| **`S` (共享)** | ✅ 相容 | ✅ 相容 | ❌ 互斥 |
| **`U` (更新)** | ✅ 相容 | ❌ 互斥 | ❌ 互斥 |
| **`X` (獨佔)** | ❌ 互斥 | ❌ 互斥 | ❌ 互斥 |
