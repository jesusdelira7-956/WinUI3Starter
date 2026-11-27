using CommunityToolkit.Mvvm.ComponentModel;
using WinUI3Starter.Models;

namespace WinUI3Starter.ViewModels
{
    public sealed partial class ServiceNodeViewModel : ObservableObject
    {
        private bool _isOnline;
        private string _statusLabel = "Probing...";
        private string _latencyLabel = "--";
        private string _detailText = "Awaiting loopback probe";

        public ServiceNodeViewModel(ServiceEndpointConfig config)
        {
            Id = config.Id;
            Name = config.Name;
            Port = config.Port;
            PortLabel = $":{config.Port}";
            Category = config.Category;
            EndpointUrl = config.EndpointUrl;
            Description = config.Description;
            SearchKey = $"{config.Name} {config.Port} {config.Category} {config.EndpointUrl} {config.Description}";
        }

        public string Id { get; }
        public string Name { get; }
        public int Port { get; }
        public string PortLabel { get; }
        public string Category { get; }
        public string EndpointUrl { get; }
        public string Description { get; }
        public string SearchKey { get; }

        public bool IsOnline
        {
            get => _isOnline;
            set => SetProperty(ref _isOnline, value);
        }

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

        public void ApplyProbeResult(ServiceProbeResult result)
        {
            IsOnline = result.IsOnline;
            StatusLabel = result.StatusLabel;
            LatencyLabel = result.LatencyLabel;
            DetailText = result.DetailText;
        }
    }
}
