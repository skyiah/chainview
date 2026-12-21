using System;
using System.Collections.Concurrent;
using Sres.Net.EEIP;

namespace ChainView;

/// <summary>
/// EtherNet/IP transport using explicit messaging (EEIP.NET).
/// Methods are intended to be called directly by the state machine polling logic.
/// Devices are identified by the last octet of their IP address (NodeId).
/// </summary>
public sealed class EtherNetIPTransport : AmTransport, IDisposable
{
    private readonly ConcurrentDictionary<byte, DeviceSession> _sessions = new();
    private readonly string _subnetPrefix;
    private bool _disposed;

    public EtherNetIPTransport(string subnetPrefix = "192.168.1.")
    {
        _subnetPrefix = subnetPrefix.EndsWith(".") ? subnetPrefix : subnetPrefix + ".";
    }

    /// <summary>
    /// Ensure a session exists for the given NodeId (last IP octet).
    /// Called by the state machine before read/write.
    /// </summary>
    public void EnsureSession(byte nodeId)
    {
        if (_sessions.ContainsKey(nodeId))
            return;

        var ip = _subnetPrefix + nodeId;
        var client = new EEIPClient();
        client.IPAddress = ip;
        client.RegisterSession();

        _sessions[nodeId] = new DeviceSession
        {
            NodeId = nodeId,
            IpAddress = ip,
            Client = client
        };
    }

    /// <summary>
    /// Read an Assembly instance (explicit GetAttributeSingle on Class 0x04).
    /// Returns the raw bytes, or null if the session is unavailable.
    /// </summary>
    public byte[]? ReadAssembly(byte nodeId, int instanceId)
    {
        if (!_sessions.TryGetValue(nodeId, out var session) || session.Client == null)
            return null;

        try
        {
            return session.Client.AssemblyObject.getInstance(instanceId);
        }
        catch
        {
            // Session may have dropped; mark for re-establishment on next EnsureSession
            InvalidateSession(nodeId);
            return null;
        }
    }

    /// <summary>
    /// Write an Assembly instance (explicit SetAttributeSingle on Class 0x04).
    /// </summary>
    public bool WriteAssembly(byte nodeId, int instanceId, byte[] data)
    {
        if (!_sessions.TryGetValue(nodeId, out var session) || session.Client == null)
            return false;

        try
        {
            session.Client.AssemblyObject.setInstance(instanceId, data);
            return true;
        }
        catch
        {
            InvalidateSession(nodeId);
            return false;
        }
    }

    /// <summary>
    /// Generic explicit read: GetAttributeSingle(class, instance, attribute).
    /// Useful when the device does not expose data via a standard Assembly.
    /// </summary>
    public byte[]? GetAttribute(byte nodeId, int classId, int instanceId, int attributeId)
    {
        if (!_sessions.TryGetValue(nodeId, out var session) || session.Client == null)
            return null;

        try
        {
            return session.Client.GetAttributeSingle(classId, instanceId, attributeId);
        }
        catch
        {
            InvalidateSession(nodeId);
            return null;
        }
    }

    /// <summary>
    /// Generic explicit write: SetAttributeSingle(class, instance, attribute, data).
    /// </summary>
    public bool SetAttribute(byte nodeId, int classId, int instanceId, int attributeId, byte[] data)
    {
        if (!_sessions.TryGetValue(nodeId, out var session) || session.Client == null)
            return false;

        try
        {
            session.Client.SetAttributeSingle(classId, instanceId, attributeId, data);
            return true;
        }
        catch
        {
            InvalidateSession(nodeId);
            return false;
        }
    }

    /// <summary>
    /// Drop a session so the next EnsureSession will re-establish it.
    /// </summary>
    public void InvalidateSession(byte nodeId)
    {
        if (_sessions.TryRemove(nodeId, out var session))
        {
            session.Dispose();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        foreach (var session in _sessions.Values)
        {
            session.Dispose();
        }
        _sessions.Clear();
    }

    private sealed class DeviceSession : IDisposable
    {
        public byte NodeId { get; init; }
        public string IpAddress { get; init; } = "";
        public EEIPClient? Client { get; init; }

        public void Dispose()
        {
            if (Client == null) return;
            try
            {
                Client.UnRegisterSession();
            }
            catch
            {
                /* ignore */
            }
        }
    }
}

class Test
{
    // In your state machine / polling class
    private readonly EtherNetIPTransport _eip = new("192.168.1.");

    public void PollNode(byte nodeId, int inputAssembly, int outputAssembly, byte[]? outputsToWrite)
    {
        _eip.EnsureSession(nodeId);

        // Read inputs
        var inputs = _eip.ReadAssembly(nodeId, inputAssembly);
        if (inputs != null)
        {
            // process inputs...
        }

        // Write outputs (if any)
        if (outputsToWrite != null)
        {
            _eip.WriteAssembly(nodeId, outputAssembly, outputsToWrite);
        }
    }
}