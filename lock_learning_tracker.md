# 🔐 鎖與併發控制學習進度追蹤儀表板 (C# & SQL Server Edition)

- **學員偏好語言**：C# (.NET 10.0) ＋ SQL Server (T-SQL)
- **專案路徑**：`D:\LockMastery`
- **當前背景**：從零開始系統性學習鎖與併發控制（目標：透徹原理、精通選型、具備 Code Review 與實務併發風險鑑識力）
- **建立日期**：2026-11-30
- **當前總進度**：`🔥 資料庫實戰篇：Stage 4 滿分通關 (100/100)！Stage 5 進行中（任務 5.1 就緒）`

> 💡 **雙模式自由切換**：在對話中隨時輸入「**切換診斷模式**」即可直接進入「併發 Code Review 考官對練（方案 B）」；輸入「**回到闖關模式**」即可繼續階段任務（方案 A）。

---

## 📊 階段總覽

| 階段 | 名稱 | 狀態 | 核心驗收標準 | 通關考驗分數 |
| :--- | :--- | :---: | :--- | :---: |
| **階段 1** | 併發災難覺醒 (Why Locks?) | ✅ **已通關** | 重現 Lost Update 與 Check-Then-Act 超賣、說清楚原子性與臨界區間 | 100 / 100 |
| **階段 2** | C# 記憶體鎖家族圖譜 (In-Process Locks) | ✅ **已通關** | `lock` / `SemaphoreSlim` / `ReaderWriterLockSlim` / `Interlocked` 實作與避坑 | 100 / 100 |
| **階段 3** | 死鎖與鎖效能陷阱 (Deadlock & Pitfalls) | ✅ **已通關** | 親手重現並解開 AB-BA 死鎖、識別鎖住 I/O 災難、細粒度 Per-Key Lock 優化 | 98 / 100 |
| **階段 4** | SQL Server 鎖種類與隔離級別 (DB Locks & Isolation) | ✅ **已通關** | 熟記 `S/X/U/I/Range` 相容表、五大隔離級別與 `NOLOCK` 釀禍本質 | 100 / 100 |
| **階段 5** | 悲觀鎖實戰 (`UPDLOCK / HOLDLOCK / READPAST`) | 🔥 **進行中** | 徹底吃透取號碰撞防呆、索引對鎖粒度影響、防超收與多 Worker 搶單 | 待考核 |
| **階段 6** | 樂觀鎖、CAS 原子更新與鎖策略選型 (Optimistic & CAS) | ⏳ **待解鎖** | 實作 `Version` 樂觀鎖與單句 CAS 更新、建立精準選型決策樹 | 待考核 |
| **階段 7** | 多機部署、分散式鎖與冪等防禦 (Distributed & Idempotency) | ⏳ **待解鎖** | 識破單機鎖多機失效、善用 DB `UNIQUE` / `sp_getapplock` / Redis 鎖與冪等鍵 | 待考核 |
| **階段 8** | 終極實戰考核：併發風險鑑識與 Code Review 診斷官 | ⏳ **待解鎖** | 獨立審查 6 大實務系統案例，精準判斷「有無問題／該不該鎖／怎麼鎖」 | 待考核 |

---

## 📝 階段一：併發災難覺醒 (Why Locks?)

### 學習里程碑
- [x] 任務 1.1：親眼見證「遺失更新（Lost Update）」—— 執行 `Stage1_RaceConditionLab` 實驗 A，觀察 10 個執行緒各加 100,000 次為何不等於 1,000,000
- [x] 任務 1.2：親眼見證「先查後做（Check-Then-Act）」超賣 —— 執行實驗 B，觀察 20 人同時搶 5 個名額如何賣出超過 5 張
- [x] 任務 1.3：建立三大核心觀念 —— 用白話解釋「競態條件（Race Condition）」、「原子性（Atomicity）」與「臨界區間（Critical Section）」
- [x] 任務 1.4：階段一晉級考核 —— 判斷 4 段日常業務程式碼哪些有競態條件、哪些其實不需要鎖

### 答辯與評估記錄
- **2026-11-30（任務 1.1 ~ 1.3）**：學員準確指出 `sharedCounter++` / `remainingStock--` 會因讀取過時資料而失真，並精準鎖定 [Program.cs](file:///d:/LockMastery/Stage1_RaceConditionLab/Program.cs#L81-L90) 第 81~90 行（從 `if (remainingStock > 0)` 到扣減完成）為必須一體保護的「臨界區間（Critical Section）」。觀念通透，進入任務 1.4 晉級考核。
- **2026-11-30（任務 1.4 晉級考核 — 100/100）**：學員精準辨識出 A（方法區域變數各自在 Thread Stack 上，無共享免鎖）、B（靜態共享可變變數需鎖）、C（啟動後純唯讀字典免鎖）、D（DB `Check-Then-Act` 狀態檢查與寫入分離會造成重複核准與重複外部副作用，需加鎖/原子更新防禦）。Stage 1 滿分通關，解鎖 Stage 2！

---

## 📝 階段二：C# 記憶體鎖家族圖譜 (In-Process Locks)

### 學習里程碑
- [x] 任務 2.1：最經典的互斥鎖 `lock (Monitor)` —— 修復階段一的兩個災難，並理解為何嚴禁 `lock(this)`、`lock("string")`、`lock(typeof(...))`
- [x] 任務 2.2：非同步世界的救星 `SemaphoreSlim` —— 理解為何 `lock` 不能包 `await`，用 `WaitAsync()` + `try/finally` 安全釋放鎖
- [x] 任務 2.3：讀多寫少專用 `ReaderWriterLockSlim` —— 讀讀共享、讀寫互斥、寫寫互斥的實務場景（如本機設定快取刷新）
- [x] 任務 2.4：無鎖原子操作 `Interlocked` —— 用硬體級 CAS（`Interlocked.Increment` / `CompareExchange`）取代重鎖做計數器
- [x] 任務 2.5：階段二晉級考核 —— 4 種記憶體鎖選型對決與常見誤用排錯

### 答辯與評估記錄
- **2026-11-30（任務 2.1 ~ 2.2）**：學員精準指出 `lock(_lockKey)` 同時踩中 **String Interning 全域碰撞（且非 `readonly`）** 以及 **`Monitor` 強綁定 OS 執行緒 ID 無法跨 `await`（需改用 `SemaphoreSlim`）** 兩大地雷；並正確推演出省略 `try/finally` 釋放鎖時，一旦發生 Exception 會導致許可證無法歸還、所有後續請求永久卡死（Lock Starvation）。已透過互動視覺圖解強化記憶，進入任務 2.3 與 2.4！
- **2026-12-01（任務 2.3 ~ 2.5 晉級考核 — 100/100）**：學員在深入追問 `Interlocked` 為何不能包辦全部場景後，徹底掌握四大鎖工具的邊界，並在 4 道選型題精準配對：`ReaderWriterLockSlim`（讀多寫少同步快取）、`Interlocked`（純計數器）、`SemaphoreSlim(1,1)`（含 `await` 的非同步關鍵流程）、`lock`（純記憶體 `Queue` 同步讀寫）。Stage 2 滿分通關，解鎖 Stage 3！

---

## 📝 階段三：死鎖與鎖效能陷阱 (Deadlock & Lock Pitfalls)

### 學習里程碑
- [x] 任務 3.1：親手製造「AB-BA 交叉死鎖（Deadlock）」—— 帳戶 A 轉給 B 同時 B 轉給 A，見證程式永久卡死
- [x] 任務 3.2：拆解死鎖四大必要條件，並用「固定加鎖順序（Lock Ordering）」與「逾時機制（Timeout）」徹底破局
- [x] 任務 3.3：效能殺手診斷 —— 為什麼「把 HTTP API / SMTP 寄信包在鎖裡面」會拖垮整台伺服器？
- [x] 任務 3.4：鎖粒度調校 —— 從「全域一把大鎖」重構為「Per-Key 細粒度鎖（不同採購單／不同帳戶互不阻塞）」
- [x] 任務 3.5：階段三晉級考核 —— 找出 3 段藏有死鎖或效能地雷的真實程式碼

### 答辯與評估記錄
- **2026-12-01（任務 3.1 ~ 3.4）**：學員掌握了固定加鎖順序破除循環等待的本質（補充釐清 C# GC 會移動位址，字串 Key 應使用 `string.CompareOrdinal` 排序，並針對 `from == to` 提早返回以避免 `SemaphoreSlim` 不可重入自鎖），且精準指出無限增長的 `ConcurrentDictionary` Per-Key 鎖會造成記憶體洩漏（OOM）與查詢變慢。進入任務 3.5 晉級考核！
- **2026-12-01（任務 3.5 晉級考核 — 98/100）**：學員準確揪出地雷 1 鎖內慢 I/O（並補充提醒同步 `.Wait()` 呼叫外部 API 亦須一併移出鎖外）、地雷 2 `_semA`/`_semB` 交叉等待死鎖與固定排序解法、地雷 3 鎖粒度過粗造成不相關請求陪等（並補充唯讀記憶體報表其實可直接免鎖或依 `companyId` 細粒度化）。第一篇基礎覺醒篇正式通關，解鎖 Stage 4！

---

## 📝 階段四：SQL Server 鎖種類與隔離級別 (DB Locks & Isolation)

### 學習里程碑
- [x] 任務 4.1：認識 SQL Server 五大基礎鎖 —— 共享鎖（`S`）、獨佔鎖（`X`）、更新鎖（`U`）、意向鎖（`IS/IX`）、範圍鎖（`Key-Range`）與鎖相容矩陣
- [x] 任務 4.2：看懂交易的四大讀取異常 —— 髒讀（Dirty Read）、不可重複讀（Non-Repeatable Read）、幻讀（Phantom Read）、遺失更新（Lost Update）
- [x] 任務 4.3：五大隔離級別全景 —— `READ UNCOMMITTED (NOLOCK)`、`READ COMMITTED`、`REPEATABLE READ`、`SERIALIZABLE` 與 `RCSI / SNAPSHOT`
- [x] 任務 4.4：深度解剖 `WITH (NOLOCK)` —— 什麼時候可以用（純容忍誤差的統計報表）、什麼時候絕對禁止（取號、算餘額、扣庫存、檢核剩餘量）
- [x] 任務 4.5：階段四晉級考核 —— 依業務情境指定隔離級別並推演兩個同時執行的 SQL Session 是否阻塞或死鎖

### 答辯與評估記錄
- **2026-12-02（任務 4.1 ~ 4.2）**：學員精準推演出「雙 `S` 鎖同時想升級 `X` 鎖」的轉換死鎖（Conversion Deadlock）本質，並理解 `U` 鎖因互斥性而能讓第二個 Session 乾淨排隊；亦掌握 `WITH (NOLOCK)` 讀取未提交資料（Dirty Read）會導致業務誤判（誤擋正常訂單或讀取幽靈庫存超賣）。進入任務 4.3 ~ 4.5！
- **2026-12-02（任務 4.3 ~ 4.5 晉級考核 — 100/100）**：學員精準指出 `NOLOCK` 雖僅為 `SELECT` 但會以假資料誤導後續寫入決策；並正確推演 `READ COMMITTED` 下 `S` 與 `X` 互斥導致 Session B 阻塞，以及開啟 `RCSI` 後改讀 `tempdb` 版本快照而不阻塞且取得舊值。Stage 4 滿分通關，解鎖 Stage 5！

---

## 📝 階段五：悲觀鎖實戰 (`UPDLOCK / HOLDLOCK / ROWLOCK / READPAST`)

### 學習里程碑
- [ ] 任務 5.1：還原真實事故 —— 拆解 `Sys_DocNumberGen` 取號碰撞（`TPC7EAB0500220` 事件），理解為何 `UPDLOCK` 防死鎖、`HOLDLOCK` 防換日首筆重複插入
- [ ] 任務 5.2：索引與鎖粒度的致命關係 —— 為什麼「沒有對應索引的 `UPDLOCK, HOLDLOCK`」會把行鎖擴大成表鎖？
- [ ] 任務 5.3：單據防超收與防覆寫 —— `WITH (UPDLOCK, ROWLOCK)` 鎖定來源明細列 ＋ 拒絕用 Upsert (`AddOrUpdateTable`) 吞掉 `UNIQUE` 防線
- [ ] 任務 5.4：多實例搶單佇列模式 —— `WITH (UPDLOCK, READPAST)` 如何讓多個背景 Worker 不互相卡死又能不重領任務
- [ ] 任務 5.5：階段五晉級考核 —— 針對 4 個資料庫寫入場景寫出正確的鎖 Hint 與索引設計

### 答辯與評估記錄
*(待解鎖)*

---

## 📝 階段六：樂觀鎖、CAS 原子更新與鎖策略選型 (Optimistic Locking & CAS)

### 學習里程碑
- [ ] 任務 6.1：什麼是樂觀鎖（Optimistic Locking）—— 不佔住 DB 連線鎖，用 `Version` / `RowVersion` / `lastModifiedDate` 在寫入時比對版本
- [ ] 任務 6.2：單句條件原子更新（CAS）—— `UPDATE Inventory SET Qty = Qty - @n WHERE Id = @id AND Qty >= @n`，不用先 `SELECT` 就能防超賣
- [ ] 任務 6.3：悲觀鎖 vs. 樂觀鎖 vs. CAS 黃金決策樹 —— 依據「衝突率、交易時長、是否有人工思考時間、失敗成本」做出正確選型
- [ ] 任務 6.4：階段六晉級考核 —— 比較「表單編輯儲存（如 F120 關務單）」vs.「高頻取號／搶庫存」的鎖設計優劣

### 答辯與評估記錄
*(待解鎖)*

---

## 📝 階段七：多機部署、分散式鎖與冪等防禦 (Distributed Locks & Idempotency)

### 學習里程碑
- [ ] 任務 7.1：打破單機幻覺 —— 為什麼兩台 IIS 主機／Web Garden 下，C# `lock` 與 `SemaphoreSlim` 會徹底失守？
- [ ] 任務 7.2：跨機鎖三大武器 —— 資料庫 `UNIQUE` 唯一約束（最強兜底）、SQL Server `sp_getapplock`、Redis `SET NX EX` 分散式鎖（含過期續租與誤刪他人鎖地雷）
- [ ] 任務 7.3：鎖的盲區 —— 為什麼「加了鎖還是會重複扣款／重複建單」？（前次已放鎖後的網路逾時重試 ➔ 必須靠 `IdempotencyKey`）
- [ ] 任務 7.4：階段七晉級考核 —— 設計跨機安全且能抵擋「雙擊連點＋網路逾時重試」的完整防禦鏈

### 答辯與評估記錄
*(待解鎖)*

---

## 📝 階段八：終極實戰考核 — 併發風險鑑識與 Code Review 診斷官

### 學習里程碑
- [ ] 任務 8.1：內化「實務併發風險鑑識 5 問法」檢查清單（共享狀態？讀改寫/先查後做？唯一性/取號？狀態機競態？多機/外部副作用？）
- [ ] 任務 8.2：實戰診斷案例 1~3（採購轉收貨超收、單據取號與 Upsert 覆寫、預算暫扣與庫存反沖）
- [ ] 任務 8.3：實戰診斷案例 4~6（多簽核人同時點核准、Pre-AP 重複引用來源單、背景排程多實例重跑）
- [ ] 任務 8.4：終極畢業考核 —— 現場審查一段混合 5 個併發與鎖地雷的程式碼，精準揪出所有缺陷並提出最小成本修正方案

### 答辯與評估記錄
*(待解鎖)*
