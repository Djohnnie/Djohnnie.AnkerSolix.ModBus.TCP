namespace Djohnnie.AnkerSolix.ModBus.TCP.Constants;

/// <summary>
/// The MODBUS register table a register lives in. Anker SOLIX devices expose read-only
/// registers as <b>input registers</b> (function code 0x04) and read/write registers as
/// <b>holding registers</b> (function code 0x03 for reading, 0x06 / 0x10 for writing).
/// </summary>
public enum RegisterKind
{
    /// <summary>Read/write register, read with FC 0x03 and written with FC 0x06 / 0x10.</summary>
    Holding,

    /// <summary>Read-only register, read with FC 0x04.</summary>
    Input
}
