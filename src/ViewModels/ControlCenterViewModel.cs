using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI3Starter.Infrastructure.Diagnostics;
using WinUI3Starter.Models;
using WinUI3Starter.Services;

namespace WinUI3Starter.ViewModels
{
    public sealed partial class ControlCenterViewModel : ObservableObject
    {
        private readonly List<ServiceNodeViewModel> _allNodes;
        private readonly DateTimeOffset _appStartUtc = DateTimeOffset.UtcNow;
        private CancellationTokenSource? _probeCts;

        private IReadOnlyList<ServiceNodeViewModel> _filteredServices;
        private string _selectedSection = "Overview";
        private string _filterQuery = string.Empty;
        private bool _isInspectorVisible;
        private bool _isHelpVisible;
        private bool _isProbing;
        private string _onlineCountSummary;
        private string _hostMemorySummary;
        private string _securityPolicySummary = "127.0.0.1 Loopback-Only · <= 250ms Probe Guard";
        private string _lastProbeSummary = "Last probe: pending";
        private string _appFootprintSummary = "App RAM: measuring...";
        private string _pollingStateSummary = "Auto-poll: Active (15s)";
        private string _snapshotStatus = "No snapshot exported yet";
        private string _lastSnapshotPath = string.Empty;
        private string _lastSnapshotJson = string.Empty;
        private string _snapshotDiffSummary = string.Empty;
        private string _actionFeedbackText = string.Empty;

        public ControlCenterViewModel()
        {
            var configured = ServiceConfigStore.LoadOrSeedDefaults();
            _allNodes = configured.Select(e => new ServiceNodeViewModel(e)).ToList();
            _filteredServices = _allNodes;
            _onlineCountSummary = $"0 / {_allNodes.Count} Online (Loopback 127.0.0.1)";
            _hostMemorySummary = LocalServiceProbe.GetHostMemorySummary();
            RefreshAppFootprint();

            RefreshAllCommand = new AsyncRelayCommand(RefreshAllAsync);
            ExportSnapshotCommand = new AsyncRelayCommand(ExportSnapshotAsync);
        }

        public IAsyncRelayCommand RefreshAllCommand { get; }
        public IAsyncRelayCommand ExportSnapshotCommand { get; }

        public string SelectedSection
        {
            get => _selectedSection;
            set => SetProperty(ref _selectedSection, value);
        }

        public string FilterQuery
        {
            get => _filterQuery;
            set => SetProperty(ref _filterQuery, value);
        }

        public bool IsInspectorVisible
        {
            get => _isInspectorVisible;
            set
            {
                if (SetProperty(ref _isInspectorVisible, value) && value)
                {
                    RefreshAppFootprint();
                    EnsureExistingSnapshotLoaded();
                }
            }
        }

        public bool IsHelpVisible
        {
            get => _isHelpVisible;
            private set
            {
                if (SetProperty(ref _isHelpVisible, value))
                {
                    OnPropertyChanged(nameof(IsWorkspaceVisible));
                }
            }
        }

        public bool IsWorkspaceVisible => !IsHelpVisible;

        public string AppPurposeSummary =>
            "Antigravity Control Center is a Native AOT WinUI 3 workstation hub for monitoring and managing local 127.0.0.1 AI and developer services, host memory, and runtime diagnostics.";

        public IReadOnlyList<ServiceNodeViewModel> FilteredServices
        {
            get => _filteredServices;
            private set => SetProperty(ref _filteredServices, value);
        }

        public bool IsProbing
        {
            get => _isProbing;
            private set => SetProperty(ref _isProbing, value);
        }

        public string OnlineCountSummary
        {
            get => _onlineCountSummary;
            private set => SetProperty(ref _onlineCountSummary, value);
        }

        public string HostMemorySummary
        {
            get => _hostMemorySummary;
            private set => SetProperty(ref _hostMemorySummary, value);
        }

        public string SecurityPolicySummary
        {
            get => _securityPolicySummary;
            private set => SetProperty(ref _securityPolicySummary, value);
        }

        public string LastProbeSummary
        {
            get => _lastProbeSummary;
            private set => SetProperty(ref _lastProbeSummary, value);
        }

        public string AppFootprintSummary
        {
            get => _appFootprintSummary;
            private set => SetProperty(ref _appFootprintSummary, value);
        }

        public string PollingStateSummary
        {
            get => _pollingStateSummary;
            private set => SetProperty(ref _pollingStateSummary, value);
        }

        public string SnapshotStatus
        {
            get => _snapshotStatus;
            private set => SetProperty(ref _snapshotStatus, value);
        }

        public string LastSnapshotPath
        {
            get => _lastSnapshotPath;
            private set => SetProperty(ref _lastSnapshotPath, value);
        }

        public string LastSnapshotJson
        {
            get => _lastSnapshotJson;
            private set
            {
                if (SetProperty(ref _lastSnapshotJson, value))
                {
                    OnPropertyChanged(nameof(HasSnapshotPreview));
                }
            }
        }

        public bool HasSnapshotPreview => !string.IsNullOrWhiteSpace(LastSnapshotJson);

        public string SnapshotDiffSummary
        {
            get => _snapshotDiffSummary;
            private set
            {
                if (SetProperty(ref _snapshotDiffSummary, value))
                {
                    OnPropertyChanged(nameof(HasSnapshotDiff));
                }
            }
        }

        public bool HasSnapshotDiff => !string.IsNullOrWhiteSpace(SnapshotDiffSummary);

        public string ActionFeedbackText
        {
            get => _actionFeedbackText;
            private set
            {
                if (SetProperty(ref _actionFeedbackText, value))
                {
                    OnPropertyChanged(nameof(HasActionFeedback));
                }
            }
        }

        public bool HasActionFeedback => !string.IsNullOrWhiteSpace(ActionFeedbackText);

        public string PackageIdentitySummary =>
            CrashAndLifecycleGuard.HasPackageIdentity
                ? "MSIX Package Identity: Active (Notifications, AI & Shell APIs unlocked)"
                : "Unpackaged Mode: Active (Packaged-only APIs safely guarded)";

        public void CancelActiveProbe()
        {
            _probeCts?.Cancel();
        }

        public void UpdatePollingState(bool paused)
        {
            PollingStateSummary = paused
                ? "Auto-poll: Paused (Minimized/Hidden)"
                : "Auto-poll: Active (15s)";
        }

        public void RefreshAppFootprint()
        {
            double workingSetMb = GetCurrentProcessMemoryMb();
            string uptime = FormatUptime(DateTimeOffset.UtcNow - _appStartUtc);
            AppFootprintSummary = $"App RAM: {workingSetMb:F1} MB · Uptime: {uptime}";
        }

        public void SetActionFeedback(string message)
        {
            ActionFeedbackText = message;
        }

        public void ClearActionFeedback()
        {
            ActionFeedbackText = string.Empty;
        }

        public void ApplyFilter(string? query, string? section)
        {
            string normalizedQuery = (query ?? string.Empty).Trim();
            string normalizedSection = string.IsNullOrWhiteSpace(section) ? "Overview" : section;

            FilterQuery = normalizedQuery;
            SelectedSection = normalizedSection;
            IsHelpVisible = string.Equals(normalizedSection, "Help", StringComparison.OrdinalIgnoreCase);

            if (IsHelpVisible)
            {
                return;
            }

            IEnumerable<ServiceNodeViewModel> matches = _allNodes;

            if (string.Equals(normalizedSection, "Local AI", StringComparison.OrdinalIgnoreCase))
            {
                matches = matches.Where(node =>
                    string.Equals(node.Category, "Local AI", StringComparison.OrdinalIgnoreCase));
            }
            else if (string.Equals(normalizedSection, "Diagnostics", StringComparison.OrdinalIgnoreCase))
            {
                matches = matches.OrderByDescending(node => node.IsOnline).ThenBy(node => node.Port);
            }

            if (!string.IsNullOrEmpty(normalizedQuery))
            {
                matches = matches.Where(node =>
                    node.SearchKey.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase));
            }

            FilteredServices = matches.ToList();
        }

        public void SaveServiceConfig(ServiceEndpointConfig config, string? existingId)
        {
            ArgumentNullException.ThrowIfNull(config);

            if (!string.IsNullOrWhiteSpace(existingId))
            {
                var existing = _allNodes.FirstOrDefault(n => string.Equals(n.Id, existingId, StringComparison.Ordinal));
                if (existing is not null)
                {
                    existing.UpdateConfig(config);
                }
            }
            else
            {
                _allNodes.Add(new ServiceNodeViewModel(config));
            }

            PersistConfiguredServices();
            ApplyFilter(FilterQuery, SelectedSection);
            OnlineCountSummary = $"{_allNodes.Count(n => n.IsOnline)} / {_allNodes.Count} Online (Loopback 127.0.0.1)";
        }

        public bool DeleteServiceConfig(string id)
        {
            int idx = _allNodes.FindIndex(n => string.Equals(n.Id, id, StringComparison.Ordinal));
            if (idx < 0)
            {
                return false;
            }

            _allNodes.RemoveAt(idx);
            PersistConfiguredServices();
            ApplyFilter(FilterQuery, SelectedSection);
            OnlineCountSummary = $"{_allNodes.Count(n => n.IsOnline)} / {_allNodes.Count} Online (Loopback 127.0.0.1)";
            return true;
        }

        public void ResetDefaultServices()
        {
            _allNodes.Clear();
            foreach (var endpoint in LocalServiceProbe.GetCanonicalEndpoints())
            {
                _allNodes.Add(new ServiceNodeViewModel(endpoint));
            }

            PersistConfiguredServices();
            ApplyFilter(FilterQuery, SelectedSection);
            OnlineCountSummary = $"0 / {_allNodes.Count} Online (Loopback 127.0.0.1)";
        }

        public string BuildMarkdownReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Antigravity Control Center — Diagnostic Report");
            sb.AppendLine($"- **Generated (UTC):** `{DateTimeOffset.UtcNow:O}`");
            sb.AppendLine($"- **Identity:** {PackageIdentitySummary}");
            sb.AppendLine($"- **Workstation Mesh:** {OnlineCountSummary}");
            sb.AppendLine($"- **Host Memory:** {HostMemorySummary}");
            sb.AppendLine($"- **Security Policy:** {SecurityPolicySummary}");
            sb.AppendLine($"- **Process Footprint:** {AppFootprintSummary} ({PollingStateSummary})");
            sb.AppendLine();
            sb.AppendLine("| Service | Port | Category | Status | Latency | PID / Process | Bind | Notes |");
            sb.AppendLine("| :--- | :---: | :--- | :--- | :---: | :--- | :---: | :--- |");

            foreach (var node in _allNodes)
            {
                string procCol = node.Pid is int pid ? $"{node.ProcessName} ({pid})" : "--";
                string bindCol = string.IsNullOrWhiteSpace(node.BindAddress)
                    ? "--"
                    : (node.IsLanExposed ? $"LAN {node.BindAddress}" : node.BindAddress);
                string notesCol = !string.IsNullOrWhiteSpace(node.ModelSummary) ? node.ModelSummary! : node.DetailText;
                sb.AppendLine($"| {node.Name} | :{node.Port} | {node.Category} | {node.StatusLabel} | {node.LatencyLabel} | {procCol} | {bindCol} | {notesCol} |");
            }

            return sb.ToString();
        }

        private async Task RefreshAllAsync()
        {
            if (IsProbing)
            {
                return;
            }

            IsProbing = true;
            _probeCts?.Cancel();
            _probeCts?.Dispose();
            _probeCts = new CancellationTokenSource();

            try
            {
                foreach (var node in _allNodes)
                {
                    node.StatusLabel = "Probing...";
                }

                HostMemorySummary = LocalServiceProbe.GetHostMemorySummary();
                RefreshAppFootprint();

                var configs = _allNodes.Select(n => n.Config).ToArray();
                var results = await LocalServiceProbe.ProbeAllAsync(configs, _probeCts.Token);

                int onlineCount = 0;
                int lanExposedCount = 0;
                for (int i = 0; i < _allNodes.Count && i < results.Length; i++)
                {
                    _allNodes[i].ApplyProbeResult(results[i]);
                    if (results[i].IsOnline)
                    {
                        onlineCount++;
                        if (results[i].IsLanExposed)
                        {
                            lanExposedCount++;
                        }
                    }
                }

                OnlineCountSummary = $"{onlineCount} / {_allNodes.Count} Online (Loopback 127.0.0.1)";
                SecurityPolicySummary = lanExposedCount > 0
                    ? $"WARNING: {lanExposedCount} service(s) bound to LAN (0.0.0.0)"
                    : "127.0.0.1 Loopback-Only · <= 250ms Probe Guard";
                LastProbeSummary = $"Last probe: {DateTime.Now:HH:mm:ss} local";
                ApplyFilter(FilterQuery, SelectedSection);
            }
            catch (OperationCanceledException)
            {
                LastProbeSummary = "Last probe: cancelled";
            }
            finally
            {
                IsProbing = false;
            }
        }

        private async Task ExportSnapshotAsync()
        {
            try
            {
                RefreshAppFootprint();
                var previousSnapshot = ServiceConfigStore.TryLoadLatestSnapshot();

                string snapshotDir = ServiceConfigStore.GetSnapshotsDirectory();
                Directory.CreateDirectory(snapshotDir);
                string latestPath = ServiceConfigStore.GetLatestSnapshotPath();
                string archivePath = Path.Combine(snapshotDir, $"snapshot-{DateTime.Now:yyyyMMdd-HHmmss}.json");

                var snapshot = new WorkstationSnapshotDto
                {
                    TimestampUtc = DateTimeOffset.UtcNow.ToString("O"),
                    PackageIdentity = PackageIdentitySummary,
                    HostMemory = HostMemorySummary,
                    SecurityPolicy = SecurityPolicySummary,
                    OnlineCount = _allNodes.Count(n => n.IsOnline),
                    TotalCount = _allNodes.Count,
                    AppWorkingSetMb = GetCurrentProcessMemoryMb(),
                    AppUptime = FormatUptime(DateTimeOffset.UtcNow - _appStartUtc),
                    PollingState = PollingStateSummary,
                    SnapshotPath = latestPath,
                    Services = _allNodes.Select(n => new ServiceStatusSnapshotDto
                    {
                        Id = n.Id,
                        Name = n.Name,
                        Port = n.Port,
                        Category = n.Category,
                        EndpointUrl = n.EndpointUrl,
                        IsOnline = n.IsOnline,
                        Status = n.StatusLabel,
                        Latency = n.LatencyLabel,
                        Pid = n.Pid,
                        ProcessName = n.ProcessName,
                        BindAddress = n.BindAddress,
                        IsLanExposed = n.IsLanExposed,
                        ModelSummary = n.ModelSummary
                    }).ToList()
                };

                string json = JsonSerializer.Serialize(snapshot, WorkstationJsonContext.Relaxed.WorkstationSnapshotDto);
                await File.WriteAllTextAsync(latestPath, json);
                await File.WriteAllTextAsync(archivePath, json);

                LastSnapshotPath = latestPath;
                LastSnapshotJson = json;
                SnapshotDiffSummary = BuildDiffSummary(previousSnapshot, snapshot);
                SnapshotStatus = $"Exported snapshot ({DateTime.Now:HH:mm:ss}) · {Path.GetFileName(archivePath)}";
            }
            catch (Exception ex)
            {
                SnapshotStatus = $"Snapshot failed: {ex.Message}";
            }
        }

        private void EnsureExistingSnapshotLoaded()
        {
            if (!string.IsNullOrWhiteSpace(LastSnapshotJson))
            {
                return;
            }

            string latestPath = ServiceConfigStore.GetLatestSnapshotPath();
            string candidate = File.Exists(latestPath)
                ? latestPath
                : Path.Combine(ServiceConfigStore.GetSnapshotsDirectory(), "snapshot.json");

            if (!File.Exists(candidate))
            {
                return;
            }

            try
            {
                LastSnapshotPath = candidate;
                LastSnapshotJson = File.ReadAllText(candidate);
                SnapshotStatus = $"Loaded previous snapshot ({File.GetLastWriteTime(candidate):HH:mm:ss})";
            }
            catch
            {
                // Ignore read failure on stale snapshot preview
            }
        }

        private void PersistConfiguredServices()
        {
            var list = _allNodes.Select(n => n.Config).ToList();
            ServiceConfigStore.SaveServices(list);
        }

        private static string BuildDiffSummary(WorkstationSnapshotDto? previous, WorkstationSnapshotDto current)
        {
            if (previous is null)
            {
                return "Baseline snapshot saved (export again later to compare deltas).";
            }

            var prevById = previous.Services.ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);
            var changes = new List<string>();

            int onlineDelta = current.OnlineCount - previous.OnlineCount;
            if (onlineDelta != 0)
            {
                string sign = onlineDelta > 0 ? "+" : string.Empty;
                changes.Add($"Online services: {previous.OnlineCount} -> {current.OnlineCount} ({sign}{onlineDelta})");
            }

            foreach (var currSvc in current.Services)
            {
                if (!prevById.TryGetValue(currSvc.Id, out var prevSvc))
                {
                    changes.Add($"+ Added {currSvc.Name} (:{currSvc.Port})");
                    continue;
                }

                if (prevSvc.IsOnline != currSvc.IsOnline)
                {
                    changes.Add(currSvc.IsOnline
                        ? $"UP: {currSvc.Name} (:{currSvc.Port}) came online ({currSvc.Latency})"
                        : $"DOWN: {currSvc.Name} (:{currSvc.Port}) went offline");
                }
                else if (prevSvc.IsOnline && currSvc.IsOnline &&
                         TryParseLatencyMs(prevSvc.Latency, out long prevMs) &&
                         TryParseLatencyMs(currSvc.Latency, out long currMs) &&
                         Math.Abs(currMs - prevMs) >= 15)
                {
                    long delta = currMs - prevMs;
                    string sign = delta > 0 ? "+" : string.Empty;
                    changes.Add($"Latency: {currSvc.Name} {prevMs}ms -> {currMs}ms ({sign}{delta}ms)");
                }

                if (prevSvc.IsLanExposed != currSvc.IsLanExposed)
                {
                    changes.Add(currSvc.IsLanExposed
                        ? $"WARNING: {currSvc.Name} now exposed on {currSvc.BindAddress}"
                        : $"Secured: {currSvc.Name} back on loopback");
                }
            }

            return changes.Count == 0
                ? "No service state changes vs previous snapshot."
                : string.Join(Environment.NewLine, changes);
        }

        private static bool TryParseLatencyMs(string? text, out long ms)
        {
            ms = 0;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string trimmed = text.Replace("ms", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
            return long.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out ms);
        }

        private static double GetCurrentProcessMemoryMb()
        {
            using var proc = Process.GetCurrentProcess();
            return Math.Round(proc.WorkingSet64 / (1024.0 * 1024.0), 1);
        }

        private static string FormatUptime(TimeSpan elapsed)
        {
            if (elapsed.TotalHours >= 1)
            {
                return $"{(int)elapsed.TotalHours}h {elapsed.Minutes:D2}m";
            }

            return $"{elapsed.Minutes:D2}m {elapsed.Seconds:D2}s";
        }
    }
}
