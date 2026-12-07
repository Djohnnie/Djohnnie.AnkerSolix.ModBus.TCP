using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.Enums;

namespace Djohnnie.AnkerSolix.ModBus.TCP.TestConsole.Registry;

/// <summary>
/// Defines every register group shown in the main menu.
/// Metadata (name, description, units, data type, register kind) lives in
/// AnkerSolixConsts.RegisterDefinitions; this registry only adds write-capability and
/// enum-type annotations.
/// </summary>
public static class RegisterRegistry
{
    // -------------------------------------------------------------------------
    // Summary – Information: status  (input registers 10000–10001, 10014–10015, 10040–10041)
    // -------------------------------------------------------------------------
    public static readonly RegisterGroup Status = new(
        "Information – Status",
        "Plant status, battery status, integrated SOC/SOH and number of (available) PCS",
        [
            new(AnkerSolixConsts.Plant_Status, enumType: typeof(PlantStatus)),
            new(AnkerSolixConsts.Battery_Status, enumType: typeof(BatteryStatus)),
            new(AnkerSolixConsts.SOC),
            new(AnkerSolixConsts.SOH),
            new(AnkerSolixConsts.Number_Of_PCS),
            new(AnkerSolixConsts.Number_Of_Available_PCS),
        ]);

    // -------------------------------------------------------------------------
    // Summary – Information: power  (input registers 10002–10013, 10036–10039)
    // -------------------------------------------------------------------------
    public static readonly RegisterGroup Power = new(
        "Information – Power",
        "Real-time PV, 3rd party PV, active, battery, load and grid power plus rechargeable/dischargeable power",
        [
            new(AnkerSolixConsts.PV_Power),
            new(AnkerSolixConsts.Third_Party_PV_Power),
            new(AnkerSolixConsts.Active_Power),
            new(AnkerSolixConsts.Battery_Power),
            new(AnkerSolixConsts.Load_Power),
            new(AnkerSolixConsts.Grid_Power),
            new(AnkerSolixConsts.Rechargeable_Power),
            new(AnkerSolixConsts.Dischargeable_Power),
        ]);

    // -------------------------------------------------------------------------
    // Summary – Information: energy  (input registers 10018–10035)
    // -------------------------------------------------------------------------
    public static readonly RegisterGroup Energy = new(
        "Information – Energy Totals",
        "Lifetime PV generation, battery charge/discharge, load consumption, purchased and feed-in energy",
        [
            new(AnkerSolixConsts.Total_PV_Generation),
            new(AnkerSolixConsts.Total_Battery_Charge_Energy),
            new(AnkerSolixConsts.Total_Battery_Discharge_Energy),
            new(AnkerSolixConsts.Total_Load_Consumption_Energy),
            new(AnkerSolixConsts.Total_Purchased_Energy),
            new(AnkerSolixConsts.Total_Feed_In_Energy),
        ]);

    // -------------------------------------------------------------------------
    // Summary – Control  (holding registers 10060–10076)
    // -------------------------------------------------------------------------
    public static readonly RegisterGroup Control = new(
        "Control",
        "System time, work mode, active power setpoint (3rd party control) and export power limitation",
        [
            new(AnkerSolixConsts.System_Time, writable: true, writeAs: WriteType.UInt),
            new(AnkerSolixConsts.Work_Mode, writable: true, enumType: typeof(WorkMode)),
            new(AnkerSolixConsts.Active_Power_Control, writable: true, writeAs: WriteType.Int),
            new(AnkerSolixConsts.Export_Power_Limitation_Enable, writable: true, enumType: typeof(EnableState)),
            new(AnkerSolixConsts.Export_Power_Limit_Control_Value, writable: true, writeAs: WriteType.Int),
        ]);

    // -------------------------------------------------------------------------
    // Summary – Settings  (holding registers 60000–60003)
    // -------------------------------------------------------------------------
    public static readonly RegisterGroup Settings = new(
        "Settings",
        "Charge limit SOC, discharge limit SOC, reserve SOC and backup reserve enable",
        [
            new(AnkerSolixConsts.Charge_Limit_SOC, writable: true),
            new(AnkerSolixConsts.Discharge_Limit_SOC, writable: true),
            new(AnkerSolixConsts.Reserve_SOC, writable: true),
            new(AnkerSolixConsts.Backup_Reserve_Enable, writable: true, enumType: typeof(EnableState)),
        ]);

    // -------------------------------------------------------------------------
    // Master list — declared last so all group fields are already initialised
    // -------------------------------------------------------------------------
    public static readonly IReadOnlyList<RegisterGroup> Groups =
    [
        Status,
        Power,
        Energy,
        Control,
        Settings,
    ];
}
