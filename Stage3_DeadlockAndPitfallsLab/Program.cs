using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Stage3_DeadlockAndPitfallsLab
{
    public class BankAccount
    {
        public int Id { get; }
        public string Name { get; }
        public decimal Balance { get; set; }
        public object SyncRoot { get; } = new();

        public BankAccount(int id, string name, decimal initialBalance)
        {
            Id = id;
            Name = name;
            Balance = initialBalance;
        }
    }

    internal class Program
    {
        private static readonly object _globalIoLock = new();
        private static readonly object _globalOrderLock = new();
        private static readonly ConcurrentDictionary<string, object> _perOrderLocks = new();

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.WriteLine("=================================================================");
            Console.WriteLine("   💀 Stage 3 實驗室：死鎖與鎖效能陷阱 (Deadlock & Lock Pitfalls)");
            Console.WriteLine("=================================================================\n");

            await RunExperiment3_1_AbbaDeadlockAndFix();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperiment3_2_LockingSlowIo();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperiment3_3_GlobalVsPerKeyLock();

            Console.WriteLine("\n=================================================================");
            Console.WriteLine("Stage 3 三大實驗執行完畢！請觀察死鎖與鎖粒度對效能的巨大影響。");
            Console.WriteLine("=================================================================");
        }

        /// <summary>
        /// 實驗 3.1：AB-BA 交叉死鎖與「固定加鎖順序 (Lock Ordering)」破局
        /// 為了不讓實驗程式永遠卡死，故意使用 Monitor.TryEnter(800ms) 來偵測死鎖發生
        /// </summary>
        private static async Task RunExperiment3_1_AbbaDeadlockAndFix()
        {
            Console.WriteLine("【實驗 3.1：AB-BA 交叉死鎖 — A 轉 B 同時 B 轉 A】");

            var accA = new BankAccount(1, "帳戶 A", 1000m);
            var accB = new BankAccount(2, "帳戶 B", 1000m);

            // 1. 錯誤示範：依照參數順序加鎖 (A->B 與 B->A 同時發生)
            using var gate = new Barrier(2);
            var t1 = Task.Run(() => TransferUnsafeWithTimeout(accA, accB, 100m, gate));
            var t2 = Task.Run(() => TransferUnsafeWithTimeout(accB, accA, 200m, gate));
            await Task.WhenAll(t1, t2);

            // 2. 正確解法：永遠按照 Id 由小到大加鎖 (Lock Ordering)
            Console.WriteLine("\n  [破局後] 套用固定加鎖順序 (永遠先鎖 Id 較小的帳戶)：");
            var fixTasks = new List<Task>();
            for (int i = 0; i < 50; i++)
            {
                fixTasks.Add(Task.Run(() => TransferSafeLockOrdering(accA, accB, 10m)));
                fixTasks.Add(Task.Run(() => TransferSafeLockOrdering(accB, accA, 10m)));
            }
            await Task.WhenAll(fixTasks);
            Console.WriteLine($"  ✅ 100 筆雙向併發轉帳全部完成，零死鎖！最終餘額：A={accA.Balance}, B={accB.Balance}");
        }

        private static void TransferUnsafeWithTimeout(BankAccount from, BankAccount to, decimal amount, Barrier gate)
        {
            bool lock1Taken = false;
            bool lock2Taken = false;
            try
            {
                Monitor.Enter(from.SyncRoot, ref lock1Taken);
                Console.WriteLine($"  🔒 [{from.Name}->{to.Name}] 已鎖住 {from.Name}，準備去鎖 {to.Name}...");
                gate.SignalAndWait(); // 確保雙方都先各拿一把鎖，精準撞出 AB-BA 死鎖

                Monitor.TryEnter(to.SyncRoot, TimeSpan.FromMilliseconds(800), ref lock2Taken);
                if (!lock2Taken)
                {
                    Console.WriteLine($"  💀 [{from.Name}->{to.Name}] 等待 {to.Name} 逾時 (800ms)！發生 AB-BA 死鎖（若用一般 lock 會永遠卡死）！");
                    return;
                }

                from.Balance -= amount;
                to.Balance += amount;
            }
            finally
            {
                if (lock2Taken) Monitor.Exit(to.SyncRoot);
                if (lock1Taken) Monitor.Exit(from.SyncRoot);
            }
        }

        private static void TransferSafeLockOrdering(BankAccount from, BankAccount to, decimal amount)
        {
            // 永遠強制 Id 小的當 firstLock，Id 大的當 secondLock -> 徹底破壞「循環等待」條件
            var first = from.Id < to.Id ? from : to;
            var second = from.Id < to.Id ? to : from;

            lock (first.SyncRoot)
            {
                lock (second.SyncRoot)
                {
                    from.Balance -= amount;
                    to.Balance += amount;
                }
            }
        }

        /// <summary>
        /// 實驗 3.2：效能殺手 — 把慢 I/O (如 HTTP API / SMTP 寄信) 包在鎖裡面
        /// </summary>
        private static async Task RunExperiment3_2_LockingSlowIo()
        {
            Console.WriteLine("【實驗 3.2：鎖內包慢 I/O 災難 — 10 個請求各需 150ms 外部 API】");

            int requestCount = 10;
            decimal sharedBalance = 5000m;

            // 1. 災難寫法：在鎖裡面等外部 I/O
            var swBad = Stopwatch.StartNew();
            var badTasks = new List<Task>();
            for (int i = 0; i < requestCount; i++)
            {
                badTasks.Add(Task.Run(() =>
                {
                    lock (_globalIoLock)
                    {
                        sharedBalance -= 100m;
                        Thread.Sleep(150); // ⚠️ 模擬把發票 API / SMTP 寄信包在鎖裡面
                    }
                }));
            }
            await Task.WhenAll(badTasks);
            swBad.Stop();
            Console.WriteLine($"  🐢 [把 I/O 包在鎖內] 10 個請求被迫排隊序列化，總耗時：{swBad.ElapsedMilliseconds}ms");

            // 2. 優化寫法：鎖只保護記憶體狀態扣減，I/O 移到鎖外面平行執行
            var swGood = Stopwatch.StartNew();
            var goodTasks = new List<Task>();
            for (int i = 0; i < requestCount; i++)
            {
                goodTasks.Add(Task.Run(async () =>
                {
                    lock (_globalIoLock)
                    {
                        sharedBalance -= 100m; // 僅耗時幾奈秒
                    }
                    await Task.Delay(150); // ✅ 慢 I/O 移出鎖外，10 個請求平行等待
                }));
            }
            await Task.WhenAll(goodTasks);
            swGood.Stop();
            Console.WriteLine($"  🚀 [I/O 移出鎖外]   10 個請求平行處理，總耗時：{swGood.ElapsedMilliseconds}ms");
        }

        /// <summary>
        /// 實驗 3.3：鎖粒度調校 — 全域一把大鎖 vs Per-Key 細粒度鎖
        /// </summary>
        private static async Task RunExperiment3_3_GlobalVsPerKeyLock()
        {
            Console.WriteLine("【實驗 3.3：鎖粒度調校 — 處理 10 張不同採購單 (每張處理 80ms)】");

            var poNumbers = new[] { "PO-01", "PO-02", "PO-03", "PO-04", "PO-05", "PO-06", "PO-07", "PO-08", "PO-09", "PO-10" };

            // 1. 全域大鎖：PO-01 在結算時，不相干的 PO-02 ~ PO-10 全部被迫陪等
            var swGlobal = Stopwatch.StartNew();
            var globalTasks = new List<Task>();
            foreach (var po in poNumbers)
            {
                globalTasks.Add(Task.Run(() =>
                {
                    lock (_globalOrderLock)
                    {
                        Thread.Sleep(80);
                    }
                }));
            }
            await Task.WhenAll(globalTasks);
            swGlobal.Stop();
            Console.WriteLine($"  🐢 [全域一把大鎖] 10 張不同採購單互卡，總耗時：{swGlobal.ElapsedMilliseconds}ms");

            // 2. Per-Key 細粒度鎖：同一張 PO 才互斥，不同 PO 完全平行
            var swPerKey = Stopwatch.StartNew();
            var perKeyTasks = new List<Task>();
            foreach (var po in poNumbers)
            {
                string currentPo = po;
                perKeyTasks.Add(Task.Run(() =>
                {
                    object poLock = _perOrderLocks.GetOrAdd(currentPo, _ => new object());
                    lock (poLock)
                    {
                        Thread.Sleep(80);
                    }
                }));
            }
            await Task.WhenAll(perKeyTasks);
            swPerKey.Stop();
            Console.WriteLine($"  🚀 [Per-Key 細鎖] 不同採購單互不阻塞，總耗時：{swPerKey.ElapsedMilliseconds}ms");
        }
    }
}
