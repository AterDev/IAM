using Microsoft.Extensions.Logging;

namespace Perigon.AspNetCore.Toolkit.Providers;

public class DailyFileLoggerProvider : ILoggerProvider, IDisposable
{
    private readonly string _basePath;
    private readonly Func<string, LogLevel, bool> _filter;

    private readonly Timer _cleanupTimer;
    private readonly int _retentionDays;

    public DailyFileLoggerProvider(
        string basePath,
        int retentionDays,
        Func<string, LogLevel, bool>? filter = null
    )
    {
        _basePath = basePath;
        _retentionDays = retentionDays;
        _filter = filter ?? ((category, level) => true);
        _cleanupTimer = new Timer(CleanupOldLogs, null, TimeSpan.Zero, TimeSpan.FromDays(1));
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new DailyFileLogger(categoryName, _basePath, _filter);
    }

    private void CleanupOldLogs(object? state)
    {
        try
        {
            var cutoffDate = DateTime.Today.AddDays(-_retentionDays);
            var files = Directory.GetFiles(_basePath, "log_*.log");

            foreach (var file in files)
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.CreationTime < cutoffDate)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch { }
                }
            }
        }
        catch { }
    }

    public void Dispose()
    {
        _cleanupTimer?.Dispose();
    }
}
