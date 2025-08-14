using Dapper;
using Hangfire;
using Hangfire.SqlServer;
using hangfireservice.Applibs;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;

class Program
{
    static void Main(string[] args)
    {
        GlobalConfiguration.Configuration
            .UseSqlServerStorage("Server=DESKTOP-OR5S151;Database=HangfireDB;User Id=sa;Password=aa88889999;");

        using (var server = new BackgroundJobServer())
        {
            Console.WriteLine("Hangfire Server started. Press any key to exit...");

            // 立即執行一次
            BackgroundJob.Enqueue(() => PythonJob.Run());

            // 每天下午 3 點執行一次（UTC+8 = 台灣時間 15:00 → UTC 07:00）
            RecurringJob.AddOrUpdate("daily-python-job", () => PythonJob.Run(), "0 7 * * *");
            // 每天早上 8 點執行一次（UTC+8 = 台灣時間 08:00 → UTC 00:00）
            RecurringJob.AddOrUpdate("daily-job", () => NetJob.Run(), "0 0 * * *");
            Console.ReadKey();
        }
    }
}

public static class PythonJob
{
    public static void Run()
    {
        var psi = new ProcessStartInfo
        {
            FileName = "python",
            Arguments = "database_updater_everyday.py",
            WorkingDirectory = @"G:\github\Learning\quantitative_trading",
            UseShellExecute = true, // 獨立的外部進程
            CreateNoWindow = true   // 背景執行
        };

        try
        {
            Process.Start(psi);
            Console.WriteLine($"[{DateTime.Now}] Python script launched.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[{DateTime.Now}] Failed to launch Python script: {ex.Message}");
        }
    }
}

public static class NetJob
{
    public static void Run()
    {
        Console.WriteLine($"[{DateTime.Now}] NetJob started.");

        var loader = new DataLoader("Server=DESKTOP-OR5S151;Database=quantitative_trading;User Id=sa;Password=aa88889999;");

        var stockList = new List<string>();

        using (var connection = new SqlConnection("Server=DESKTOP-OR5S151;Database=quantitative_trading;User Id=sa;Password=aa88889999;"))
        {
            connection.Open();
            stockList = connection.Query<string>("SELECT DISTINCT StockID FROM daily_prices").ToList();
        }

        string startDate = DateTime.Today.AddDays(-60).ToString("yyyy-MM-dd");
        string endDate = DateTime.Today.ToString("yyyy-MM-dd");

        foreach (var stockId in stockList)
        {
            try
            {
                var priceList = loader.GetData(stockId, startDate, endDate);
                if (priceList.Count == 0)
                {
                    Console.WriteLine($"Stock {stockId}: 無資料可供分析。");
                    continue;
                }

                // 執行 MA 策略
                var maStrategy = new MovingAverageCrossStrategy(priceList, shortWindow: 5, longWindow: 20);
                var maResult = maStrategy.GenerateSignals();
                var lastMaData = maResult.Last();
                double maSignal = lastMaData.Position; // 或 lastMaData.Positions

                if (maSignal == 1.0)
                    Console.WriteLine($"[MA] {stockId}: 出現 **買進** 訊號");
                else if (maSignal == -1.0)
                    Console.WriteLine($"[MA] {stockId}: 出現 **賣出** 訊號");

                // 執行 RSI 策略
                var rsiStrategy = new RSIStrategy(priceList, 14, 70, 30);
                var rsiResult = rsiStrategy.GenerateSignals();
                var lastRsiData = rsiResult.Last();
                double rsiSignal = lastRsiData.Signal;

                if (rsiSignal == 1.0)
                    Console.WriteLine($"[RSI] {stockId}: 出現 **買進** 訊號");
                else if (rsiSignal == -1.0)
                    Console.WriteLine($"[RSI] {stockId}: 出現 **賣出** 訊號");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {stockId}: 分析過程中發生錯誤 - {ex.Message}");
            }
        }


        Console.WriteLine($"[{DateTime.Now}] NetJob completed.");
    }
}
