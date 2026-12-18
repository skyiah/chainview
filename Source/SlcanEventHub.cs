using System;
using System.Globalization;
using System.IO.Ports;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace ChainView;

public sealed class SlcanEventHub : IAsyncDisposable, IEventHub
{
    private readonly SerialPort _port;

    private readonly CancellationTokenSource _cts = new();

    private Thread _readerThread;

    public ChannelReader<CanFrame> Frames => _channel.Reader;

    private readonly Channel<CanFrame> _channel = Channel.CreateUnbounded<CanFrame>(
        new UnboundedChannelOptions
        {
            SingleWriter = true,
            SingleReader = false
        });

    public SlcanEventHub(string portName, int serialBaudRate = 115200)
    {
        _port = new SerialPort(portName, serialBaudRate)
        {
            NewLine = "\r"
        };
    }

    public void Start()
    {
        _port.Open();

        //
        // Example:
        // S6 = 500 kbps
        // O  = Open CAN channel
        //
        _port.Write("S6\r");
        _port.Write("O\r");

        _readerThread = new Thread(ReadLoop)
        {
            IsBackground = true,
            Name = "SLCAN Reader"
        };

        _readerThread.Start();
    }

    private void ReadLoop()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                string line = _port.ReadLine().Trim();

                if (TryParseSlcan(line, out var frame))
                {
                    _channel.Writer.TryWrite(frame);
                }
            }
            catch (TimeoutException)
            {
            }
            catch (Exception)
            {
            }
        }
    }


    private static bool TryParseSlcan(string text, out CanFrame frame)
    {
        frame = null!;

        //
        // Standard frame:
        //
        // t12381122334455667788
        //
        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (!text.StartsWith('t'))
            return false;

        try
        {
            uint canId = uint.Parse(text.Substring(1, 3), NumberStyles.HexNumber);

            int dlc = int.Parse(text.Substring(4, 1), NumberStyles.HexNumber);

            string dataHex = text.Substring(5, dlc * 2);

            byte[] data = new byte[dlc];

            for (int i = 0; i < dlc; i++)
            {
                data[i] = Convert.ToByte(dataHex.Substring(i * 2, 2), 16);
            }

            frame = new CanFrame(
                canId,
                data,
                DateTime.UtcNow
            );

            return true;
        }
        catch
        {
            return false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync();

        if (_readerThread != null)
        {
            if (_port.IsOpen)
            {
                try
                {
                    _port.Write("C\r");
                }
                catch
                {
                }
            }

            _port.Dispose();
            _cts.Dispose();
        }
    }
}