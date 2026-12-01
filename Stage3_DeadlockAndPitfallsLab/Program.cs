using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Stage3_DeadlockAndPitfallsLab
{
    internal class BankAccount
    {
        public int Id { get; }
        public string Name { get; }
        public decimal Balance { get; set; }
        public object SyncRoot { get; } = new();

        public BankAccount(int id, string name, decimal balance)
        {
            Id = id;
            Name = name;
            Balance = balance;
        }
    }

    internal class Program
    {
        private static readonly object _globalIoLock = new();
        private static readonly SemaphoreSlim _globalPoLock = new(1, 1);
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _perPoLocks = new();

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.WriteLine("=================================================================");
            Console.WriteLine("   🔐 Stage 3 實驗室：死鎖與鎖效能陷阱 (Deadlock & Pitfalls)");
            Console.WriteLine("=================================================================\n");

            await RunExperiment3_1_AbBaDeadlock();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperiment3_2_LockOrderingFix();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperiment3_3_LockingIoDisaster();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperiment3_4_PerKeyFineGrainedLock();

            Console.WriteLine("\n=================================================================");
            Console.WriteLine("Stage 3 四大實驗執行完畢！");
            Console.WriteLine("=================================================================");
        }

        /// <summary>
        /// 實驗 3.1：重現 AB-BA 交叉死鎖（以 TryEnter 逾時偵測，避免終端機永久卡死）
        /// </summary>
        private static async Task RunExperiment3_1_AbBaDeadlock()
        {
            Console.WriteLine("【實驗 3.1：AB-BA 交叉死鎖 — 帳戶 A 與 B 互相轉帳】");

            var accountA = new BankAccount(1, "Account-A", 1000m);
            var accountB = new BankAccount(2, "Account-B", 1000m);
            using var startGate = new Barrier(2);

            Task TransferUnsafe(BankAccount from, BankAccount to, decimal amount) => Task.Run(() =>
            {
                startGate.SignalAndWait();

                bool lock1Taken = false;
                bool lock2Taken = false;
                try
                {
                    Monitor.TryEnter(from.SyncRoot, TimeSpan.FromMilliseconds(600), ref lock1Taken);
                    if (!lock1Taken)
                    {
                        Console.WriteLine($"  ❌ [{from.Name} -> {to.Name}] 無法取得第一把鎖");
                        return;
                    }
                    Console.WriteLine($"  🔒 [{from.Name} -> {to.Name}] 已鎖住 {from.Name}，準備搶 {to.Name}...");

                    // 刻意停頓，讓雙方都先拿住自己的第一把鎖
                    Thread.Sleep(50);

                    Monitor.TryEnter(to.SyncRoot, TimeSpan.FromMilliseconds(600), ref lock2Taken);
                    if (!lock2Taken)
                    {
                        Console.WriteLine($"  💀 [{from.Name} -> {to.Name}] 等待 {to.Name} 逾時！發生 AB-BA 死鎖（若用一般 lock 會永久卡死）！");
                        return;
                    }

                    from.Balance -= amount;
                    to.Balance += amount;
                    Console.WriteLine($"  ✅ [{from.Name} -> {to.Name}] 轉帳成功 {amount}");
                }
                finally
                {
                    if (lock2Taken) Monitor.Exit(to.SyncRoot);
                    if (lock1Taken) Monitor.Exit(from.SyncRoot);
                }
            });

            await Task.WhenAll(
                TransferUnsafe(accountA, accountB, 100m),
                TransferUnsafe(accountB, accountA, 200m));

            Console.WriteLine($"  [結果] A 餘額：{accountA.Balance} | B 餘額：{accountB.Balance}（皆未完成轉帳）");
        }

        /// <summary>
        /// 實驗 3.2：固定加鎖順序（Lock Ordering）徹底消除 AB-BA 死鎖
        /// </summary>
        private static async Task RunExperiment3_2_LockOrderingFix()
        {
            Console.WriteLine("【實驗 3.2：固定加鎖順序 (Lock Ordering) — 永遠先鎖 Id 小的帳戶】");

            var accountA = new BankAccount(1, "Account-A", 1000m);
            var accountB = new BankAccount(2, "Account-B", 1000m);
            using var startGate = new Barrier(2);

            Task TransferSafe(BankAccount from, BankAccount to, decimal amount) => Task.Run(() =>
            {
                startGate.SignalAndWait();

                // 關鍵：無論誰轉給誰，永遠依 Id 由小到大加鎖，打破「循環等待」條件
                var first = from.Id < to.Id ? from : to;
                var second = from.Id < to.Id ? to : from;

                lock (first.SyncRoot)
                {
                    Thread.Sleep(50);
                    lock (second.SyncRoot)
                    {
                        from.Balance -= amount;
                        to.Balance += amount;
                        Console.WriteLine($"  ✅ [{from.Name} -> {to.Name}] 安全轉帳 {amount} 成功！（加鎖順序：{first.Name} -> {second.Name}）");
                    }
                }
            });

            await Task.WhenAll(
                TransferSafe(accountA, accountB, 100m),
                TransferSafe(accountB, accountA, 200m));

            Console.WriteLine($"  [結果] A 餘額：{accountA.Balance} | B 餘額：{accountB.Balance}（總額維持 2000）");
        }

        /// <summary>
        /// 實驗 3.3：把慢速外部 I/O（HTTP / SMTP）包進鎖內的效能災難 vs. 縮小臨界區間
        /// </summary>
        private static async Task RunExperiment3_3_LockingIoDisaster()
        {
            Console.WriteLine("【實驗 3.3：效能殺手 — 把慢 I/O 包在鎖裡面 vs. 縮小臨界區間】");

            int orderCount = 5;
            int totalBalance = 1000;

            // 反例：把 120ms 的模擬外部 SMTP/HTTP 呼叫也包進鎖內
            var swBad = Stopwatch.StartNew();
            var badTasks = new List<Task>();
            for (int i = 1; i <= orderCount; i++)
            {
                int id = i;
                badTasks.Add(Task.Run(() =>
                {
                    lock (_globalIoLock)
                    {
                        totalBalance -= 10;       // 記憶體計算極快 (~0ms)
                        Thread.Sleep(120);        // 模擬寄信 / 呼叫外部 API (慢 I/O)
                    }
                }));
            }
            await Task.WhenAll(badTasks);
            swBad.Stop();
            Console.WriteLine($"  🐢 [反例：鎖住慢 I/O] 5 筆請求總耗時：{swBad.ElapsedMilliseconds}ms（全部被迫排隊！）");

            // 正解：只鎖住共享狀態變更，慢 I/O 移出鎖外並發執行
            var swGood = Stopwatch.StartNew();
            var goodTasks = new List<Task>();
            for (int i = 1; i <= orderCount; i++)
            {
                int id = i;
                goodTasks.Add(Task.Run(async () =>
                {
                    lock (_globalIoLock)
                    {
                        totalBalance -= 10;       // 臨界區間極短，微秒級完成並立刻釋放鎖
                    }
                    await Task.Delay(120);        // 慢 I/O 在鎖外並發執行
                }));
            }
            await Task.WhenAll(goodTasks);
            swGood.Stop();
            Console.WriteLine($"  🚀 [正解：I/O 移出鎖外] 5 筆請求總耗時：{swGood.ElapsedMilliseconds}ms（並發完成！）");
        }

        /// <summary>
        /// 實驗 3.4：鎖粒度調校 — 全域一把大鎖 vs. Per-Key 細粒度鎖
        /// </summary>
        private static async Task RunExperiment3_4_PerKeyFineGrainedLock()
        {
            Console.WriteLine("【實驗 3.4：鎖粒度調校 — 全域大鎖 vs. Per-Key 細粒度鎖】");

            int poCount = 8;

            // 反例：不同採購單共用同一把全域鎖
            var swCoarse = Stopwatch.StartNew();
            var coarseTasks = new List<Task>();
            for (int i = 1; i <= poCount; i++)
            {
                coarseTasks.Add(Task.Run(async () =>
                {
                    await _globalPoLock.WaitAsync();
                    try
                    {
                        await Task.Delay(60); // 模擬該採購單的核准處理
                    }
                    finally
                    {
                        _globalPoLock.Release();
                    }
                }));
            }
            await Task.WhenAll(coarseTasks);
            swCoarse.Stop();
            Console.WriteLine($"  🐢 [全域一把大鎖] 8 張不同採購單總耗時：{swCoarse.ElapsedMilliseconds}ms（彼此無關卻被迫排隊）");

            // 正解：Per-Key 細粒度鎖（不同 PO 號各自獨立一把鎖）
            var swFine = Stopwatch.StartNew();
            var fineTasks = new List<Task>();
            for (int i = 1; i <= poCount; i++)
            {
                string poNumber = $"PO-2026-{i:D3}";
                fineTasks.Add(Task.Run(async () =>
                {
                    var poLock = _perPoLocks.GetOrAdd(poNumber, _ => new SemaphoreSlim(1, 1));
                    await poLock.WaitAsync();
                    try
                    {
                        await Task.Delay(60); // 不同 PO 互不阻塞，同 PO 連點仍安全互斥
                    }
                    finally
                    {
                        poLock.Release();
                    }
                }));
            }
            await Task.WhenAll(fineTasks);
            swFine.Stop();
            Console.WriteLine($"  🚀 [Per-Key 細粒度鎖] 8 張不同採購單總耗時：{swFine.ElapsedMilliseconds}ms（不同單號完全並行！）");
        }
    }
}
