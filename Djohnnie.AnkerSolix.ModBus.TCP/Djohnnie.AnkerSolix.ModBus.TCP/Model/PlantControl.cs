using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.Enums;

namespace Djohnnie.AnkerSolix.ModBus.TCP.Model;

/// <summary>
/// Current values of the Anker SOLIX control registers ("Summary – Control",
/// holding registers 10060–10076). A property is <c>null</c> when its register could not be read.
/// </summary>
public sealed class PlantControl
{
    /// <summary>Raw system time register value (Unix timestamp, seconds).</summary>
    public uint? SystemTimeRaw { get; private set; }

    /// <summary>System time of the device, interpreting <see cref="SystemTimeRaw"/> as Unix seconds (UTC).</summary>
    public DateTimeOffset? SystemTime => SystemTimeRaw is uint raw ? DateTimeOffset.FromUnixTimeSeconds(raw) : null;

    /// <summary>Current work mode.</summary>
    public WorkMode? WorkMode { get; private set; }

    /// <summary>
    /// Active power setpoint (W). Positive = PCS grid port discharging, negative = grid charging.
    /// Only effective when <see cref="WorkMode"/> is <see cref="Enums.WorkMode.ThirdPartyControl"/>.
    /// </summary>
    public int? ActivePowerControlW { get; private set; }

    /// <summary>Whether export power limitation is enabled.</summary>
    public EnableState? ExportPowerLimitation { get; private set; }

    /// <summary>Export power limit (W).</summary>
    public int? ExportPowerLimitW { get; private set; }

    /// <summary>
    /// <c>true</c> if one or more registers could not be read from the device.
    /// Individual properties that could not be populated will be <c>null</c>.
    /// </summary>
    public bool HasErrors { get; private set; }

    private PlantControl() { }

    internal static IReadOnlyList<RegisterDefinition> RequiredRegisters { get; } =
        GainHelper.DefinitionsFor(
            AnkerSolixConsts.System_Time,
            AnkerSolixConsts.Work_Mode,
            AnkerSolixConsts.Active_Power_Control,
            AnkerSolixConsts.Export_Power_Limitation_Enable,
            AnkerSolixConsts.Export_Power_Limit_Control_Value);

    internal static PlantControl FromBatch(BatchResult batch) => new()
    {
        HasErrors = batch.HasErrors,
        SystemTimeRaw = batch.U32(AnkerSolixConsts.System_Time),
        WorkMode = batch.Enum<WorkMode>(AnkerSolixConsts.Work_Mode),
        ActivePowerControlW = batch.I32(AnkerSolixConsts.Active_Power_Control),
        ExportPowerLimitation = batch.Enum<EnableState>(AnkerSolixConsts.Export_Power_Limitation_Enable),
        ExportPowerLimitW = batch.I32(AnkerSolixConsts.Export_Power_Limit_Control_Value),
    };
}
