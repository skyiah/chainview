using System;
using System.IO.BACnet;
using System.Linq;
using System.Net;

namespace ChainView;

// Assumes a BACnet library such as System.IO.BACnet or equivalent
// Adjust types (BacnetClient, BacnetObjectId, BacnetPropertyIds, etc.) to match the package you added.

public class BACnetBridge : IDisposable, IBridge
{
    private readonly BacnetClient _client;
    private bool _started;

    public BACnetBridge(int localPort = 0xBAC0)
    {
        var transport = new BacnetIpUdpProtocolTransport(localPort);
        _client = new BacnetClient(transport);
    }

    public void Start()
    {
        if (_started) return;
        _client.Start();
        _started = true;
    }

    public void Stop()
    {
        if (!_started) return;
        _client.Dispose();
        _started = false;
    }

    public object? Read(
        IPAddress deviceAddress,
        uint deviceInstance,
        BacnetObjectTypes objectType,
        uint objectInstance,
        BacnetPropertyIds propertyId)
    {
        var address = new BacnetAddress(BacnetAddressTypes.IP, deviceAddress.ToString());
        var objectId = new BacnetObjectId(objectType, objectInstance);

        if (!_client.ReadPropertyRequest(
                address,
                objectId,
                propertyId,
                out var values))
        {
            return null;
        }

        return values?.FirstOrDefault();
    }

    public bool Write(
        IPAddress deviceAddress,
        uint deviceInstance,
        BacnetObjectTypes objectType,
        uint objectInstance,
        BacnetPropertyIds propertyId,
        object value)
    {
        var address = new BacnetAddress(BacnetAddressTypes.IP, deviceAddress.ToString());
        var objectId = new BacnetObjectId(objectType, objectInstance);
        var bacnetValue = new BacnetValue(value);

        return _client.WritePropertyRequest(
            address,
            objectId,
            propertyId,
            new[] { bacnetValue });
    }

    public void Dispose() => Stop();
}