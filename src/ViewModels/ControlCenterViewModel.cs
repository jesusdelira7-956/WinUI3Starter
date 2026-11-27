using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        private readonly IReadOnlyList<ServiceEndpointConfig> _endpoints;
        private readonly List<ServiceNodeViewModel> _allNodes;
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
        private string _snapshotStatus = "No snapshot exported yet";

        public ControlCenterViewModel()
        {
            _endpoints = LocalServiceProbe.GetCanonicalEndpoints();
            _allNodes = _endpoints.Select(e => new ServiceNodeViewModel(e)).ToList();
            _filteredServices = _allNodes;
            _onlineCountSummary = $"0 / {_allNodes.Count} Online (Loopback 127.0.0.1)";
            _hostMemorySummary = LocalServiceProbe.GetHostMemorySummary();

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
            set => SetProperty(ref _isInspectorVisible, value);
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
            "Antigravity Control Center is a Native AOT WinUI 3 workstation hub for monitoring local 127.0.0.1 AI and developer services, host memory, and runtime diagnostics.";

        public void CancelActiveProbe()
        {
            _probeCts?.Cancel();
        }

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

        public string SnapshotStatus
        {
            get => _snapshotStatus;
            private set => SetProperty(ref _snapshotStatus, value);
        }

        public string PackageIdentitySummary =>
            CrashAndLifecycleGuard.HasPackageIdentity
                ? "MSIX Package Identity: Active (Notifications, AI & Shell APIs unlocked)"
                : "Unpackaged Mode: Active (Packaged-only APIs safely guarded)";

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
                var results = await LocalServiceProbe.ProbeAllAsync(_endpoints, _probeCts.Token);

                int onlineCount = 0;
                for (int i = 0; i < _allNodes.Count && i < results.Length; i++)
                {
                    _allNodes[i].ApplyProbeResult(results[i]);
                    if (results[i].IsOnline)
                    {
                        onlineCount++;
                    }
                }

                OnlineCountSummary = $"{onlineCount} / {_allNodes.Count} Online (Loopback 127.0.0.1)";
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
                var snapshot = new WorkstationSnapshotDto
                {
                    TimestampUtc = DateTimeOffset.UtcNow.ToString("O"),
                    PackageIdentity = PackageIdentitySummary,
                    HostMemory = HostMemorySummary,
                    SecurityPolicy = SecurityPolicySummary,
                    OnlineCount = _allNodes.Count(n => n.IsOnline),
                    TotalCount = _allNodes.Count,
                    Services = _allNodes.Select(n => new ServiceStatusSnapshotDto
                    {
                        Id = n.Id,
                        Name = n.Name,
                        Port = n.Port,
                        Category = n.Category,
                        EndpointUrl = n.EndpointUrl,
                        IsOnline = n.IsOnline,
                        Status = n.StatusLabel,
                        Latency = n.LatencyLabel
                    }).ToList()
                };

                string snapshotDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WinUI3Starter",
                    "Snapshots");
                Directory.CreateDirectory(snapshotDir);
                string snapshotPath = Path.Combine(snapshotDir, "snapshot.json");

                string json = JsonSerializer.Serialize(snapshot, WorkstationJsonContext.Default.WorkstationSnapshotDto);
                await File.WriteAllTextAsync(snapshotPath, json);
                SnapshotStatus = $"Exported snapshot ({DateTime.Now:HH:mm:ss})";
            }
            catch (Exception ex)
            {
                SnapshotStatus = $"Snapshot failed: {ex.Message}";
            }
        }
    }
}
