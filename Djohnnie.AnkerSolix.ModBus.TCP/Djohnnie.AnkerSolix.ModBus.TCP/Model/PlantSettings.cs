using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.Enums;

namespace Djohnnie.AnkerSolix.ModBus.TCP.Model;

/// <summary>
/// Battery SOC settings of the Anker SOLIX plant ("Summary – Settings",
/// holding registers 60000–60003). A property is <c>null</c> when its register could not be read.
/// </summary>
public sealed class PlantSettings
{
    /// <summary>Upper SOC limit for charging (%).</summary>
    public ushort? ChargeLimitSocPct { get; private set; }

    /// <summary>Lower SOC limit for discharging (%).</summary>
    public ushort? DischargeLimitSocPct { get; private set; }

    /// <summary>Reserved SOC kept for backup (%).</summary>
    public ushort? ReserveSocPct { get; private set; }

    /// <summary>Whether the backup reserve is enabled.</summary>
    public EnableState? BackupReserve { get; private set; }

    /// <summary>
    /// <c>true</c> if one or more registers could not be read from the device.
    /// Individual properties that could not be populated will be <c>null</c>.
    /// </summary>
    public bool HasErrors { get; private set; }

    private PlantSettings() { }

    internal static IReadOnlyList<RegisterDefinition> RequiredRegisters { get; } =
        GainHelper.DefinitionsFor(
            AnkerSolixConsts.Charge_Limit_SOC,
            AnkerSolixConsts.Discharge_Limit_SOC,
            AnkerSolixConsts.Reserve_SOC,
            AnkerSolixConsts.Backup_Reserve_Enable);

    internal static PlantSettings FromBatch(BatchResult batch) => new()
    {
        HasErrors = batch.HasErrors,
        ChargeLimitSocPct = batch.U16(AnkerSolixConsts.Charge_Limit_SOC),
        DischargeLimitSocPct = batch.U16(AnkerSolixConsts.Discharge_Limit_SOC),
        ReserveSocPct = batch.U16(AnkerSolixConsts.Reserve_SOC),
        BackupReserve = batch.Enum<EnableState>(AnkerSolixConsts.Backup_Reserve_Enable),
    };
}
