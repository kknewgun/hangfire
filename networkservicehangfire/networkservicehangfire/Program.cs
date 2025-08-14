using Dapper;
using Hangfire;
using Hangfire.SqlServer;
using networkservicehangfire.Applibs; // 確保你的 DataLoader 在這個命名空間下
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Data.SqlClient;
using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;


// 使用 WebApplication.CreateBuilder，它會建立一個內建網頁伺服器的應用程式主機
var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// 註冊服務
// 將 IConfiguration 注入到 DI 容器，以便其他服務可以存取設定
builder.Services.AddSingleton<IConfiguration>(configuration);

// 加入 Hangfire 服務，並從 appsettings.json 讀取連線字串
builder.Services.AddHangfire(config =>
    config.SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
          .UseSimpleAssemblyNameTypeSerializer()
          .UseRecommendedSerializerSettings()
          .UseSqlServerStorage(configuration.GetConnectionString("HangfireConnection")));

// 啟用 Hangfire Server
builder.Services.AddHangfireServer();

// 註冊你的 DataLoader 類別，並注入連線字串
builder.Services.AddSingleton<DataLoader>(sp =>
    new DataLoader(configuration.GetConnectionString("DataConnection")));

// 註冊你的 NetJob 類別，DI 容器會自動解析其建構子中的依賴
builder.Services.AddSingleton<NetJob>();

// 啟用 Hangfire Dashboard 所需的網頁服務
builder.Services.AddControllersWithViews();

var app = builder.Build();

// 設定網頁伺服器的中介軟體 (Middleware)
app.UseRouting();
app.UseAuthorization();

// 啟用 Hangfire Dashboard，預設路徑為 /hangfire
app.UseHangfireDashboard();

// 設定其他網頁路由 (如果有的話)
//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Home}/{action=Index}/{id?}");

// 在應用程式啟動時，註冊你的背景任務
using (var scope = app.Services.CreateScope())
{
    var backgroundJobs = scope.ServiceProvider.GetRequiredService<IBackgroundJobClient>();
    var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

    // 立即執行一次 PythonJob.Run
    //backgroundJobs.Enqueue(() => PythonJob.Run());

    // 定期任務排程
    recurringJobs.AddOrUpdate("daily-python-job", () => PythonJob.Run(), "0 7 * * *");
    recurringJobs.AddOrUpdate<NetJob>("daily-job", job => job.Run(), "0 0 * * *");
}

// 執行應用程式，這會同時啟動網頁伺服器和 Hangfire Server
await app.RunAsync();

public static class PythonJob
{
    public static void Run()
    {
        var psi = new ProcessStartInfo
        {
            FileName = "python",
            Arguments = "database_updater_everyday.py",
            WorkingDirectory = @"G:\github\Learning\quantitative_trading",
            UseShellExecute = true,
            CreateNoWindow = true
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


public class NetJob
{
    private readonly DataLoader _loader;
    private readonly string _connectionString;

    // Hangfire 會使用這個建構子，並透過 DI 容器傳入 DataLoader 和 IConfiguration
    public NetJob(DataLoader loader, IConfiguration configuration)
    {
        _loader = loader;
        _connectionString = configuration.GetConnectionString("DataConnection");
    }

    public void Run()
    {
        Console.WriteLine($"[{DateTime.Now}] NetJob started.");

        List<string> stockList;
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            stockList = connection.Query<string>("SELECT DISTINCT StockID FROM daily_prices").ToList();
        }

        // ... (後續的分析邏輯) ...

        Console.WriteLine($"[{DateTime.Now}] NetJob completed.");
    }
}