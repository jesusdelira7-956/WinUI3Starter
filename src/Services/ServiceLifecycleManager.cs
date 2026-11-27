using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using WinUI3Starter.Models;

namespace WinUI3Starter.Services
{
    public readonly record struct LifecycleActionResult(bool Success, string Message);

    public static class ServiceLifecycleManager
    {
        public static async Task<LifecycleActionResult> OpenInBrowserAsync(ServiceEndpointConfig config)
        {
            ArgumentNullException.ThrowIfNull(config);

            if (!config.SupportsBrowserLaunch)
            {
                return new(false, $"{config.Name} is a non-HTTP TCP service; use Copy URL instead.");
            }

            if (!Uri.TryCreate(config.LaunchUrl, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttp ||
                !string.Equals(uri.Host, "127.0.0.1", StringComparison.Ordinal))
            {
                return new(false, "Blocked launch: only http://127.0.0.1 loopback URLs are permitted.");
            }

            try
            {
                bool launched = await Launcher.LaunchUriAsync(uri);
                return launched
                    ? new(true, $"Opened {uri} in default browser.")
                    : new(false, $"Windows could not launch {uri}.");
            }
            catch (Exception ex)
            {
                return new(false, $"Failed to open browser: {ex.Message}");
            }
        }

        public static LifecycleActionResult CopyToClipboard(string text, string label)
        {
            try
            {
                var package = new DataPackage();
                package.SetText(text);
                Clipboard.SetContent(package);
                Clipboard.Flush();
                return new(true, $"Copied {label} to clipboard.");
            }
            catch (Exception ex)
            {
                return new(false, $"Clipboard copy failed: {ex.Message}");
            }
        }

        public static LifecycleActionResult OpenFolderInExplorer(string directoryPath, string? selectFilePath = null)
        {
            try
            {
                Directory.CreateDirectory(directoryPath);
                string args = !string.IsNullOrWhiteSpace(selectFilePath) && File.Exists(selectFilePath)
                    ? $"/select,\"{selectFilePath}\""
                    : $"\"{directoryPath}\"";

                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = args,
                    UseShellExecute = true
                });

                return new(true, $"Opened Explorer at {directoryPath}");
            }
            catch (Exception ex)
            {
                return new(false, $"Could not open Explorer: {ex.Message}");
            }
        }

        public static async Task<LifecycleActionResult> StopProcessAsync(
            int pid,
            string? expectedProcessName,
            bool force)
        {
            if (TcpProcessInspector.IsProtectedProcess(pid, expectedProcessName))
            {
                return new(false, $"Blocked: {expectedProcessName ?? "System"} (PID {pid}) is protected.");
            }

            try
            {
                using var process = Process.GetProcessById(pid);
                if (!string.IsNullOrWhiteSpace(expectedProcessName) &&
                    !string.Equals(process.ProcessName, expectedProcessName, StringComparison.OrdinalIgnoreCase))
                {
                    return new(false, $"PID {pid} now belongs to '{process.ProcessName}'; aborted stop.");
                }

                bool exited = false;
                try
                {
                    if (process.CloseMainWindow())
                    {
                        exited = await Task.Run(() => process.WaitForExit(2500));
                    }
                }
                catch
                {
                    // Process may be console/headless with no main window
                }

                if (!exited && force && !process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    exited = await Task.Run(() => process.WaitForExit(3000));
                }

                if (exited || process.HasExited)
                {
                    return new(true, $"Stopped {expectedProcessName ?? "process"} (PID {pid}).");
                }

                return new(false, $"{expectedProcessName ?? "Process"} (PID {pid}) ignored graceful close. Retry with Force Terminate enabled.");
            }
            catch (ArgumentException)
            {
                return new(true, $"Process (PID {pid}) has already exited.");
            }
            catch (Exception ex)
            {
                return new(false, $"Failed to stop PID {pid}: {ex.Message}");
            }
        }

        public static LifecycleActionResult StartService(
            ServiceEndpointConfig config,
            string? fallbackExecutablePath = null)
        {
            ArgumentNullException.ThrowIfNull(config);

            string? command = !string.IsNullOrWhiteSpace(config.StartCommand)
                ? config.StartCommand.Trim()
                : fallbackExecutablePath;

            if (string.IsNullOrWhiteSpace(command))
            {
                return new(false, $"No start command configured for {config.Name}. Use Edit to add a launch command.");
            }

            try
            {
                string? workingDir = config.WorkingDirectory;
                if (string.IsNullOrWhiteSpace(workingDir))
                {
                    string? exeDir = Path.IsPathRooted(command) ? Path.GetDirectoryName(command) : null;
                    workingDir = !string.IsNullOrWhiteSpace(exeDir) && Directory.Exists(exeDir)
                        ? exeDir
                        : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                }

                var psi = new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = config.StartArguments ?? string.Empty,
                    WorkingDirectory = workingDir,
                    UseShellExecute = true
                };

                Process.Start(psi);
                return new(true, $"Launched {config.Name} ({Path.GetFileName(command)}).");
            }
            catch (Exception ex)
            {
                return new(false, $"Failed to start {config.Name}: {ex.Message}");
            }
        }

        public static async Task<LifecycleActionResult> RestartServiceAsync(
            ServiceEndpointConfig config,
            int? currentPid,
            string? currentProcessName,
            string? currentExecutablePath,
            bool forceStop)
        {
            ArgumentNullException.ThrowIfNull(config);

            string? relaunchPath = !string.IsNullOrWhiteSpace(config.StartCommand)
                ? config.StartCommand
                : currentExecutablePath;

            if (string.IsNullOrWhiteSpace(relaunchPath))
            {
                return new(false, $"Cannot restart {config.Name}: no Start Command or captured executable path available.");
            }

            if (currentPid is int pid)
            {
                var stopResult = await StopProcessAsync(pid, currentProcessName, forceStop);
                if (!stopResult.Success)
                {
                    return stopResult;
                }

                await Task.Delay(600);
            }

            return StartService(config, relaunchPath);
        }
    }
}
