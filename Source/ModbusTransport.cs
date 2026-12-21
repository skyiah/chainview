using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using FluentModbus;

namespace ChainView;


/// <summary>
/// 
/// LoRa Transparent
/// 
/// 9600
/// 38400
/// 115200
/// 
/// </summary>
public class ModbusTransport : AmTransport
{
    async Task tcp()
    {
        // Local NIC/IP you want to use
        var localIp = IPAddress.Parse("192.168.10.100");

// Modbus device    
        var remoteIp = IPAddress.Parse("10.1.1.50");

        var tcpClient = new TcpClient(
            new IPEndPoint(localIp, 0)); // bind local IP

        await tcpClient.ConnectAsync(
            remoteIp,
            502);

// Let FluentModbus use the connected socket
        var modbusClient = new ModbusTcpClient();

        modbusClient.Initialize(
            tcpClient,
            ModbusEndianness.LittleEndian);
    }

    void rtu()
    {
        var client = new ModbusRtuClient
        {
            BaudRate = 9600,
            Parity = Parity.None,
            StopBits = StopBits.One
        };

        client.Connect("COM3");
        // client.Connect("/dev/ttyS0");
    }
}