using System;
using System.IO;
using System.Text.Json;

namespace LockCoach
{
    public class LearningState
    {
        public int CurrentStage { get; set; } = 2;
        public string StageName { get; set; } = "C# 記憶體鎖家族圖譜 (In-Process Locks)";
        public int CurrentTask { get; set; } = 1;
        public string TaskTitle { get; set; } = "任務 2.1：最經典的互斥鎖 lock (Monitor) 與鎖對象四大禁忌";
        public string Language { get; set; } = "C# & SQL Server";
        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }

    class Program
    {
        private static readonly string StateFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "progress.json");
        private static LearningState state = new LearningState();

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            LoadState();

            PrintWelcomeBanner();

            while (true)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("\n[鎖與併發教練] 請輸入指令 (/status, /challenge, /hint, /exam, /audit, /reset, 或 exit) > ");
                Console.ResetColor();

                string input = Console.ReadLine()?.Trim() ?? "";

                if (string.Equals(input, "exit", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("👋 期待下次實戰演練，隨時再見！");
                    break;
                }

                HandleCommand(input);
            }
        }

        private static void PrintWelcomeBanner()
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("=====================================================================");
            Console.WriteLine("     🔐 歡迎來到 LockMastery 鎖與併發互動學習教練 (CLI 版)");
            Console.WriteLine("=====================================================================");
            Console.ResetColor();
            Console.WriteLine("本教練與 Antigravity AI 助教連動，帶你從零打通鎖的原理、選型與實務鑑識！");
            Console.WriteLine("常用指令：");
            Console.WriteLine("  /status    : 查看當前進度與學習階段");
            Console.WriteLine("  /challenge : 顯示當前實戰挑戰題目");
            Console.WriteLine("  /hint      : 取得解題與思考提示");
            Console.WriteLine("  /exam      : 查看本階段通關驗收標準");
            Console.WriteLine("  /audit     : 查看「實務併發風險鑑識 5 問法」速查表 (方案 B)");
            Console.WriteLine("  /reset     : 重設進度至 Stage 1");
            Console.WriteLine("=====================================================================\n");
        }

        private static void HandleCommand(string cmd)
        {
            switch (cmd.ToLower())
            {
                case "/status":
                    ShowStatus();
                    break;
                case "/challenge":
                    ShowChallenge();
                    break;
                case "/hint":
                    ShowHint();
                    break;
                case "/exam":
                    ShowExam();
                    break;
                case "/audit":
                    ShowConcurrencyAuditGuide();
                    break;
                case "/reset":
                    ResetProgress();
                    break;
                default:
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"未知的指令：{cmd}。請使用 /status, /challenge, /hint, /exam, /audit, /reset 或 exit");
                    Console.ResetColor();
                    break;
            }
        }

        private static void ShowStatus()
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("\n📊 【當前學習進度報告】");
            Console.WriteLine($"  - 當前階段：第 {state.CurrentStage} 階段 ({state.StageName})");
            Console.WriteLine($"  - 當前任務：{state.TaskTitle}");
            Console.WriteLine($"  - 學習技術：{state.Language}");
            Console.WriteLine($"  - 專案目錄：D:\\LockMastery");
            Console.WriteLine($"  - 完整進度表：請參閱 D:\\LockMastery\\lock_learning_tracker.md");
            Console.ResetColor();
        }

        private static void ShowChallenge()
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n🎯 【當前挑戰題目：階段二 — C# 記憶體鎖家族圖譜 (In-Process Locks)】");
            Console.WriteLine("請執行：dotnet run --project Stage2_InProcessLocksLab");
            Console.WriteLine("並觀察四種記憶體鎖的實作與行為差異：");
            Console.WriteLine("  1. 【實驗 2.1 — lock (Monitor)】：修復 Stage 1 計數器與同步搶庫存超賣。");
            Console.WriteLine("  2. 【實驗 2.2 — SemaphoreSlim】：在含有 await 的非同步臨界區間中安全加鎖與 Release。");
            Console.WriteLine("  3. 【實驗 2.3 — ReaderWriterLockSlim】：讀讀共享、讀寫互斥的快取更新模式。");
            Console.WriteLine("  4. 【實驗 2.4 — Interlocked】：無鎖硬體級 CAS 原子計數器。");
            Console.WriteLine("\n💡 跑完後，回到對話與 AI 助教討論任務 2.1～2.5！");
            Console.ResetColor();
        }

        private static void ShowHint()
        {
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine("\n💡 【思考提示】");
            Console.WriteLine("  - lock 對象永遠用 private static readonly object _lock = new();，嚴禁 lock(this)、lock(\"字串\")、lock(typeof(...))、lock(ValueType)。");
            Console.WriteLine("  - lock 綁定「執行緒 ID」，遇到 await 可能會換執行緒回來，因此非同步必須改用 SemaphoreSlim(1, 1) + WaitAsync() + try/finally Release()。");
            Console.WriteLine("  - 讀多寫少用 ReaderWriterLockSlim；純單純數字加減或交換狀態用 Interlocked 最輕量。");
            Console.ResetColor();
        }

        private static void ShowExam()
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n🎓 【階段二晉級考核標準】");
            Console.WriteLine("  1. 說清楚為何嚴禁 lock(this)、lock(\"string\")、lock(typeof(...)) 與非 readonly 變數。");
            Console.WriteLine("  2. 說明為何 lock 不能包 await，以及 SemaphoreSlim 沒寫 try/finally 的後果。");
            Console.WriteLine("  3. 在 4 種記憶體鎖選型情境題中，精準挑出最合適的工具並指出常見誤用地雷。");
            Console.ResetColor();
        }

        private static void ShowConcurrencyAuditGuide()
        {
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine("\n🔍 【方案 B：實務併發風險鑑識 5 問法（Code Review 速查表）】");
            Console.WriteLine("看到任何一段程式碼或 SQL 時，依序問這 5 題：");
            Console.WriteLine("  Q1 [共享狀態]   ：這段邏輯有沒有讀寫「多個請求共享」的資料？（DB 列、靜態變數、快取、檔案）");
            Console.WriteLine("                    ➔ 若全是方法內區域變數 / 純唯讀常數 ➔ 不需要鎖！");
            Console.WriteLine("  Q2 [複合操作]   ：有沒有「先查再判斷再寫 (Check-Then-Act)」或「讀-改-寫 (Read-Modify-Write)」？");
            Console.WriteLine("                    ➔ 例：查剩餘量再扣減、查最大單號 +1 再寫入 ➔ 高危！必有 Race Condition！");
            Console.WriteLine("  Q3 [多機邊界]   ：系統是否可能多台 IIS / 多進程 / 排程同時跑？");
            Console.WriteLine("                    ➔ 若是，C# lock 無效，鎖必須下沉到 DB 鎖 / UNIQUE 約束 / 分散式鎖！");
            Console.WriteLine("  Q4 [衝突與時長] ：熱點寫入高衝突（搶庫存、取號）還是低衝突長操作（表單編輯）？");
            Console.WriteLine("                    ➔ 高衝突短交易選悲觀鎖/CAS；低衝突長思考選樂觀鎖 (Version/Timestamp)！");
            Console.WriteLine("  Q5 [鎖外與重試] ：鎖裡有沒有包外部 HTTP/SMTP？網路逾時重試會不會在放鎖後重複執行？");
            Console.WriteLine("                    ➔ 外部 I/O 移出鎖外；逾時重試靠 IdempotencyKey + UNIQUE 防呆！");
            Console.ResetColor();
        }

        private static void ResetProgress()
        {
            state = new LearningState();
            SaveState();
            Console.WriteLine("🔄 進度已重設為 Stage 1 — 任務 1.1！");
        }

        private static void LoadState()
        {
            try
            {
                if (File.Exists(StateFilePath))
                {
                    string json = File.ReadAllText(StateFilePath);
                    var loaded = JsonSerializer.Deserialize<LearningState>(json);
                    if (loaded != null) state = loaded;
                }
            }
            catch
            {
                // Ignore corrupt state and start fresh
            }
        }

        private static void SaveState()
        {
            state.LastUpdated = DateTime.Now;
            string json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(StateFilePath, json);
        }
    }
}
