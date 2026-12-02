# 🔐 LockMastery — 鎖與併發控制實戰工坊 (C# & SQL Server Edition)
> **從零開始的鎖與併發實戰：從親眼見證 Race Condition、記憶體鎖、SQL Server 鎖機制，到具備實務併發風險鑑識與 Code Review 排雷力**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Database](https://img.shields.io/badge/SQL%20Server-Locks%20%26%20Isolation-CC2927?logo=microsoftsqlserver&logoColor=white)](#)
[![Track](https://img.shields.io/badge/Mode-Hands--On%20%2B%20Code%20Audit-brightgreen)](#-全階段學習藍圖)

本專案仿照 `OOA-D` 實戰工坊的「闖關＋答辯＋實作驗證」模式，專為**完全沒有學過鎖的新人**設計。透過 8 個循序漸進的實戰階段，從最直覺的多執行緒搶資源災難出發，一路打通 **C# 記憶體鎖**、**SQL Server 鎖與隔離級別**、**樂觀鎖 vs. 悲觀鎖選型**、**分散式鎖邊界**，最終培養出兩項核心實戰力：
1. **判斷力**：看懂別人寫的鎖是「正確防禦」、「過度鎖定拖垮效能」、還是「有漏洞／會死鎖的假鎖」。
2. **鑑識力**：在寫新功能或 Code Review 時，能第一時間嗅出哪些實務情境會爆發併發問題，並選出最精準的解法。

> 💡 **雙模式自由切換**：在對話中隨時輸入「**切換診斷模式**」即可進入「實務併發 Code Review 考官對練（方案 B）」；輸入「**回到闖關模式**」即可繼續階段任務（方案 A）。

---

## 📊 全階段學習藍圖

### 第一篇：基礎覺醒篇 — 為什麼需要鎖？與 C# 記憶體鎖（Stage 1 ~ 3）
| 階段 | 核心主題 | 驗收核心 | 狀態 |
| :--- | :--- | :--- | :---: |
| **Stage 1** | **併發災難覺醒 (Why Locks?)** | 親手重現 `count++` 遺失更新與 Check-Then-Act 超賣、理解原子性與臨界區間 | ✅ **已通關** |
| **Stage 2** | **C# 記憶體鎖家族圖譜** | `lock (Monitor)`、`SemaphoreSlim`、`ReaderWriterLockSlim`、`Interlocked` 實作與選型 | ✅ **已通關** |
| **Stage 3** | **死鎖與鎖效能陷阱** | 親手製造與破解 AB-BA 死鎖、鎖住慢 I/O 災難、細粒度 Per-Key Lock 優化 | ✅ **已通關** |

### 第二篇：資料庫實戰篇 — SQL Server 鎖機制與選型心法（Stage 4 ~ 6）
| 階段 | 核心主題 | 驗收核心 | 狀態 |
| :--- | :--- | :--- | :---: |
| **Stage 4** | **SQL Server 鎖種類與隔離級別** | `S / X / U / I / Key-Range` 相容矩陣、五大隔離級別、拆解 `WITH (NOLOCK)` 釀禍原理 | ✅ **已通關** |
| **Stage 5** | **悲觀鎖實戰 (`UPDLOCK / HOLDLOCK / READPAST`)** | 剖析真實單號碰撞案例 (`Sys_DocNumberGen`)、索引對鎖粒度的致命影響、多 Worker 搶單 | 🔥 **進行中** |
| **Stage 6** | **樂觀鎖、CAS 原子更新與選型決策** | `RowVersion / lastModifiedDate` 樂觀鎖、`WHERE qty >= @n` 條件更新、建立鎖選型矩陣 | ⏳ **待解鎖** |

### 第三篇：實務鑑識與架構篇 — 跨機邊界與 Code Review 排雷（Stage 7 ~ 8）
| 階段 | 核心主題 | 驗收核心 | 狀態 |
| :--- | :--- | :--- | :---: |
| **Stage 7** | **多機部署、分散式鎖與冪等防禦** | 單機鎖為何在多台 IIS 失效、DB `UNIQUE` / `sp_getapplock` / Redis 鎖、冪等鍵防重試 | ⏳ **待解鎖** |
| **Stage 8** | **終極實戰考核：併發鑑識與 Code Review 診斷官** | 套用「併發風險鑑識 5 問法」審查 6 大真實系統情境（取號、收貨、庫存、預算、請款、狀態機） | ⏳ **待解鎖** |

詳細學習進度、每個任務的檢查清單與答辯評估記錄，請參閱 [lock_learning_tracker.md](lock_learning_tracker.md)。

---

## 🛠️ 專案結構導覽

```text
LockMastery/
├── LockMastery.sln                    # 整合解決方案
├── lock_learning_tracker.md           # 全階段學習進度追蹤與考核儀表板
├── README.md                          # 專案總覽與快速開始指南
├── run_coach.bat                      # 互動學習終端教練快捷啟動腳本
│
├── LockCoach/                         # 終端互動學習助理 (CLI Assistant，含 /audit 鑑識指南)
│   ├── Program.cs
│   └── LockCoach.csproj
│
├── Stage1_RaceConditionLab/           # 階段一：親眼見證 Race Condition 實驗室
│   ├── Program.cs
│   └── Stage1_RaceConditionLab.csproj
│
├── Stage2_InProcessLocksLab/          # 階段二：C# 記憶體鎖家族圖譜實驗室
│   ├── Program.cs
│   └── Stage2_InProcessLocksLab.csproj
│
├── Stage3_DeadlockAndPitfallsLab/     # 階段三：死鎖與鎖效能陷阱實驗室
│   ├── Program.cs
│   └── Stage3_DeadlockAndPitfallsLab.csproj
│
├── Stage4_SqlLocksAndIsolationLab/    # 階段四：SQL Server 鎖種類與隔離級別實驗室
│   ├── README.md
│   └── LabScripts.sql
│
└── Stage5_PessimisticLocksLab/        # 階段五：悲觀鎖實戰 (UPDLOCK/HOLDLOCK/READPAST)
    ├── README.md
    └── LabScripts.sql
```
*(後續 Stage 6 ~ Stage 8 的實戰實驗室專案將隨著闖關解鎖逐步建立)*

---

## 💻 快速開始 (Getting Started)

### 環境需求
* [.NET 10.0 SDK](https://dotnet.microsoft.com/)（支援 `net10.0`）

### 1. 啟動互動學習教練
```bash
run_coach.bat
# 或
dotnet run --project LockCoach
```

### 2. 執行實驗室專案
```bash
# 階段一：親眼見證併發災難
dotnet run --project Stage1_RaceConditionLab

# 階段二：C# 記憶體鎖家族圖譜
dotnet run --project Stage2_InProcessLocksLab

# 階段三：死鎖與鎖效能陷阱 (當前階段)
dotnet run --project Stage3_DeadlockAndPitfallsLab
```
