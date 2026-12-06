# 🔐 鎖與併發控制學習進度追蹤儀表板 (C# & SQL Server Edition)

- **學員偏好語言**：C# (.NET 10.0) ＋ SQL Server (T-SQL)
- **專案路徑**：`D:\LockMastery`
- **當前背景**：從零開始系統性學習鎖與併發控制（目標：透徹原理、精通選型、具備 Code Review 與實務併發風險鑑識力）
- **建立日期**：2026-11-30
- **當前總進度**：`🎓 全 8 階段圓滿通關畢業！（平均成績 90.0 / 100）— 已具備 C# & SQL Server 鎖與併發控制實戰鑑識與 Code Review 排雷力！`

> 💡 **雙模式自由切換**：在對話中隨時輸入「**切換診斷模式**」即可直接進入「併發 Code Review 考官對練（方案 B）」；輸入「**回到闖關模式**」即可繼續階段任務（方案 A）。

---

## 📊 階段總覽

| 階段 | 名稱 | 狀態 | 核心驗收標準 | 通關考驗分數 |
| :--- | :--- | :---: | :--- | :---: |
| **階段 1** | 併發災難覺醒 (Why Locks?) | ✅ **已通關** | 重現 Lost Update 與 Check-Then-Act 超賣、說清楚原子性與臨界區間 | 100 / 100 |
| **階段 2** | C# 記憶體鎖家族圖譜 (In-Process Locks) | ✅ **已通關** | `lock` / `SemaphoreSlim` / `ReaderWriterLockSlim` / `Interlocked` 實作與避坑 | 90 / 100 |
| **階段 3** | 死鎖與鎖效能陷阱 (Deadlock & Pitfalls) | ✅ **已通關** | 親手重現並解開 AB-BA 死鎖、識別鎖住 I/O 災難、細粒度 Per-Key Lock 優化 | 85 / 100 |
| **階段 4** | SQL Server 鎖種類與隔離級別 (DB Locks & Isolation) | ✅ **已通關** | 熟記 `S/X/U/I/Range` 相容表、五大隔離級別與 `NOLOCK` 釀禍本質 | 90 / 100 |
| **階段 5** | 悲觀鎖實戰 (`UPDLOCK / HOLDLOCK / READPAST`) | ✅ **已通關** | 徹底吃透取號碰撞防呆、索引對鎖粒度影響、防超收與多 Worker 搶單 | 95 / 100 |
| **階段 6** | 樂觀鎖、CAS 原子更新與鎖策略選型 (Optimistic & CAS) | ✅ **已通關** | 實作 `Version` 樂觀鎖與單句 CAS 更新、建立精準選型決策樹 | 90 / 100 |
| **階段 7** | 多機部署、分散式鎖與冪等防禦 (Distributed & Idempotency) | ✅ **已通關** | 識破單機鎖多機失效、善用 DB `UNIQUE` / `sp_getapplock` / Redis 鎖與冪等鍵 | 88 / 100 |
| **階段 8** | 終極實戰考核：併發風險鑑識與 Code Review 診斷官 | ✅ **已通關** | 獨立審查 6 大實務系統案例，精準判斷「有無問題／該不該鎖／怎麼鎖」 | 82 / 100 |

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
- **2026-12-01（任務 2.3 ~ 2.4）**：學員掌握 `Interlocked` 適用於單一變數的硬體級原子操作，並意識到鎖內執行 I/O 會造成長時間等待；補充強化了 `ReaderWriterLockSlim` 讀多寫少場景應用，以及其具執行緒親和性、跨 `await` 換執行緒還鎖會拋出 `SynchronizationLockException` 並導致鎖永久卡死的致命風險。進入任務 2.5 晉級考核！
- **2026-12-01（任務 2.5 晉級考核 — 90/100）**：學員在 4 種記憶體鎖（`Interlocked` / `lock` / `SemaphoreSlim` / `ReaderWriterLockSlim`）情境選型全數正確；Code Review 排雷精準抓出字串鎖（String Interning 全域碰撞）地雷，並補充強化了 `SemaphoreSlim` 缺少 `try/finally` 在例外發生時會導致鎖永久無法釋放的致命缺陷。Stage 2 通關，解鎖 Stage 3！

---

## 📝 階段三：死鎖與鎖效能陷阱 (Deadlock & Lock Pitfalls)

### 學習里程碑
- [x] 任務 3.1：親手製造「AB-BA 交叉死鎖（Deadlock）」—— 帳戶 A 轉給 B 同時 B 轉給 A，見證程式永久卡死
- [x] 任務 3.2：拆解死鎖四大必要條件，並用「固定加鎖順序（Lock Ordering）」與「逾時機制（Timeout）」徹底破局
- [x] 任務 3.3：效能殺手診斷 —— 為什麼「把 HTTP API / SMTP 寄信包在鎖裡面」會拖垮整台伺服器？
- [x] 任務 3.4：鎖粒度調校 —— 從「全域一把大鎖」重構為「Per-Key 細粒度鎖（不同採購單／不同帳戶互不阻塞）」
- [x] 任務 3.5：階段三晉級考核 —— 找出 3 段藏有死鎖或效能地雷的真實程式碼

### 答辯與評估記錄
- **2026-12-01（任務 3.1 ~ 3.2）**：學員掌握批次多資源加鎖時應先依 ID 排序以打破循環等待，並理解 `TryEnter` 逾時失敗後必須在 `finally` 釋放已持有的第一把鎖，否則將導致該鎖永久洩漏卡死。進入任務 3.3 & 3.4！
- **2026-12-01（任務 3.3 ~ 3.4）**：學員精準掌握「預扣放鎖內、慢 I/O 放鎖外、失敗時加鎖補償回溯」的高併發設計模式，並敏銳察覺無上限增長的 `ConcurrentDictionary<string, SemaphoreSlim>` 會引發 Memory Leak 與記憶體不足問題。進入任務 3.5 晉級考核！
- **2026-12-01（任務 3.5 晉級考核 — 85/100）**：學員精準揪出程式碼 A（AB-BA 交叉死鎖需排序加鎖）與程式碼 B（鎖內呼叫 800ms 外部 HTTP API 拖垮效能需移出鎖外）；並透過程式碼 C 補足了「`SemaphoreSlim(1, 1)` 不可重入（Non-reentrant）導致巢狀呼叫自我死鎖」的實務高頻地雷。Stage 3 通關，第一篇《基礎覺醒篇》圓滿完成，解鎖 Stage 4！

---

## 📝 階段四：SQL Server 鎖種類與隔離級別 (DB Locks & Isolation)

### 學習里程碑
- [x] 任務 4.1：認識 SQL Server 五大基礎鎖 —— 共享鎖（`S`）、獨佔鎖（`X`）、更新鎖（`U`）、意向鎖（`IS/IX`）、範圍鎖（`Key-Range`）與鎖相容矩陣
- [x] 任務 4.2：看懂交易的四大讀取異常 —— 髒讀（Dirty Read）、不可重複讀（Non-Repeatable Read）、幻讀（Phantom Read）、遺失更新（Lost Update）
- [x] 任務 4.3：五大隔離級別全景 —— `READ UNCOMMITTED (NOLOCK)`、`READ COMMITTED`、`REPEATABLE READ`、`SERIALIZABLE` 與 `RCSI / SNAPSHOT`
- [x] 任務 4.4：深度解剖 `WITH (NOLOCK)` —— 什麼時候可以用（純容忍誤差的統計報表）、什麼時候絕對禁止（取號、算餘額、扣庫存、檢核剩餘量）
- [x] 任務 4.5：階段四晉級考核 —— 依業務情境指定隔離級別並推演兩個同時執行的 SQL Session 是否阻塞或死鎖

### 答辯與評估記錄
- **2026-12-01（任務 4.1 ~ 4.2）**：學員精準掌握 `U` 鎖與 `S` 相容、與 `U` 互斥的鎖相容矩陣推演；並釐清「讀到已 `COMMIT` 的新插入資料列」屬於**幻讀（Phantom Read）**而非髒讀，且須透過 **`Key-Range` 範圍鎖**才能鎖住尚未存在的空隙。進入任務 4.3 & 4.4！
- **2026-12-01（任務 4.3 ~ 4.4）**：學員正確推演出預設 `READ COMMITTED` 下 `SELECT` 會因 `S` 與 `X` 鎖衝突而被未提交的 `UPDATE` 阻塞等待；並準確辨識出採購轉收貨檢核剩餘量（查詢 X）絕對禁止使用 `WITH (NOLOCK)`。進入任務 4.5 晉級考核！
- **2026-12-01（任務 4.5 晉級考核 — 90/100）**：學員精準推演出 `REPEATABLE READ` 先讀後改會導致升級死鎖、`UPDLOCK` 可改為依序排隊；並正確選出 `SNAPSHOT` 應對長報表不阻塞前台寫入，以及辨識 `NOLOCK` 造成信用額度髒讀誤放行的風險。Stage 4 通關，解鎖 Stage 5！

---

## 📝 階段五：悲觀鎖實戰 (`UPDLOCK / HOLDLOCK / ROWLOCK / READPAST`)

### 學習里程碑
- [x] 任務 5.1：還原真實事故 —— 拆解 `Sys_DocNumberGen` 取號碰撞（`TPC7EAB0500220` 事件），理解為何 `UPDLOCK` 防死鎖、`HOLDLOCK` 防換日首筆重複插入
- [x] 任務 5.2：索引與鎖粒度的致命關係 —— 為什麼「沒有對應索引的 `UPDLOCK, HOLDLOCK`」會把行鎖擴大成表鎖？
- [x] 任務 5.3：單據防超收與防覆寫 —— `WITH (UPDLOCK, ROWLOCK)` 鎖定來源明細列 ＋ 拒絕用 Upsert (`AddOrUpdateTable`) 吞掉 `UNIQUE` 防線
- [x] 任務 5.4：多實例搶單佇列模式 —— `WITH (UPDLOCK, READPAST)` 如何讓多個背景 Worker 不互相卡死又能不重領任務
- [x] 任務 5.5：階段五晉級考核 —— 針對 4 個資料庫寫入場景寫出正確的鎖 Hint 與索引設計

### 答辯與評估記錄
- **2026-12-02（任務 5.1 ~ 5.2）**：學員精準推演出拿掉 `UPDLOCK` 只留 `HOLDLOCK` 會退化為雙邊 `S -> X` 升級死鎖；並正確設計 `(Prefix, DateKey)` 的 `UNIQUE` 複合索引，同時兼顧鎖粒度精準化與資料庫兜底防線。進入任務 5.3 & 5.4！
- **2026-12-02（任務 5.3 ~ 5.4）**：學員正確理解 `READPAST` 僅適用於可跳過領取的佇列場景，若誤用於取號或扣庫存會因跳過被鎖列而漏扣或誤判無資料；並清楚掌握 `Upsert` 覆寫舊單據而吞掉 `UNIQUE` 防線的風險。進入任務 5.5 晉級考核！
- **2026-12-02（任務 5.5 晉級考核 — 95/100）**：學員精準掌握四大悲觀鎖實戰場景：`UPDLOCK, HOLDLOCK`（小提醒：`UNIQUE` 索引應建於查詢鍵 `(DocType, DateStr)` 而非 `(DateStr, Seq)`）、`UPDLOCK, ROWLOCK` 防預算超支、`UPDLOCK, READPAST` 多實例搶單佇列、以及 `INSERT` + `UNIQUE` 防覆寫。Stage 5 通關，解鎖 Stage 6！

---

## 📝 階段六：樂觀鎖、CAS 原子更新與鎖策略選型 (Optimistic Locking & CAS)

### 學習里程碑
- [x] 任務 6.1：什麼是樂觀鎖（Optimistic Locking）—— 不佔住 DB 連線鎖，用 `Version` / `RowVersion` / `lastModifiedDate` 在寫入時比對版本
- [x] 任務 6.2：單句條件原子更新（CAS）—— `UPDATE Inventory SET Qty = Qty - @n WHERE Id = @id AND Qty >= @n`，不用先 `SELECT` 就能防超賣
- [x] 任務 6.3：悲觀鎖 vs. 樂觀鎖 vs. CAS 黃金決策樹 —— 依據「衝突率、交易時長、是否有人工思考時間、失敗成本」做出正確選型
- [x] 任務 6.4：階段六晉級考核 —— 比較「表單編輯儲存（如 F120 關務單）」vs.「高頻取號／搶庫存」的鎖設計優劣

### 答辯與評估記錄
- **2026-12-04（任務 6.1）**：學員精準指出 `UPDATE` 若未在 `WHERE` 比對舊版本即非樂觀鎖，會導致後送出者靜默覆蓋前者（Lost Update）；並準確點出以 `DATETIME` + AP 端 `DateTime.Now` 作為樂觀鎖條件的兩大地雷（`3.33ms` 精度碰撞與多機時鐘誤差）。進入任務 6.2！
- **2026-12-04（任務 6.2）**：學員掌握以單句 CAS 的更新結果（`@@ROWCOUNT == 1` / 更新成功者）決定誰能觸發外部退款 API，並清楚辨識跨多表 JOIN 或多步驟複雜計算時無法使用單句 CAS，須退回 `Transaction + UPDLOCK`。進入任務 6.3！
- **2026-12-04（任務 6.3）**：學員準確套用決策樹，為「有人工編輯時間＋低衝突的後台設定」選出樂觀鎖，並為「高併發單純扣庫存的秒殺」選出單句 CAS。進入任務 6.4 晉級考核！
- **2026-12-04（任務 6.4 晉級考核 — 90/100）**：學員在三大實戰場景（F120 表單編輯用樂觀鎖、高頻取號用悲觀鎖、錢包扣款用 CAS）選型與原因剖析全數正確；Code Review 精準抓出 `LastModifiedDate` 精度與 `DateTime.Now` 時鐘誤差地雷，並補充提醒「未檢查 `affected == 0` 就直接回傳 `Ok()` 會導致靜默失敗（Silent Failure）」。Stage 6 通關，解鎖 Stage 7！

---

## 📝 階段七：多機部署、分散式鎖與冪等防禦 (Distributed Locks & Idempotency)

### 學習里程碑
- [x] 任務 7.1：打破單機幻覺 —— 為什麼兩台 IIS 主機／Web Garden 下，C# `lock` 與 `SemaphoreSlim` 會徹底失守？
- [x] 任務 7.2：跨機鎖三大武器 —— 資料庫 `UNIQUE` 唯一約束（最強兜底）、SQL Server `sp_getapplock`、Redis `SET NX EX` 分散式鎖（含過期續租與誤刪他人鎖地雷）
- [x] 任務 7.3：鎖的盲區 —— 為什麼「加了鎖還是會重複扣款／重複建單」？（前次已放鎖後的網路逾時重試 ➔ 必須靠 `IdempotencyKey`）
- [x] 任務 7.4：階段七晉級考核 —— 設計跨機安全且能抵擋「雙擊連點＋網路逾時重試」的完整防禦鏈

### 答辯與評估記錄
- **2026-12-04（任務 7.1）**：學員準確指出多台 IIS 主機下各自的記憶體鎖互不相通，會導致請求同時通過檢查並造成重複退款（Check-Then-Act 失守）；並正確點出單機環境下 IIS Web Garden（Worker Process > 1）同樣會因行程記憶體隔離而使單機鎖失效。進入任務 7.2！
- **2026-12-04（任務 7.2）**：學員準確指出 Redis 鎖過期後直接 `KeyDeleteAsync` 會誤刪他人（B）剛取得的鎖，並掌握應比對持鎖者識別碼（Token）才解鎖（補充強化須用 Lua Script 確保比對與刪除的原子性）；同時精準選出無 Redis 時可用 `sp_getapplock`，並點出其佔用 SQL Connection（.NET 預設連線池上限 100 條）的耗盡風險。進入任務 7.3！
- **2026-12-04（任務 7.3）**：學員精準辨識出在 HTTP Interceptor 每次請求都重新產生 UUID 會讓重試被視為不同請求而使冪等失效；並掌握撞到 `UNIQUE` 約束時應查詢並回傳第一次成功的結果，達成對前端透明的冪等體驗。進入任務 7.4 晉級考核！
- **2026-12-04（任務 7.4 晉級考核 — 88/100）**：學員完整設計出前端產生 `IdempotencyKey`、DB `UNIQUE` 冪等表與重複請求分流（完成回原結果、處理中回 409）的跨機防禦架構，並精準抓出 Redis 鎖 TTL 過短導致誤刪他人鎖的風險；補充強化三點實戰細節：(1) 冪等搶佔應「先 `INSERT`（`Processing`）立刻 Commit」讓 `UNIQUE` 原子裁決而非先 `SELECT` 檢查；(2) Redis 解鎖比對的是 Value 中的專屬 `Token`（非 `lockKey` 或固定字串 `"LOCKED"`）且須用 Lua Script 原子執行；(3) 補上 DB `UNIQUE(UserId, CampaignId)` 作為放鎖後重試的最終冪等兜底。Stage 7 通關，解鎖終極 Stage 8！

---

## 📝 階段八：終極實戰考核 — 併發風險鑑識與 Code Review 診斷官

### 學習里程碑
- [x] 任務 8.1：內化「實務併發風險鑑識 5 問法」檢查清單（共享狀態？讀改寫/先查後做？唯一性/取號？狀態機競態？多機/外部副作用？）
- [x] 任務 8.2：實戰診斷案例 1~3（採購轉收貨超收、單據取號與 Upsert 覆寫、預算暫扣與庫存反沖）
- [x] 任務 8.3：實戰診斷案例 4~6（多簽核人同時點核准、Pre-AP 重複引用來源單、背景排程多實例重跑）
- [x] 任務 8.4：終極畢業考核 —— 現場審查一段混合 5 個併發與鎖地雷的程式碼，精準揪出所有缺陷並提出最小成本修正方案

### 答辯與評估記錄
- **2026-12-06（任務 8.1）**：學員成功套用 5 問法揪出多機部署導致 `SemaphoreSlim` 失效、關鍵點數檢核誤用 `WITH (NOLOCK)` 造成髒讀、以及缺少外部呼叫失敗補償／回滾與重試冪等防線，並提出 `IdempotencyKey` + DB `UNIQUE` 防禦；補充強化「單句 CAS 預扣點數（`WHERE Points >= 500`）+ 短交易先 Commit，將慢外部 API 移出鎖與交易外，失敗再補償」的零長鎖最優解。進入任務 8.2！
- **2026-12-06（任務 8.2）**：學員準確診斷出案例 1（超收需加鎖，補充實務鎖父表 `PO_Items` 單列優於範圍鎖的技巧）與案例 2（取號無鎖＋Upsert 靜默覆寫，須禁用 Upsert 改純 `INSERT` + `UNIQUE` 與 `UPDLOCK, HOLDLOCK`）；案例 3 精準辨識出會發生 Deadlock，並重點釐清「原碼已有 `UPDLOCK`，但 `UPDLOCK` 只防同列升級死鎖、防不了跨列 AB-BA 死鎖，必須靠**固定加鎖順序（依 `DeptId` 排序先鎖小再鎖大）**破局」。進入任務 8.3！
- **2026-12-06（任務 8.3）**：學員精準命中案例 4（重複拋轉）、案例 5（重複請款寫入）與案例 6（多機重複寄信，正確選出 `UPDLOCK, READPAST`）；補充強化三項最小成本實戰寫法：(1) 案例 4 單純狀態機躍遷優先用單句 CAS（`WHERE Id = @id AND Status = 'Pending'` 檢核 `affected == 1`）即可免長鎖；(2) 案例 5 一行 `UNIQUE`（或過濾唯一索引 `WHERE IsVoided = 0`）直接兜底；(3) 案例 6 搭配 `UPDATE TOP(50) ... WITH (UPDLOCK, READPAST, ROWLOCK) SET Status = 'Processing' OUTPUT INSERTED.*` 先領走再於鎖外寄信。進入終極任務 8.4 畢業考核！
- **2026-12-06（任務 8.4 終極畢業考核 — 82/100）**：學員精準揪出 `WITH (NOLOCK)` + 庫存先查後改（改單句 CAS）、取號無鎖（補 `UPDLOCK, HOLDLOCK`）、`Upsert` 覆寫風險（禁用改純 `INSERT` + `UNIQUE`）、以及多機部署缺乏 `IdempotencyKey` + DB `UNIQUE` 防重試；最後補強兩項細節：(1) `_globalLock.WaitAsync()` 既跨機無效又漏包 `try/finally`，一旦提早 `return BadRequest` 或 `throw` 就會永久不 `Release` 卡死整台主機；(2) 在 DB Transaction 內呼叫 2 秒外部金流 API 會佔死 SQL 連線池與列鎖，應改「短交易預扣先 Commit ➔ 交易外呼叫金流 ➔ 失敗再補償」。全 8 階段正式畢業！
