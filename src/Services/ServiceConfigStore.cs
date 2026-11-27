using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using WinUI3Starter.Infrastructure.Diagnostics;
using WinUI3Starter.Models;

namespace WinUI3Starter.Services
{
    public static class ServiceConfigStore
    {
        public static string GetSnapshotsDirectory() =>
            Path.Combine(CrashAndLifecycleGuard.GetAppDataRoot(), "Snapshots");

        public static string GetLogsDirectory() =>
            CrashAndLifecycleGuard.GetLogsDirectory();

        public static string GetServicesConfigPath() =>
            Path.Combine(CrashAndLifecycleGuard.GetAppDataRoot(), "services.json");

        public static string GetLatestSnapshotPath() =>
            Path.Combine(GetSnapshotsDirectory(), "snapshot-latest.json");

        public static List<ServiceEndpointConfig> LoadOrSeedDefaults()
        {
            string configPath = GetServicesConfigPath();
            if (File.Exists(configPath))
            {
                try
                {
                    string json = File.ReadAllText(configPath);
                    var dto = JsonSerializer.Deserialize(json, WorkstationJsonContext.Relaxed.ServiceConfigFileDto);
                    if (dto?.Services is { Count: > 0 })
                    {
                        var loaded = new List<ServiceEndpointConfig>(dto.Services.Count);
                        foreach (var item in dto.Services)
                        {
                            if (item.Port is >= 1 and <= 65535 && !string.IsNullOrWhiteSpace(item.Name))
                            {
                                loaded.Add(item.ToConfig());
                            }
                        }

                        if (loaded.Count > 0)
                        {
                            return loaded;
                        }
                    }
                }
                catch
                {
                    // Fall back to seeding canonical defaults if config file is corrupt
                }
            }

            var defaults = new List<ServiceEndpointConfig>(LocalServiceProbe.GetCanonicalEndpoints());
            SaveServices(defaults);
            return defaults;
        }

        public static void SaveServices(IReadOnlyList<ServiceEndpointConfig> services)
        {
            ArgumentNullException.ThrowIfNull(services);

            var dtoList = new List<ServiceEndpointConfigDto>(services.Count);
            foreach (var service in services)
            {
                dtoList.Add(ServiceEndpointConfigDto.FromConfig(service));
            }

            var fileDto = new ServiceConfigFileDto
            {
                SchemaVersion = 1,
                Services = dtoList
            };

            string configPath = GetServicesConfigPath();
            string? dir = Path.GetDirectoryName(configPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(fileDto, WorkstationJsonContext.Relaxed.ServiceConfigFileDto);
            File.WriteAllText(configPath, json);
        }

        public static WorkstationSnapshotDto? TryLoadLatestSnapshot()
        {
            string latestPath = GetLatestSnapshotPath();
            if (File.Exists(latestPath))
            {
                return TryReadSnapshot(latestPath);
            }

            string legacyPath = Path.Combine(GetSnapshotsDirectory(), "snapshot.json");
            if (File.Exists(legacyPath))
            {
                return TryReadSnapshot(legacyPath);
            }

            return null;
        }

        private static WorkstationSnapshotDto? TryReadSnapshot(string path)
        {
            try
            {
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize(json, WorkstationJsonContext.Relaxed.WorkstationSnapshotDto);
            }
            catch
            {
                return null;
            }
        }
    }
}
