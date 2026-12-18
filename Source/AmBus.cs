namespace ChainView;

public enum AmBus : short
{
    // Modbus RTU / TCP: reliability/performance envelope

    /// <summary>
    /// 9600
    /// </summary>
    ModbusRTURobust = 1,

    /// <summary>
    /// 38400
    /// </summary>
    ModbusRTUBalanced = 2,

    /// <summary>
    /// 115200
    /// </summary>
    ModbusRTUFast = 3,

    /// <summary>
    /// Gap class: Near
    /// Typical parameter region: SF7–SF8, BW 250–500 kHz
    /// Relative airtime: ~1×
    /// Use for inference: Tight timeout, few retries
    /// </summary>
    ModbusLoRaNear = 3,

    /// <summary>
    /// Gap class: Medium
    /// Typical parameter region: SF9–SF10, BW 125–250 kHz
    /// Relative airtime: ~4–8×
    /// Use for inference: Intermediate timeout
    /// </summary>
    ModbusLoRaMedium = 3,

    /// <summary>
    /// Gap class: Far
    /// Typical parameter region: SF11–SF12, BW 125 kHz
    /// Relative airtime: ~20–40×
    /// Use for inference: Long timeout, more retries
    /// </summary>
    ModbusLoRaFar = 3,

    CustomRTURobust = 1,

    CustomRTUBalanced = 2,

    CustomRTUFast = 3,

    /// <summary>
    /// Gap class: Near
    /// Typical parameter region: SF7–SF8, BW 250–500 kHz
    /// Relative airtime: ~1×
    /// Use for inference: Tight timeout, few retries
    /// </summary>
    CustomLoRaNear = 3,

    /// <summary>
    /// Gap class: Medium
    /// Typical parameter region: SF9–SF10, BW 125–250 kHz
    /// Relative airtime: ~4–8×
    /// Use for inference: Intermediate timeout
    /// </summary>
    CustomLoRaMedium = 3,

    /// <summary>
    /// Gap class: Far
    /// Typical parameter region: SF11–SF12, BW 125 kHz
    /// Relative airtime: ~20–40×
    /// Use for inference: Long timeout, more retries
    /// </summary>
    CustomLoRaFar = 3,


    // SLCAN: reliability/performance envelope
    CANRobust = 21,

    CANBalanced = 22,

    CANFast = 23,

    ModbusTCP10 = 4,

    ModbusTCP100 = 4,

    ModbusTCP1000 = 4,

    MQTT = 31
}