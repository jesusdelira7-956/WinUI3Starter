using CommunityToolkit.Mvvm.ComponentModel;
using WinUI3Starter.Models;
using WinUI3Starter.Services;

namespace WinUI3Starter.ViewModels
{
    public sealed partial class ServiceNodeViewModel : ObservableObject
    {
        private ServiceEndpointConfig _config;
        private bool _isOnline;
        private string _statusLabel = "Probing...";
        private string _latencyLabel = "--";
        private string _detailText = "Awaiting loopback probe";
        private int? _pid;
        private string? _processName;
        private string? _executablePath;
        private double? _processMemoryMb;
        private string? _bindAddress;
        private bool _isLanExposed;
        private string? _modelSummary;

        public ServiceNodeViewModel(ServiceEndpointConfig config)
        {
            _config = config;
        }

        public ServiceEndpointConfig Config => _config;
        public string Id => _config.Id;
        public string Name => _config.Name;
        public int Port => _config.Port;
        public string PortLabel => $":{_config.Port}";
        public string Category => _config.Category;
        public string EndpointUrl => _config.EndpointUrl;
        public string LaunchUrl => _config.LaunchUrl;
        public string Description => _config.Description;
        public bool SupportsBrowserLaunch => _config.SupportsBrowserLaunch;
        public bool HasStartCommand => _config.HasStartCommand;

        public string SearchKey =>
            $"{_config.Name} {_config.Port} {_config.Category} {_config.EndpointUrl} {_config.Description} {_processName} {_modelSummary}";

        public bool IsOnline
        {
            get => _isOnline;
            set
            {
                if (SetProperty(ref _isOnline, value))
                {
                    NotifyActionProperties();
                }
            }
        }

        public bool IsOffline => !_isOnline;

        public string StatusLabel
        {
            get => _statusLabel;
            set => SetProperty(ref _statusLabel, value);
        }

        public string LatencyLabel
        {
            get => _latencyLabel;
            set => SetProperty(ref _latencyLabel, value);
        }

        public string DetailText
        {
            get => _detailText;
            set => SetProperty(ref _detailText, value);
        }

        public int? Pid
        {
            get => _pid;
            private set
            {
                if (SetProperty(ref _pid, value))
                {
                    OnPropertyChanged(nameof(ProcessBadgeText));
                    OnPropertyChanged(nameof(CanStop));
                    OnPropertyChanged(nameof(CanRestart));
                }
            }
        }

        public string? ProcessName
        {
            get => _processName;
            private set
            {
                if (SetProperty(ref _processName, value))
                {
                    OnPropertyChanged(nameof(HasProcessInfo));
                    OnPropertyChanged(nameof(ProcessBadgeText));
                    OnPropertyChanged(nameof(CanStop));
                    OnPropertyChanged(nameof(CanRestart));
                }
            }
        }

        public string? ExecutablePath
        {
            get => _executablePath;
            private set
            {
                if (SetProperty(ref _executablePath, value))
                {
                    OnPropertyChanged(nameof(CanRestart));
                }
            }
        }

        public double? ProcessMemoryMb
        {
            get => _processMemoryMb;
            private set
            {
                if (SetProperty(ref _processMemoryMb, value))
                {
                    OnPropertyChanged(nameof(ProcessBadgeText));
                }
            }
        }

        public string? BindAddress
        {
            get => _bindAddress;
            private set
            {
                if (SetProperty(ref _bindAddress, value))
                {
                    OnPropertyChanged(nameof(ProcessBadgeText));
                    OnPropertyChanged(nameof(LanWarningText));
                }
            }
        }

        public bool IsLanExposed
        {
            get => _isLanExposed;
            private set
            {
                if (SetProperty(ref _isLanExposed, value))
                {
                    OnPropertyChanged(nameof(LanWarningText));
                }
            }
        }

        public string? ModelSummary
        {
            get => _modelSummary;
            private set
            {
                if (SetProperty(ref _modelSummary, value))
                {
                    OnPropertyChanged(nameof(HasModelSummary));
                }
            }
        }

        public bool HasProcessInfo => IsOnline && !string.IsNullOrWhiteSpace(ProcessName);

        public string ProcessBadgeText
        {
            get
            {
                if (!IsOnline || string.IsNullOrWhiteSpace(ProcessName))
                {
                    return string.Empty;
                }

                string memPart = ProcessMemoryMb is > 0 ? $" · {ProcessMemoryMb:F0} MB" : string.Empty;
                string bindPart = !string.IsNullOrWhiteSpace(BindAddress) ? $" · {BindAddress}" : string.Empty;
                string pidPart = Pid is int pid ? $" · PID {pid}" : string.Empty;
                return $"{ProcessName}{pidPart}{memPart}{bindPart}";
            }
        }

        public bool HasModelSummary => IsOnline && !string.IsNullOrWhiteSpace(ModelSummary);

        public string LanWarningText => IsLanExposed
            ? $"LAN {(string.IsNullOrWhiteSpace(BindAddress) ? "0.0.0.0" : BindAddress)}"
            : string.Empty;

        public bool CanOpenInBrowser => IsOnline && _config.SupportsBrowserLaunch;

        public bool CanStop =>
            IsOnline &&
            Pid is int pid &&
            !TcpProcessInspector.IsProtectedProcess(pid, ProcessName);

        public bool CanStart => !IsOnline && _config.HasStartCommand;

        public bool CanRestart =>
            IsOnline &&
            Pid is int pid &&
            !TcpProcessInspector.IsProtectedProcess(pid, ProcessName) &&
            (_config.HasStartCommand || !string.IsNullOrWhiteSpace(ExecutablePath));

        public void UpdateConfig(ServiceEndpointConfig updated)
        {
            _config = updated;
            OnPropertyChanged(nameof(Config));
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(Port));
            OnPropertyChanged(nameof(PortLabel));
            OnPropertyChanged(nameof(Category));
            OnPropertyChanged(nameof(EndpointUrl));
            OnPropertyChanged(nameof(LaunchUrl));
            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(SupportsBrowserLaunch));
            OnPropertyChanged(nameof(HasStartCommand));
            OnPropertyChanged(nameof(SearchKey));
            NotifyActionProperties();
        }

        public void ApplyProbeResult(ServiceProbeResult result)
        {
            Pid = result.Pid;
            ProcessName = result.ProcessName;
            ExecutablePath = result.ExecutablePath;
            ProcessMemoryMb = result.ProcessMemoryMb;
            BindAddress = result.BindAddress;
            IsLanExposed = result.IsLanExposed;
            ModelSummary = result.ModelSummary;

            IsOnline = result.IsOnline;
            StatusLabel = result.StatusLabel;
            LatencyLabel = result.LatencyLabel;
            DetailText = result.DetailText;
            NotifyActionProperties();
        }

        private void NotifyActionProperties()
        {
            OnPropertyChanged(nameof(IsOffline));
            OnPropertyChanged(nameof(HasProcessInfo));
            OnPropertyChanged(nameof(ProcessBadgeText));
            OnPropertyChanged(nameof(HasModelSummary));
            OnPropertyChanged(nameof(CanOpenInBrowser));
            OnPropertyChanged(nameof(CanStop));
            OnPropertyChanged(nameof(CanStart));
            OnPropertyChanged(nameof(CanRestart));
        }
    }
}
