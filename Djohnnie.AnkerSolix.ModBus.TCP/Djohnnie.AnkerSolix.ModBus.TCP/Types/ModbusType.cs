namespace Djohnnie.AnkerSolix.ModBus.TCP.Types;

/// <summary>
/// Base class for a typed MODBUS register value read from an Anker SOLIX device.
/// </summary>
public class ModbusType
{
    public string Name { get; init; } = string.Empty;
    public ushort Address { get; init; }
    public virtual ushort Size { get; }
    public string Description { get; init; } = string.Empty;
}
