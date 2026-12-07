using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.Enums;

namespace Djohnnie.AnkerSolix.ModBus.TCP.Model;

/// <summary>
/// Real-time status, power flows, state of charge and lifetime energy counters of the
/// Anker SOLIX plant ("Summary – Information", input registers 10000–10041).
/// Gains are applied internally; all properties carry engineering-unit values.
/// A property is <c>null</c> when its register could not be read.
/// </summary>
public sealed class PlantInformation
{
    // ── Status ─────────────────────────────────────────────────────────────────

    /// <summary>Overall plant status (on-grid, off-grid, standby, fault).</summary>
    public PlantStatus? PlantStatus { get; private set; }

    /// <summary>Aggregated battery status (standby, charging, discharging).</summary>
    public BatteryStatus? BatteryStatus { get; private set; }

    // ── Power ──────────────────────────────────────────────────────────────────

    /// <summary>PV power (W). Not supported on AC-coupled devices such as the Solarbank Max AC.</summary>
    public int? PvPowerW { get; private set; }

    /// <summary>3rd party PV power (W).</summary>
    public int? ThirdPartyPvPowerW { get; private set; }

    /// <summary>Active power (W). Positive = output power, negative = absorption power.</summary>
    public int? ActivePowerW { get; private set; }

    /// <summary>
    /// Sum of the charge/discharge power of all batteries in the plant (W).
    /// Positive = discharging, negative = charging.
    /// </summary>
    public int? BatteryPowerW { get; private set; }

    /// <summary>Load power (W).</summary>
    public int? LoadPowerW { get; private set; }

    /// <summary>Grid power (W). Positive = from grid, negative = feed to grid.</summary>
    public int? GridPowerW { get; private set; }

    /// <summary>Power currently available for charging (W).</summary>
    public int? RechargeablePowerW { get; private set; }

    /// <summary>Power currently available for discharging (W).</summary>
    public int? DischargeablePowerW { get; private set; }

    // ── Battery state ──────────────────────────────────────────────────────────

    /// <summary>Integrated state of charge for all batteries in the plant (%).</summary>
    public ushort? StateOfChargePct { get; private set; }

    /// <summary>Integrated state of health for all batteries in the plant (%).</summary>
    public ushort? StateOfHealthPct { get; private set; }

    // ── Lifetime energy counters ───────────────────────────────────────────────

    /// <summary>Total PV generation (kWh).</summary>
    public double? TotalPvGenerationKwh { get; private set; }

    /// <summary>Total battery charge energy (kWh).</summary>
    public double? TotalBatteryChargeEnergyKwh { get; private set; }

    /// <summary>Total battery discharge energy (kWh).</summary>
    public double? TotalBatteryDischargeEnergyKwh { get; private set; }

    /// <summary>Total load consumption energy (kWh).</summary>
    public double? TotalLoadConsumptionEnergyKwh { get; private set; }

    /// <summary>Total energy purchased from the grid (kWh).</summary>
    public double? TotalPurchasedEnergyKwh { get; private set; }

    /// <summary>Total energy fed into the grid (kWh).</summary>
    public double? TotalFeedInEnergyKwh { get; private set; }

    // ── Power conversion systems ───────────────────────────────────────────────

    /// <summary>Number of power conversion systems (PCS) in the plant.</summary>
    public ushort? NumberOfPcs { get; private set; }

    /// <summary>Number of available power conversion systems (PCS) in the plant.</summary>
    public ushort? NumberOfAvailablePcs { get; private set; }

    // ── Errors ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// <c>true</c> if one or more registers could not be read from the device.
    /// Individual properties that could not be populated will be <c>null</c>.
    /// </summary>
    public bool HasErrors { get; private set; }

    private PlantInformation() { }

    internal static IReadOnlyList<RegisterDefinition> RequiredRegisters { get; } =
        GainHelper.DefinitionsFor(
            AnkerSolixConsts.Plant_Status,
            AnkerSolixConsts.Battery_Status,
            AnkerSolixConsts.PV_Power,
            AnkerSolixConsts.Third_Party_PV_Power,
            AnkerSolixConsts.Active_Power,
            AnkerSolixConsts.Battery_Power,
            AnkerSolixConsts.Load_Power,
            AnkerSolixConsts.Grid_Power,
            AnkerSolixConsts.SOC,
            AnkerSolixConsts.SOH,
            AnkerSolixConsts.Total_PV_Generation,
            AnkerSolixConsts.Total_Battery_Charge_Energy,
            AnkerSolixConsts.Total_Battery_Discharge_Energy,
            AnkerSolixConsts.Total_Load_Consumption_Energy,
            AnkerSolixConsts.Total_Purchased_Energy,
            AnkerSolixConsts.Total_Feed_In_Energy,
            AnkerSolixConsts.Rechargeable_Power,
            AnkerSolixConsts.Dischargeable_Power,
            AnkerSolixConsts.Number_Of_PCS,
            AnkerSolixConsts.Number_Of_Available_PCS);

    internal static PlantInformation FromBatch(BatchResult batch) => new()
    {
        HasErrors = batch.HasErrors,

        PlantStatus = batch.Enum<PlantStatus>(AnkerSolixConsts.Plant_Status),
        BatteryStatus = batch.Enum<BatteryStatus>(AnkerSolixConsts.Battery_Status),

        PvPowerW = batch.I32(AnkerSolixConsts.PV_Power),
        ThirdPartyPvPowerW = batch.I32(AnkerSolixConsts.Third_Party_PV_Power),
        ActivePowerW = batch.I32(AnkerSolixConsts.Active_Power),
        BatteryPowerW = batch.I32(AnkerSolixConsts.Battery_Power),
        LoadPowerW = batch.I32(AnkerSolixConsts.Load_Power),
        GridPowerW = batch.I32(AnkerSolixConsts.Grid_Power),
        RechargeablePowerW = batch.I32(AnkerSolixConsts.Rechargeable_Power),
        DischargeablePowerW = batch.I32(AnkerSolixConsts.Dischargeable_Power),

        StateOfChargePct = batch.U16(AnkerSolixConsts.SOC),
        StateOfHealthPct = batch.U16(AnkerSolixConsts.SOH),

        TotalPvGenerationKwh = batch.GainedU32(AnkerSolixConsts.Total_PV_Generation),
        TotalBatteryChargeEnergyKwh = batch.GainedU32(AnkerSolixConsts.Total_Battery_Charge_Energy),
        TotalBatteryDischargeEnergyKwh = batch.GainedU32(AnkerSolixConsts.Total_Battery_Discharge_Energy),
        TotalLoadConsumptionEnergyKwh = batch.GainedU32(AnkerSolixConsts.Total_Load_Consumption_Energy),
        TotalPurchasedEnergyKwh = batch.GainedU32(AnkerSolixConsts.Total_Purchased_Energy),
        TotalFeedInEnergyKwh = batch.GainedU32(AnkerSolixConsts.Total_Feed_In_Energy),

        NumberOfPcs = batch.U16(AnkerSolixConsts.Number_Of_PCS),
        NumberOfAvailablePcs = batch.U16(AnkerSolixConsts.Number_Of_Available_PCS),
    };
}
