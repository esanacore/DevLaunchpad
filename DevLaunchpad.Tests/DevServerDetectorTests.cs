// Copyright (c) Eric Sanacore
// SPDX-License-Identifier: GPL-3.0-only

using System.Linq;
using System.Net;
using Xunit;

namespace DevLaunchpad.Tests;

/// <summary>
/// Tests for <see cref="DevServerDetector"/>'s pure logic: which listeners count as dev
/// servers and how configured URLs are de-duplicated. No sockets are opened.
/// </summary>
public sealed class DevServerDetectorTests
{
    [Fact]
    public void FromListeners_KeepsOnlyKnownDevPorts_SortedAndDistinct()
    {
        IPEndPoint[] listeners =
        [
            new(IPAddress.Loopback, 5173),
            new(IPAddress.Any, 445),            // SMB, not a dev port
            new(IPAddress.IPv6Loopback, 5173),  // same port on IPv6
            new(IPAddress.Any, 3000),
            new(IPAddress.Any, 135),            // RPC, not a dev port
        ];

        var servers = DevServerDetector.FromListeners(listeners);

        Assert.Equal([3000, 5173], servers.Select(s => s.Port));
        Assert.Equal("Vite", servers[1].Hint);
        Assert.Equal("http://localhost:5173", servers[1].Url);
    }

    [Fact]
    public void FromListeners_Empty_ReturnsEmpty()
    {
        Assert.Empty(DevServerDetector.FromListeners([]));
    }

    [Fact]
    public void BuildUrl_AspNetHttpsPort_UsesHttps()
    {
        Assert.Equal("https://localhost:5001", DevServerDetector.BuildUrl(5001));
        Assert.Equal("http://localhost:4200", DevServerDetector.BuildUrl(4200));
    }

    [Fact]
    public void ExcludeConfigured_DropsPortsAlreadyConfiguredOnLocalhost()
    {
        var detected = DevServerDetector.FromListeners(
        [
            new IPEndPoint(IPAddress.Loopback, 5173),
            new IPEndPoint(IPAddress.Loopback, 8000),
            new IPEndPoint(IPAddress.Loopback, 4200),
        ]);

        NamedUrl[] configured =
        [
            new() { Title = "Frontend", Url = "http://localhost:5173" },
            new() { Title = "API", Url = "http://127.0.0.1:8000/docs" },
            new() { Title = "Remote", Url = "http://myserver:4200" },
            new() { Title = "Broken", Url = "not a url" },
        ];

        var remaining = DevServerDetector.ExcludeConfigured(detected, configured);

        Assert.Equal([4200], remaining.Select(s => s.Port));
    }

    [Fact]
    public void ExcludeConfigured_NullConfig_KeepsAll()
    {
        var detected = DevServerDetector.FromListeners([new IPEndPoint(IPAddress.Loopback, 6006)]);
        Assert.Single(DevServerDetector.ExcludeConfigured(detected, null));
    }

    [Fact]
    public void Detect_OnThisMachine_DoesNotThrow()
    {
        Assert.NotNull(DevServerDetector.Detect());
    }
}
