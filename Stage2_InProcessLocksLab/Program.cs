using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Stage2_InProcessLocksLab
{
    internal class Program
    {
        private static readonly object _counterLock = new();
        private static readonly object _stockLock = new();
        private static readonly SemaphoreSlim _asyncStockLock = new(1, 1);
        private static readonly ReaderWriterLockSlim _rwLock = new();

        private static string _cachedTaxRate = "5%";

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.WriteLine("=================================================================");
            Console.WriteLine("   🔐 Stage 2 實驗室：C# 記憶體鎖家族圖譜 (In-Process Locks)");
            Console.WriteLine("=================================================================\n");

            await RunExperiment2_1_MonitorLock();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperiment2_2_SemaphoreSlimAsync();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperiment2_3_ReaderWriterLockSlim();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperiment2_4_Interlocked();

            Console.WriteLine("\n=================================================================");
            Console.WriteLine("Stage 2 四大實驗執行完畢！請對照結果與各類鎖的適用邊界。");
            Console.WriteLine("=================================================================");
        }

        /// <summary>
        /// 實驗 2.1：最經典的互斥鎖 lock (Monitor)
        /// 修復 Stage 1 的計數器 Lost Update 與同步版 Check-Then-Act 超賣
        /// </summary>
        private static async Task RunExperiment2_1_MonitorLock()
        {
            Console.WriteLine("【實驗 2.1：lock (Monitor) 互斥鎖 — 修復 Lost Update 與同步 Check-Then-Act】");

            int sharedCounter = 0;
            int threadCount = 10;
            int incrementsPerThread = 100_000;
            int expected = threadCount * incrementsPerThread;
            using var startGate = new Barrier(threadCount);

            var tasks = new List<Task>();
            for (int t = 0; t < threadCount; t++)
            {
                tasks.Add(Task.Run(() =>
                {
                    startGate.SignalAndWait();
                    for (int i = 0; i < incrementsPerThread; i++)
                    {
                        lock (_counterLock)
                        {
                            sharedCounter++;
                        }
                    }
                }));
            }
            await Task.WhenAll(tasks);

            Console.WriteLine($"  [計數器修復] 預期：{expected:N0} | 實際：{sharedCounter:N0} | 遺失：{expected - sharedCounter:N0}");

            int remainingStock = 5;
            int successCount = 0;
            int concurrentUsers = 20;
            var stockTasks = new List<Task>();

            for (int userId = 1; userId <= concurrentUsers; userId++)
            {
                int currentUser = userId;
                stockTasks.Add(Task.Run(() =>
                {
                    lock (_stockLock)
                    {
                        if (remainingStock > 0)
                        {
                            Thread.Sleep(2); // 同步處理模擬
                            remainingStock--;
                            successCount++;
                            Console.WriteLine($"  ✅ [lock] 使用者 #{currentUser:D2} 搶購成功！（剩餘庫存：{remainingStock}）");
                        }
                    }
                }));
            }
            await Task.WhenAll(stockTasks);

            Console.WriteLine($"  [庫存修復] 初始：5 | 實際成交：{successCount} | 最終庫存：{remainingStock}");
        }

        /// <summary>
        /// 實驗 2.2：非同步世界的救星 SemaphoreSlim
        /// 當臨界區間內部必須 await 非同步 I/O（如查 DB / 呼叫 HTTP）時，lock 會編譯失敗，必須改用 SemaphoreSlim
        /// </summary>
        private static async Task RunExperiment2_2_SemaphoreSlimAsync()
        {
            Console.WriteLine("【實驗 2.2：SemaphoreSlim 非同步鎖 — 安全包住 await 的臨界區間】");

            int remainingStock = 5;
            int successCount = 0;
            int concurrentUsers = 20;
            var tasks = new List<Task>();

            for (int userId = 1; userId <= concurrentUsers; userId++)
            {
                int currentUser = userId;
                tasks.Add(Task.Run(async () =>
                {
                    await _asyncStockLock.WaitAsync();
                    try
                    {
                        if (remainingStock > 0)
                        {
                            // 模擬非同步 DB/API 耗時操作（lock 無法包住 await，但 SemaphoreSlim 可以）
                            await Task.Delay(5);
                            remainingStock--;
                            successCount++;
                            Console.WriteLine($"  ✅ [SemaphoreSlim] 使用者 #{currentUser:D2} 搶購成功！（剩餘庫存：{remainingStock}）");
                        }
                    }
                    finally
                    {
                        _asyncStockLock.Release();
                    }
                }));
            }

            await Task.WhenAll(tasks);
            Console.WriteLine($"  [非同步庫存] 初始：5 | 實際成交：{successCount} | 最終庫存：{remainingStock}");
        }

        /// <summary>
        /// 實驗 2.3：讀多寫少專用 ReaderWriterLockSlim
        /// 多個讀取者可同時並發不排隊，只有寫入者會獨佔阻擋讀與寫
        /// </summary>
        private static async Task RunExperiment2_3_ReaderWriterLockSlim()
        {
            Console.WriteLine("【實驗 2.3：ReaderWriterLockSlim — 讀讀共享、讀寫互斥、寫寫互斥】");

            var sw = Stopwatch.StartNew();
            var tasks = new List<Task>();

            // 啟動 6 個並發讀取任務（每個耗時 100ms，若能讀讀共享，總耗時約 ~100-150ms 而非 600ms）
            for (int r = 1; r <= 6; r++)
            {
                int readerId = r;
                tasks.Add(Task.Run(() =>
                {
                    _rwLock.EnterReadLock();
                    try
                    {
                        string val = _cachedTaxRate;
                        Thread.Sleep(100);
                        Console.WriteLine($"  📖 Reader #{readerId} 讀到稅率：{val} (t={sw.ElapsedMilliseconds}ms)");
                    }
                    finally
                    {
                        _rwLock.ExitReadLock();
                    }
                }));
            }

            // 稍等一下再讓 Writer 進場刷新快取
            await Task.Delay(30);
            tasks.Add(Task.Run(() =>
            {
                _rwLock.EnterWriteLock();
                try
                {
                    Console.WriteLine($"  ✏️  Writer 取得獨佔寫鎖，開始刷新快取... (t={sw.ElapsedMilliseconds}ms)");
                    Thread.Sleep(80);
                    _cachedTaxRate = "6%";
                    Console.WriteLine($"  ✏️  Writer 刷新完成：{_cachedTaxRate}，釋放寫鎖 (t={sw.ElapsedMilliseconds}ms)");
                }
                finally
                {
                    _rwLock.ExitWriteLock();
                }
            }));

            // 最後再來兩個 Reader 讀新值
            await Task.Delay(20);
            for (int r = 7; r <= 8; r++)
            {
                int readerId = r;
                tasks.Add(Task.Run(() =>
                {
                    _rwLock.EnterReadLock();
                    try
                    {
                        Console.WriteLine($"  📖 Reader #{readerId} 讀到最新稅率：{_cachedTaxRate} (t={sw.ElapsedMilliseconds}ms)");
                    }
                    finally
                    {
                        _rwLock.ExitReadLock();
                    }
                }));
            }

            await Task.WhenAll(tasks);
            Console.WriteLine($"  [讀寫鎖完成] 總耗時：{sw.ElapsedMilliseconds}ms");
        }

        /// <summary>
        /// 實驗 2.4：無鎖原子操作 Interlocked
        /// 透過 CPU 硬體級原子指令（LOCK XADD / CAS），無須作業系統鎖切換即可精準累加
        /// </summary>
        private static async Task RunExperiment2_4_Interlocked()
        {
            Console.WriteLine("【實驗 2.4：Interlocked 無鎖原子操作 — CPU 硬體級 CAS 累加】");

            int sharedCounter = 0;
            int threadCount = 10;
            int incrementsPerThread = 100_000;
            int expected = threadCount * incrementsPerThread;
            using var startGate = new Barrier(threadCount);

            var sw = Stopwatch.StartNew();
            var tasks = new List<Task>();
            for (int t = 0; t < threadCount; t++)
            {
                tasks.Add(Task.Run(() =>
                {
                    startGate.SignalAndWait();
                    for (int i = 0; i < incrementsPerThread; i++)
                    {
                        Interlocked.Increment(ref sharedCounter);
                    }
                }));
            }

            await Task.WhenAll(tasks);
            sw.Stop();

            Console.WriteLine($"  [Interlocked] 預期：{expected:N0} | 實際：{sharedCounter:N0} | 遺失：{expected - sharedCounter:N0} | 耗時：{sw.ElapsedMilliseconds}ms");
        }
    }
}
