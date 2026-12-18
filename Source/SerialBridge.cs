using System;
using System.Globalization;
using System.IO.Ports;

namespace ChainView;

/// <summary>
/// custom serial protocol
/// </summary>
public class SerialBridge : IBridge
{
    private readonly SerialPort _port;


    public void Start()
    {
        _port.Open();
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


}