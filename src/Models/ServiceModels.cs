using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WinUI3Starter.Models
{
    public sealed record ServiceEndpointConfig(
        string Id,
        string Name,
        int Port,
        string Category,
        string HealthPath,
        string Description,
        bool SupportsBrowserLaunch = true,
        string? StartCommand = null,
        string? StartArguments = null,
        string? WorkingDirectory = null)
    {
        public string NormalizedHealthPath => NormalizeHealthPath(HealthPath);

        public string EndpointUrl => $"http://127.0.0.1:{Port}{NormalizedHealthPath}";

        public string LaunchUrl => $"http://127.0.0.1:{Port}/";

        public bool HasStartCommand => !string.IsNullOrWhiteSpace(StartCommand);

        public static string NormalizeHealthPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return "/";
            }

            string trimmed = path.Trim();
            return trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
        }
    }

    public sealed record TcpPortOwnership(
        int Port,
        int Pid,
        string ProcessName,
        string? ExecutablePath,
        double WorkingSetMb,
        string BindAddress,
        bool IsLanExposed);

    public sealed record ServiceProbeResult(
        bool IsOnline,
        string StatusLabel,
        string LatencyLabel,
        string DetailText,
        long LatencyMs,
        int? Pid = null,
        string? ProcessName = null,
        string? ExecutablePath = null,
        double? ProcessMemoryMb = null,
        string? BindAddress = null,
        bool IsLanExposed = false,
        string? ModelSummary = null);

    public sealed class ServiceEndpointConfigDto
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
        public required int Port { get; init; }
        public required string Category { get; init; }
        public required string HealthPath { get; init; }
        public required string Description { get; init; }
        public bool SupportsBrowserLaunch { get; init; } = true;
        public string? StartCommand { get; init; }
        public string? StartArguments { get; init; }
        public string? WorkingDirectory { get; init; }

        public ServiceEndpointConfig ToConfig() => new(
            Id: Id,
            Name: Name,
            Port: Port,
            Category: Category,
            HealthPath: ServiceEndpointConfig.NormalizeHealthPath(HealthPath),
            Description: Description,
            SupportsBrowserLaunch: SupportsBrowserLaunch,
            StartCommand: string.IsNullOrWhiteSpace(StartCommand) ? null : StartCommand.Trim(),
            StartArguments: string.IsNullOrWhiteSpace(StartArguments) ? null : StartArguments.Trim(),
            WorkingDirectory: string.IsNullOrWhiteSpace(WorkingDirectory) ? null : WorkingDirectory.Trim());

        public static ServiceEndpointConfigDto FromConfig(ServiceEndpointConfig config) => new()
        {
            Id = config.Id,
            Name = config.Name,
            Port = config.Port,
            Category = config.Category,
            HealthPath = config.NormalizedHealthPath,
            Description = config.Description,
            SupportsBrowserLaunch = config.SupportsBrowserLaunch,
            StartCommand = string.IsNullOrWhiteSpace(config.StartCommand) ? null : config.StartCommand.Trim(),
            StartArguments = string.IsNullOrWhiteSpace(config.StartArguments) ? null : config.StartArguments.Trim(),
            WorkingDirectory = string.IsNullOrWhiteSpace(config.WorkingDirectory) ? null : config.WorkingDirectory.Trim()
        };
    }

    public sealed class ServiceConfigFileDto
    {
        public int SchemaVersion { get; init; } = 1;
        public required List<ServiceEndpointConfigDto> Services { get; init; }
    }

    public sealed class OllamaModelEntry
    {
        public string? Name { get; init; }
        public string? Model { get; init; }
    }

    public sealed class OllamaTagsResponse
    {
        public List<OllamaModelEntry>? Models { get; init; }
    }

    public sealed class OpenAiModelEntry
    {
        public string? Id { get; init; }
    }

    public sealed class OpenAiModelsResponse
    {
        public List<OpenAiModelEntry>? Data { get; init; }
    }

    public sealed class ServiceStatusSnapshotDto
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
        public required int Port { get; init; }
        public required string Category { get; init; }
        public required string EndpointUrl { get; init; }
        public required bool IsOnline { get; init; }
        public required string Status { get; init; }
        public required string Latency { get; init; }
        public int? Pid { get; init; }
        public string? ProcessName { get; init; }
        public string? BindAddress { get; init; }
        public bool IsLanExposed { get; init; }
        public string? ModelSummary { get; init; }
    }

    public sealed class WorkstationSnapshotDto
    {
        public required string TimestampUtc { get; init; }
        public required string PackageIdentity { get; init; }
        public required string HostMemory { get; init; }
        public required string SecurityPolicy { get; init; }
        public required int OnlineCount { get; init; }
        public required int TotalCount { get; init; }
        public double AppWorkingSetMb { get; init; }
        public string? AppUptime { get; init; }
        public string? PollingState { get; init; }
        public string? SnapshotPath { get; init; }
        public required List<ServiceStatusSnapshotDto> Services { get; init; }
    }

    [JsonSourceGenerationOptions(
        WriteIndented = true,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonSerializable(typeof(WorkstationSnapshotDto))]
    [JsonSerializable(typeof(ServiceConfigFileDto))]
    [JsonSerializable(typeof(OllamaTagsResponse))]
    [JsonSerializable(typeof(OpenAiModelsResponse))]
    public sealed partial class WorkstationJsonContext : JsonSerializerContext
    {
        public static WorkstationJsonContext Relaxed { get; } = new(new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
    }
}
