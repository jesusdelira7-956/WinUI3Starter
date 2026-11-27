using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace WinUI3Starter.Models
{
    public sealed record ServiceEndpointConfig(
        string Id,
        string Name,
        int Port,
        string Category,
        string HealthPath,
        string Description)
    {
        public string EndpointUrl => $"http://127.0.0.1:{Port}{HealthPath}";
    }

    public sealed record ServiceProbeResult(
        bool IsOnline,
        string StatusLabel,
        string LatencyLabel,
        string DetailText,
        long LatencyMs);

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
    }

    public sealed class WorkstationSnapshotDto
    {
        public required string TimestampUtc { get; init; }
        public required string PackageIdentity { get; init; }
        public required string HostMemory { get; init; }
        public required string SecurityPolicy { get; init; }
        public required int OnlineCount { get; init; }
        public required int TotalCount { get; init; }
        public required IReadOnlyList<ServiceStatusSnapshotDto> Services { get; init; }
    }

    [JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    [JsonSerializable(typeof(WorkstationSnapshotDto))]
    public sealed partial class WorkstationJsonContext : JsonSerializerContext
    {
    }
}
