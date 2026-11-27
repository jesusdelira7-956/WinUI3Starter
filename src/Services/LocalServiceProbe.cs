using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WinUI3Starter.Models;

namespace WinUI3Starter.Services
{
    public static partial class LocalServiceProbe
    {
        private static readonly HttpClient s_httpClient = CreateLoopbackHttpClient();

        public static IReadOnlyList<ServiceEndpointConfig> GetCanonicalEndpoints() =>
            new ServiceEndpointConfig[]
            {
                new("ollama", "Ollama Local Inference", 11434, "Local AI", "/api/tags", "Local LLM runtime and model serving API"),
                new("lm-studio", "LM Studio Server", 1234, "Local AI", "/v1/models", "OpenAI-compatible local inference server"),
                new("open-webui", "Open WebUI", 8080, "Local AI", "/health", "Self-hosted web workspace for local LLMs"),
                new("comfyui", "ComfyUI Studio", 8188, "Creative", "/", "Node-based local generative media pipeline"),
                new("local-api", "Local API Backend", 8000, "Backend", "/health", "FastAPI / Uvicorn / local REST API server"),
                new("vite-dev", "Vite Dev Server", 5173, "Frontend", "/", "Modern frontend HMR development server"),
                new("node-dev", "Next.js / Node Dev Server", 3000, "Frontend", "/", "Full-stack local web development server"),
                new("postgres", "PostgreSQL Local", 5432, "Database", "/", "Local relational database TCP listener", SupportsBrowserLaunch: false)
            };

        public static async Task<ServiceProbeResult[]> ProbeAllAsync(
            IReadOnlyList<ServiceEndpointConfig> endpoints,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(endpoints);

            Dictionary<int, TcpPortOwnership> tcpOwners;
            try
            {
                tcpOwners = await Task.Run(TcpProcessInspector.GetListeningPorts, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                tcpOwners = new Dictionary<int, TcpPortOwnership>();
            }

            var tasks = endpoints.Select(endpoint =>
            {
                tcpOwners.TryGetValue(endpoint.Port, out var owner);
                return ProbeSingleAsync(endpoint, owner, cancellationToken);
            });

            return await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        public static async Task<ServiceProbeResult> ProbeSingleAsync(
            ServiceEndpointConfig endpoint,
            TcpPortOwnership? owner,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(endpoint);

            if (!Uri.TryCreate(endpoint.EndpointUrl, UriKind.Absolute, out var uri) ||
                !string.Equals(uri.Host, "127.0.0.1", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Sovereign confinement violation: '{endpoint.EndpointUrl}' is not strictly loopback 127.0.0.1.");
            }

            var sw = Stopwatch.StartNew();
            try
            {
                using var tcpCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                tcpCts.CancelAfter(TimeSpan.FromMilliseconds(150));

                using var tcp = new TcpClient();
                await tcp.ConnectAsync(IPAddress.Loopback, endpoint.Port, tcpCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                return new ServiceProbeResult(
                    IsOnline: false,
                    StatusLabel: "Offline",
                    LatencyLabel: "--",
                    DetailText: "Port closed on 127.0.0.1",
                    LatencyMs: -1);
            }

            try
            {
                using var httpCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                httpCts.CancelAfter(TimeSpan.FromMilliseconds(250));

                using var response = await s_httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, httpCts.Token).ConfigureAwait(false);
                sw.Stop();
                long ms = Math.Max(1, sw.ElapsedMilliseconds);

                string? modelSummary = null;
                if (response.IsSuccessStatusCode && IsModelDiscoveryPath(endpoint.NormalizedHealthPath))
                {
                    modelSummary = await TryReadModelSummaryAsync(endpoint.NormalizedHealthPath, response, httpCts.Token).ConfigureAwait(false);
                }

                return new ServiceProbeResult(
                    IsOnline: true,
                    StatusLabel: "Online",
                    LatencyLabel: $"{ms} ms",
                    DetailText: $"HTTP {(int)response.StatusCode} via loopback",
                    LatencyMs: ms,
                    Pid: owner?.Pid,
                    ProcessName: owner?.ProcessName,
                    ExecutablePath: owner?.ExecutablePath,
                    ProcessMemoryMb: owner?.WorkingSetMb,
                    BindAddress: owner?.BindAddress,
                    IsLanExposed: owner?.IsLanExposed ?? false,
                    ModelSummary: modelSummary);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                sw.Stop();
                long ms = Math.Max(1, sw.ElapsedMilliseconds);
                return new ServiceProbeResult(
                    IsOnline: true,
                    StatusLabel: "Online (TCP)",
                    LatencyLabel: $"{ms} ms",
                    DetailText: "TCP port open on 127.0.0.1",
                    LatencyMs: ms,
                    Pid: owner?.Pid,
                    ProcessName: owner?.ProcessName,
                    ExecutablePath: owner?.ExecutablePath,
                    ProcessMemoryMb: owner?.WorkingSetMb,
                    BindAddress: owner?.BindAddress,
                    IsLanExposed: owner?.IsLanExposed ?? false);
            }
        }

        private static bool IsModelDiscoveryPath(string normalizedPath) =>
            string.Equals(normalizedPath, "/api/tags", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(normalizedPath, "/v1/models", StringComparison.OrdinalIgnoreCase);

        private static async Task<string?> TryReadModelSummaryAsync(
            string normalizedPath,
            HttpResponseMessage response,
            CancellationToken cancellationToken)
        {
            try
            {
                if (response.Content.Headers.ContentLength is > 262_144)
                {
                    return null;
                }

                string json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return null;
                }

                if (string.Equals(normalizedPath, "/api/tags", StringComparison.OrdinalIgnoreCase))
                {
                    var parsed = JsonSerializer.Deserialize(json, WorkstationJsonContext.Relaxed.OllamaTagsResponse);
                    var names = parsed?.Models?
                        .Select(m => m.Name ?? m.Model)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .Cast<string>()
                        .ToList();

                    return FormatModelSummary(names);
                }

                if (string.Equals(normalizedPath, "/v1/models", StringComparison.OrdinalIgnoreCase))
                {
                    var parsed = JsonSerializer.Deserialize(json, WorkstationJsonContext.Relaxed.OpenAiModelsResponse);
                    var names = parsed?.Data?
                        .Select(m => m.Id)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .Cast<string>()
                        .ToList();

                    return FormatModelSummary(names);
                }
            }
            catch
            {
                // Best-effort metadata inspection; ignore malformed payloads or timeouts
            }

            return null;
        }

        private static string? FormatModelSummary(List<string>? names)
        {
            if (names is null)
            {
                return null;
            }

            if (names.Count == 0)
            {
                return "0 models loaded";
            }

            if (names.Count == 1)
            {
                return $"1 model: {TruncateModelName(names[0])}";
            }

            return $"{names.Count} models ({TruncateModelName(names[0])}, +{names.Count - 1})";
        }

        private static string TruncateModelName(string name) =>
            name.Length <= 26 ? name : name[..23] + "...";

        public static unsafe string GetHostMemorySummary()
        {
            var status = new MEMORYSTATUSEX
            {
                dwLength = (uint)sizeof(MEMORYSTATUSEX)
            };

            if (!GlobalMemoryStatusEx(ref status))
            {
                return "RAM: unavailable";
            }

            double totalGb = status.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
            double availGb = status.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
            double usedGb = Math.Max(0.0, totalGb - availGb);
            return $"RAM: {usedGb:F1} / {totalGb:F1} GB ({status.dwMemoryLoad}% used, {availGb:F1} GB free)";
        }

        private static HttpClient CreateLoopbackHttpClient()
        {
            var handler = new SocketsHttpHandler
            {
                UseProxy = false,
                AllowAutoRedirect = false,
                ConnectTimeout = TimeSpan.FromMilliseconds(150)
            };
            return new HttpClient(handler, disposeHandler: true)
            {
                Timeout = TimeSpan.FromMilliseconds(250)
            };
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
    }
}
