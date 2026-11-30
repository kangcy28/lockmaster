using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Stage1_RaceConditionLab
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.WriteLine("=================================================================");
            Console.WriteLine("   🧪 Stage 1 實驗室：親眼見證沒有「鎖」時的併發災難");
            Console.WriteLine("=================================================================\n");

            await RunExperimentA_LostUpdate();
            Console.WriteLine("\n-----------------------------------------------------------------\n");
            await RunExperimentB_CheckThenActOversell();

            Console.WriteLine("\n=================================================================");
            Console.WriteLine("實驗結束！請觀察上方輸出結果，並思考：");
            Console.WriteLine("  1. 實驗 A 為什麼會少算？（明明每個執行緒都乖乖加了 100,000 次）");
            Console.WriteLine("  2. 實驗 B 明明有寫 `if (stock > 0)`，為什麼還是超賣？");
            Console.WriteLine("=================================================================");
        }

        /// <summary>
        /// 實驗 A：遺失更新 (Lost Update)
        /// 10 個執行緒同時對同一個共享計數器各 +1 共 100,000 次
        /// </summary>
        private static async Task RunExperimentA_LostUpdate()
        {
            Console.WriteLine("【實驗 A：遺失更新 (Lost Update) — 模擬高併發計數／流水號遞增】");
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
                    startGate.SignalAndWait(); // 讓 10 個執行緒同時起跑，最大化競爭
                    for (int i = 0; i < incrementsPerThread; i++)
                    {
                        // ⚠️ 看起來只有一行，其實 CPU 分三步執行：讀 -> 加 1 -> 寫回
                        sharedCounter++;
                    }
                }));
            }

            await Task.WhenAll(tasks);

            Console.WriteLine($"  預期結果：{expected:N0}");
            Console.WriteLine($"  實際結果：{sharedCounter:N0}");
            Console.WriteLine($"  憑空消失：{expected - sharedCounter:N0} 次更新 (Lost Updates!)");
        }

        /// <summary>
        /// 實驗 B：先查後做 (Check-Then-Act) 導致超賣／超收
        /// 模擬採購單未收數量只剩 5 件（或商品庫存只剩 5 件），20 位使用者同時送出領取／驗收請求
        /// </summary>
        private static async Task RunExperimentB_CheckThenActOversell()
        {
            Console.WriteLine("【實驗 B：Check-Then-Act 超賣 — 模擬 20 人同時搶 5 件剩餘庫存】");
            int remainingStock = 5;
            int successCount = 0;
            int concurrentUsers = 20;

            var tasks = new List<Task>();
            for (int userId = 1; userId <= concurrentUsers; userId++)
            {
                int currentUser = userId;
                tasks.Add(Task.Run(async () =>
                {
                    // Step 1: Check（檢查還有沒有庫存）
                    if (remainingStock > 0)
                    {
                        // 模擬真實系統中查詢 DB、組裝物件或網路 I/O 耗時（僅 5 毫秒）
                        await Task.Delay(5);

                        // Step 2: Act（扣減庫存）
                        remainingStock--;
                        Interlocked.Increment(ref successCount);
                        Console.WriteLine($"  ✅ 使用者 #{currentUser:D2} 搶購成功！（當下看到的剩餘庫存：{remainingStock}）");
                    }
                }));
            }

            await Task.WhenAll(tasks);

            Console.WriteLine($"\n  初始庫存　：5");
            Console.WriteLine($"  實際成交數：{successCount}（超賣了 {Math.Max(0, successCount - 5)} 件！）");
            Console.WriteLine($"  最終庫存　：{remainingStock}（已變成負數！）");
        }
    }
}
