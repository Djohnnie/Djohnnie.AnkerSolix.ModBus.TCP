namespace Djohnnie.AnkerSolix.ModBus.TCP.Constants;

/// <summary>
/// Describes a single Anker SOLIX MODBUS register as documented in the
/// <i>Anker SOLIX Modbus Protocol V1.0.0</i>.
/// </summary>
public class RegisterDefinition
{
    public string Name { get; set; } = string.Empty;
    public ushort Address { get; set; }
    public ushort Size { get; set; }
    public Type Type { get; set; } = typeof(Types.UInt16);
    public RegisterKind Kind { get; set; }
    public string Units { get; set; } = string.Empty;

    /// <summary>
    /// Gain as documented by Anker: <c>ActualValue = RegisterValue / Gain</c>.
    /// A gain of 1 means the raw value is already in engineering units.
    /// </summary>
    public ushort Gain { get; set; } = 1;

    public string Description { get; set; } = string.Empty;

    /// <summary><c>true</c> when the register is documented as RW.</summary>
    public bool Writable => Kind == RegisterKind.Holding;
}
