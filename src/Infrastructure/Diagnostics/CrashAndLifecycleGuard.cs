using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using UnhandledExceptionEventArgs = Microsoft.UI.Xaml.UnhandledExceptionEventArgs;

namespace WinUI3Starter.Infrastructure.Diagnostics
{
    public static partial class CrashAndLifecycleGuard
    {
        private const int APPMODEL_ERROR_NO_PACKAGE = 15700;
        private static readonly Lazy<bool> _hasIdentity = new(DetectPackageIdentity);

        public static bool HasPackageIdentity => _hasIdentity.Value;

        public static void Install(Application app)
        {
            ArgumentNullException.ThrowIfNull(app);

            app.UnhandledException += OnXamlUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        }

        private static void OnXamlUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var report = BuildCrashReport("WinUI.Xaml.UnhandledException", e.Exception, e.Message);
            WriteDiagnosticLog(report);
            Debug.WriteLine(report);
        }

        private static void OnDomainUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            var report = BuildCrashReport($"AppDomain.UnhandledException (Terminating={e.IsTerminating})", ex, ex?.Message);
            WriteDiagnosticLog(report);
        }

        private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            var report = BuildCrashReport("TaskScheduler.UnobservedTaskException", e.Exception, e.Exception.Message);
            WriteDiagnosticLog(report);
            e.SetObserved();
        }

        private static string BuildCrashReport(string source, Exception? ex, string? fallbackMessage)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[{DateTimeOffset.UtcNow:O}] CRASH_GUARD :: {source}");
            sb.AppendLine($"PackageIdentity: {HasPackageIdentity}");
            if (ex is not null)
            {
                sb.AppendLine($"HResult: 0x{ex.HResult:X8}");
                sb.AppendLine($"Type: {ex.GetType().FullName}");
                sb.AppendLine($"Message: {ex.Message}");
                sb.AppendLine(ex.StackTrace);
            }
            else if (!string.IsNullOrWhiteSpace(fallbackMessage))
            {
                sb.AppendLine($"Message: {fallbackMessage}");
            }
            return sb.ToString();
        }

        public static string GetAppDataRoot()
        {
            if (HasPackageIdentity)
            {
                try
                {
                    string localFolder = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
                    if (!string.IsNullOrWhiteSpace(localFolder))
                    {
                        return localFolder;
                    }
                }
                catch
                {
                    // Fallback to standard LocalApplicationData if ApplicationData is unavailable
                }
            }

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WinUI3Starter");
        }

        public static string GetLogsDirectory() => Path.Combine(GetAppDataRoot(), "Logs");

        private static void WriteDiagnosticLog(string content)
        {
            try
            {
                string logDir = GetLogsDirectory();
                Directory.CreateDirectory(logDir);
                string filePath = Path.Combine(logDir, $"crash-{DateTime.UtcNow:yyyyMMdd}.log");
                File.AppendAllText(filePath, content + Environment.NewLine);
            }
            catch
            {
                // Never throw inside a crash handler
            }
        }

        private static bool DetectPackageIdentity()
        {
            uint length = 0;
            int rc = GetCurrentPackageFullName(ref length, nint.Zero);
            return rc != APPMODEL_ERROR_NO_PACKAGE;
        }

        [LibraryImport("kernel32.dll", EntryPoint = "GetCurrentPackageFullName")]
        private static partial int GetCurrentPackageFullName(ref uint packageFullNameLength, nint packageFullName);
    }
}
