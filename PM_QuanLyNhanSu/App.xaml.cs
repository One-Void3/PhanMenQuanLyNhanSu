using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PM_QuanLyNhanSu.Models;
using PM_QuanLyNhanSu.Services;
using System;
using System.Windows;


namespace PM_QuanLyNhanSu;

public partial class App : Application
{
    public static CurrentUserSession CurrentUser { get; }
        = new CurrentUserSession();

    public static IConfiguration Configuration
    {
        get;
        private set;
    } = null!;

    private static DbContextOptions<QuanLyNhanSuContext>
        _dbContextOptions = null!;
    /// <summary>
    /// Toàn bộ cấu hình đọc từ appsettings.json.
    /// </summary>


    /// <summary>
    /// Cấu hình dùng để tạo QuanLyNhanSuContext.
    /// </summary>

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        LoadConfiguration();
        ConfigureDatabase();
    }

    /// <summary>
    /// Đọc file appsettings.json.
    /// </summary>
    private static void LoadConfiguration()
    {
        Configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile(
                "appsettings.json",
                optional: false,
                reloadOnChange: true)
            .Build();
    }

    /// <summary>
    /// Đọc connection string và tạo cấu hình EF Core.
    /// </summary>
    private static void ConfigureDatabase()
    {
        string connectionString =
            Configuration.GetConnectionString(
                "QuanLyNhanSuDatabase")
            ?? throw new InvalidOperationException(
                "Không tìm thấy connection string " +
                "'QuanLyNhanSuDatabase' trong appsettings.json.");

        int commandTimeout = 30;

        string? timeoutValue =
            Configuration["DatabaseSettings:CommandTimeoutSeconds"];

        if (int.TryParse(timeoutValue, out int parsedTimeout)
            && parsedTimeout > 0)
        {
            commandTimeout = parsedTimeout;
        }

        var optionsBuilder =
            new DbContextOptionsBuilder<QuanLyNhanSuContext>();

        optionsBuilder.UseNpgsql(
            connectionString,
            npgsqlOptions =>
            {
                npgsqlOptions.CommandTimeout(commandTimeout);
            });

        bool enableDetailedErrors =
            bool.TryParse(
                Configuration[
                    "DatabaseSettings:EnableDetailedErrors"],
                out bool detailedErrors)
            && detailedErrors;

        bool enableSensitiveDataLogging =
            bool.TryParse(
                Configuration[
                    "DatabaseSettings:EnableSensitiveDataLogging"],
                out bool sensitiveLogging)
            && sensitiveLogging;

        optionsBuilder.EnableDetailedErrors(
            enableDetailedErrors);

        optionsBuilder.EnableSensitiveDataLogging(
            enableSensitiveDataLogging);

        _dbContextOptions = optionsBuilder.Options;
    }

    /// <summary>
    /// Tạo một DbContext mới cho mỗi thao tác database.
    /// </summary>
    public static QuanLyNhanSuContext CreateDbContext()
    {
        if (_dbContextOptions is null)
        {
            throw new InvalidOperationException(
                "Database chưa được cấu hình.");
        }

        return new QuanLyNhanSuContext(
            _dbContextOptions);
    }
}