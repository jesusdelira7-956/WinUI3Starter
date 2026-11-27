using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using WinUI3Starter.Models;

namespace WinUI3Starter.Services
{
    public static partial class TcpProcessInspector
    {
        private const uint AF_INET = 2;
        private const uint AF_INET6 = 23;
        private const uint TCP_TABLE_OWNER_PID_LISTENER = 3;
        private const uint ERROR_INSUFFICIENT_BUFFER = 122;

        private static readonly HashSet<string> s_protectedProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "System",
            "Idle",
            "Registry",
            "smss",
            "csrss",
            "wininit",
            "services",
            "lsass",
            "svchost",
            "winlogon",
            "fontdrvhost",
            "dwm",
            "explorer",
            "Memory Compression"
        };

        public static Dictionary<int, TcpPortOwnership> GetListeningPorts()
        {
            var result = new Dictionary<int, TcpPortOwnership>();
            var processCache = new Dictionary<int, ProcessDetails>();

            CollectListeners(AF_INET, result, processCache);
            CollectListeners(AF_INET6, result, processCache);

            return result;
        }

        public static bool IsProtectedProcess(int pid, string? processName)
        {
            if (pid <= 4 || pid == Environment.ProcessId)
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(processName))
            {
                string trimmed = processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? processName[..^4]
                    : processName;

                if (s_protectedProcesses.Contains(trimmed))
                {
                    return true;
                }
            }

            return false;
        }

        private static unsafe void CollectListeners(
            uint addressFamily,
            Dictionary<int, TcpPortOwnership> result,
            Dictionary<int, ProcessDetails> processCache)
        {
            uint bufferSize = 0;
            uint rc = GetExtendedTcpTable(null, ref bufferSize, bOrder: false, addressFamily, TCP_TABLE_OWNER_PID_LISTENER, 0);
            if (rc != ERROR_INSUFFICIENT_BUFFER && rc != 0)
            {
                return;
            }

            if (bufferSize < sizeof(uint))
            {
                return;
            }

            // Allocate slightly extra room in case new sockets open between calls
            bufferSize += 1024;
            byte[] buffer = new byte[bufferSize];

            fixed (byte* pBuffer = buffer)
            {
                rc = GetExtendedTcpTable(pBuffer, ref bufferSize, bOrder: false, addressFamily, TCP_TABLE_OWNER_PID_LISTENER, 0);
                if (rc == ERROR_INSUFFICIENT_BUFFER && bufferSize > (uint)buffer.Length)
                {
                    buffer = new byte[bufferSize + 512];
                    bufferSize = (uint)buffer.Length;
                    fixed (byte* pRetry = buffer)
                    {
                        rc = GetExtendedTcpTable(pRetry, ref bufferSize, bOrder: false, addressFamily, TCP_TABLE_OWNER_PID_LISTENER, 0);
                        if (rc == 0)
                        {
                            ParseTable(pRetry, addressFamily, result, processCache);
                        }
                    }
                    return;
                }

                if (rc == 0)
                {
                    ParseTable(pBuffer, addressFamily, result, processCache);
                }
            }
        }

        private static unsafe void ParseTable(
            byte* pBuffer,
            uint addressFamily,
            Dictionary<int, TcpPortOwnership> result,
            Dictionary<int, ProcessDetails> processCache)
        {
            uint numEntries = *(uint*)pBuffer;
            byte* pRow = pBuffer + sizeof(uint);

            if (addressFamily == AF_INET)
            {
                var rows = (MibTcpRowOwnerPid*)pRow;
                for (uint i = 0; i < numEntries; i++)
                {
                    int port = DecodePort(rows[i].LocalPort);
                    int pid = unchecked((int)rows[i].OwningPid);
                    var ip = new IPAddress(rows[i].LocalAddr);
                    string bindAddr = ip.ToString();
                    bool lanExposed = ip.Equals(IPAddress.Any) || !IPAddress.IsLoopback(ip);

                    RecordPort(port, pid, bindAddr, lanExposed, result, processCache);
                }
            }
            else if (addressFamily == AF_INET6)
            {
                var rows = (MibTcp6RowOwnerPid*)pRow;
                for (uint i = 0; i < numEntries; i++)
                {
                    int port = DecodePort(rows[i].LocalPort);
                    int pid = unchecked((int)rows[i].OwningPid);
                    var addrSpan = new ReadOnlySpan<byte>(rows[i].LocalAddr, 16);
                    var ip = new IPAddress(addrSpan);
                    string bindAddr = ip.ToString();

                    bool lanExposed;
                    if (ip.IsIPv4MappedToIPv6)
                    {
                        var mapped = ip.MapToIPv4();
                        lanExposed = mapped.Equals(IPAddress.Any) || !IPAddress.IsLoopback(mapped);
                        bindAddr = mapped.ToString();
                    }
                    else
                    {
                        lanExposed = ip.Equals(IPAddress.IPv6Any) || !IPAddress.IsLoopback(ip);
                    }

                    RecordPort(port, pid, bindAddr, lanExposed, result, processCache);
                }
            }
        }

        private static void RecordPort(
            int port,
            int pid,
            string bindAddress,
            bool lanExposed,
            Dictionary<int, TcpPortOwnership> result,
            Dictionary<int, ProcessDetails> processCache)
        {
            if (port <= 0 || pid <= 0)
            {
                return;
            }

            if (!processCache.TryGetValue(pid, out var details))
            {
                details = ResolveProcessDetails(pid);
                processCache[pid] = details;
            }

            if (result.TryGetValue(port, out var existing))
            {
                // Preserve LAN exposure flag if any listener socket on this port binds outside loopback
                if (existing.IsLanExposed && !lanExposed)
                {
                    return;
                }
            }

            result[port] = new TcpPortOwnership(
                Port: port,
                Pid: pid,
                ProcessName: details.Name,
                ExecutablePath: details.ExecutablePath,
                WorkingSetMb: details.WorkingSetMb,
                BindAddress: bindAddress,
                IsLanExposed: lanExposed);
        }

        private static int DecodePort(uint rawNetworkPort) =>
            ((int)(rawNetworkPort & 0xFF) << 8) | (int)((rawNetworkPort >> 8) & 0xFF);

        private static ProcessDetails ResolveProcessDetails(int pid)
        {
            try
            {
                using var proc = Process.GetProcessById(pid);
                string name = proc.ProcessName;
                double workingSetMb = Math.Round(proc.WorkingSet64 / (1024.0 * 1024.0), 1);
                string? exePath = null;

                try
                {
                    exePath = proc.MainModule?.FileName;
                }
                catch
                {
                    // MainModule may throw Access Denied for elevated services or exited processes
                }

                return new ProcessDetails(name, exePath, workingSetMb);
            }
            catch
            {
                return new ProcessDetails($"PID {pid}", null, 0.0);
            }
        }

        private readonly record struct ProcessDetails(string Name, string? ExecutablePath, double WorkingSetMb);

        [StructLayout(LayoutKind.Sequential)]
        private struct MibTcpRowOwnerPid
        {
            public uint State;
            public uint LocalAddr;
            public uint LocalPort;
            public uint RemoteAddr;
            public uint RemotePort;
            public uint OwningPid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private unsafe struct MibTcp6RowOwnerPid
        {
            public fixed byte LocalAddr[16];
            public uint LocalScopeId;
            public uint LocalPort;
            public fixed byte RemoteAddr[16];
            public uint RemoteScopeId;
            public uint RemotePort;
            public uint State;
            public uint OwningPid;
        }

        [LibraryImport("iphlpapi.dll")]
        private static unsafe partial uint GetExtendedTcpTable(
            void* pTcpTable,
            ref uint pdwSize,
            [MarshalAs(UnmanagedType.Bool)] bool bOrder,
            uint ulAf,
            uint tableClass,
            uint reserved);
    }
}
