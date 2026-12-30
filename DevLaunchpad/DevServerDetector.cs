// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;

namespace DevLaunchpad;

/// <summary>
/// Finds dev servers that are running right now by checking which well-known dev ports have a
/// TCP listener on this machine (Vite on 5173, Angular on 4200, and so on). It reads the OS
/// listener table only: no connection is made and nothing leaves the machine.
/// </summary>
internal static class DevServerDetector
{
    /// <summary>
    /// Ports that dev tools use by default, with a hint about which tool usually owns them.
    /// Only these ports are reported, so system services on other ports never show up.
    /// </summary>
    internal static readonly IReadOnlyDictionary<int, string> KnownDevPorts = new Dictionary<int, string>
    {
        [1313] = "Hugo",
        [3000] = "Node, React, Next.js, Rails",
        [3001] = "Node",
        [4000] = "Jekyll, Phoenix",
        [4200] = "Angular",
        [4321] = "Astro",
        [5000] = "Flask, ASP.NET",
        [5001] = "ASP.NET (https)",
        [5173] = "Vite",
        [5174] = "Vite",
        [6006] = "Storybook",
        [7071] = "Azure Functions",
        [8000] = "Django, FastAPI, uvicorn",
        [8080] = "HTTP dev server",
        [8081] = "Metro, HTTP dev server",
        [8888] = "Jupyter",
        [9000] = "PHP, SonarQube",
    };

    /// <summary>
    /// Reads the current TCP listeners and returns the ones on known dev ports.
    /// Returns an empty list if the listener table cannot be read.
    /// </summary>
    public static List<DetectedServer> Detect()
    {
        try
        {
            IPEndPoint[] listeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
            return FromListeners(listeners);
        }
        catch (Exception ex)
        {
            DevLaunchpadConfig.WriteDebugLog($"Dev server detection failed: {ex.Message}");
            return [];
        }
    }

    /// <summary>
    /// Turns raw listener endpoints into one entry per known dev port, sorted by port.
    /// Pure function so it can be tested without real sockets.
    /// </summary>
    internal static List<DetectedServer> FromListeners(IEnumerable<IPEndPoint> listeners)
    {
        return listeners
            .Select(endpoint => endpoint.Port)
            .Where(KnownDevPorts.ContainsKey)
            .Distinct()
            .OrderBy(port => port)
            .Select(port => new DetectedServer(port, KnownDevPorts[port], BuildUrl(port)))
            .ToList();
    }

    /// <summary>
    /// Removes servers whose port is already covered by a configured localhost URL, so the
    /// Local Servers page does not list the same server twice.
    /// </summary>
    internal static List<DetectedServer> ExcludeConfigured(IEnumerable<DetectedServer> detected, IEnumerable<NamedUrl>? configured)
    {
        var configuredPorts = new HashSet<int>();
        foreach (var entry in configured ?? [])
        {
            if (Uri.TryCreate(entry.Url, UriKind.Absolute, out Uri? uri) && IsLocalHost(uri.Host))
            {
                configuredPorts.Add(uri.Port);
            }
        }

        return detected.Where(server => !configuredPorts.Contains(server.Port)).ToList();
    }

    /// <summary>The port's well-known https dev ports use https; everything else uses http.</summary>
    internal static string BuildUrl(int port)
        => port == 5001 ? $"https://localhost:{port}" : $"http://localhost:{port}";

    private static bool IsLocalHost(string host)
        => host is "localhost" or "127.0.0.1" or "[::1]" or "::1" or "0.0.0.0";
}

/// <summary>A dev server found listening on a known port.</summary>
internal readonly record struct DetectedServer(int Port, string Hint, string Url);
