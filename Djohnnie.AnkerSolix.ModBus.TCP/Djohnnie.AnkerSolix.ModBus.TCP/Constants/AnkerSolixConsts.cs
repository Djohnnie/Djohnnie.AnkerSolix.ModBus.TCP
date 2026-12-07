using Djohnnie.AnkerSolix.ModBus.TCP.Types;

namespace Djohnnie.AnkerSolix.ModBus.TCP.Constants;

/// <summary>
/// Register addresses and definitions from the <i>Anker SOLIX Modbus Protocol V1.0.0 (2026-10-26)</i>.
/// Supported devices: Solarbank Max AC, Solarbank Max, XE AC, XE.
/// </summary>
public static class AnkerSolixConsts
{
    /// <summary>Default MODBUS TCP port of an Anker SOLIX device.</summary>
    public const int DefaultPort = 502;

    /// <summary>Default MODBUS unit identifier (device address) of an Anker SOLIX device.</summary>
    public const byte DefaultUnitIdentifier = 1;

    // -------------------------------------------------------------------------
    // Summary – Information  (RO, input registers, FC 0x04)
    // -------------------------------------------------------------------------
    public const ushort Plant_Status = 10000;
    public const ushort Battery_Status = 10001;
    public const ushort PV_Power = 10002;
    public const ushort Third_Party_PV_Power = 10004;
    public const ushort Active_Power = 10006;
    public const ushort Battery_Power = 10008;
    public const ushort Load_Power = 10010;
    public const ushort Grid_Power = 10012;
    public const ushort SOC = 10014;
    public const ushort SOH = 10015;
    public const ushort Total_PV_Generation = 10018;
    public const ushort Total_Battery_Charge_Energy = 10022;
    public const ushort Total_Battery_Discharge_Energy = 10024;
    public const ushort Total_Load_Consumption_Energy = 10026;
    public const ushort Total_Purchased_Energy = 10030;
    public const ushort Total_Feed_In_Energy = 10034;
    public const ushort Rechargeable_Power = 10036;
    public const ushort Dischargeable_Power = 10038;
    public const ushort Number_Of_PCS = 10040;
    public const ushort Number_Of_Available_PCS = 10041;

    // -------------------------------------------------------------------------
    // Summary – Control  (RW, holding registers, FC 0x03 / 0x06 / 0x10)
    // -------------------------------------------------------------------------
    public const ushort System_Time = 10060;
    public const ushort Work_Mode = 10064;
    public const ushort Active_Power_Control = 10071;
    public const ushort Export_Power_Limitation_Enable = 10074;
    public const ushort Export_Power_Limit_Control_Value = 10075;

    // -------------------------------------------------------------------------
    // Summary – Settings  (RW, holding registers, FC 0x03 / 0x06 / 0x10)
    // -------------------------------------------------------------------------
    public const ushort Charge_Limit_SOC = 60000;
    public const ushort Discharge_Limit_SOC = 60001;
    public const ushort Reserve_SOC = 60002;
    public const ushort Backup_Reserve_Enable = 60003;

    public static readonly IReadOnlyDictionary<ushort, RegisterDefinition> RegisterDefinitions = new Dictionary<ushort, RegisterDefinition>
    {
        // Summary – Information
        { Plant_Status, Input<Types.UInt16>(nameof(Plant_Status), Plant_Status, "", 1, "Plant status: 1=On-grid, 2=Off-grid, 3=Standby, 4=Fault") },
        { Battery_Status, Input<Types.UInt16>(nameof(Battery_Status), Battery_Status, "", 1, "Battery status: 0=Standby, 1=Charging, 2=Discharging") },
        { PV_Power, Input<Types.Int32>(nameof(PV_Power), PV_Power, "W", 1, "PV power (not supported on AC-coupled devices)") },
        { Third_Party_PV_Power, Input<Types.Int32>(nameof(Third_Party_PV_Power), Third_Party_PV_Power, "W", 1, "3rd party PV power") },
        { Active_Power, Input<Types.Int32>(nameof(Active_Power), Active_Power, "W", 1, "Active power: positive=output power, negative=absorption power") },
        { Battery_Power, Input<Types.Int32>(nameof(Battery_Power), Battery_Power, "W", 1, "Sum of charge/discharge power of all batteries: positive=discharging, negative=charging") },
        { Load_Power, Input<Types.Int32>(nameof(Load_Power), Load_Power, "W", 1, "Load power") },
        { Grid_Power, Input<Types.Int32>(nameof(Grid_Power), Grid_Power, "W", 1, "Grid power: positive=from grid, negative=feed to grid") },
        { SOC, Input<Types.UInt16>(nameof(SOC), SOC, "%", 1, "Integrated state of charge for all batteries in the plant") },
        { SOH, Input<Types.UInt16>(nameof(SOH), SOH, "%", 1, "Integrated state of health for all batteries in the plant") },
        { Total_PV_Generation, Input<Types.UInt32>(nameof(Total_PV_Generation), Total_PV_Generation, "kWh", 10, "Total PV generation") },
        { Total_Battery_Charge_Energy, Input<Types.UInt32>(nameof(Total_Battery_Charge_Energy), Total_Battery_Charge_Energy, "kWh", 10, "Total battery charge energy") },
        { Total_Battery_Discharge_Energy, Input<Types.UInt32>(nameof(Total_Battery_Discharge_Energy), Total_Battery_Discharge_Energy, "kWh", 10, "Total battery discharge energy") },
        { Total_Load_Consumption_Energy, Input<Types.UInt32>(nameof(Total_Load_Consumption_Energy), Total_Load_Consumption_Energy, "kWh", 10, "Total load consumption energy") },
        { Total_Purchased_Energy, Input<Types.UInt32>(nameof(Total_Purchased_Energy), Total_Purchased_Energy, "kWh", 10, "Total energy purchased from the grid") },
        { Total_Feed_In_Energy, Input<Types.UInt32>(nameof(Total_Feed_In_Energy), Total_Feed_In_Energy, "kWh", 10, "Total energy fed into the grid") },
        { Rechargeable_Power, Input<Types.Int32>(nameof(Rechargeable_Power), Rechargeable_Power, "W", 1, "Power currently available for charging") },
        { Dischargeable_Power, Input<Types.Int32>(nameof(Dischargeable_Power), Dischargeable_Power, "W", 1, "Power currently available for discharging") },
        { Number_Of_PCS, Input<Types.UInt16>(nameof(Number_Of_PCS), Number_Of_PCS, "", 1, "Number of power conversion systems (PCS) in the plant") },
        { Number_Of_Available_PCS, Input<Types.UInt16>(nameof(Number_Of_Available_PCS), Number_Of_Available_PCS, "", 1, "Number of available power conversion systems (PCS) in the plant") },

        // Summary – Control
        { System_Time, Holding<Types.UInt32>(nameof(System_Time), System_Time, "s", 1, "System time as a Unix timestamp (seconds since 1970-01-01 UTC)") },
        { Work_Mode, Holding<Types.UInt16>(nameof(Work_Mode), Work_Mode, "", 1, "Work mode: 0=Self-consumption, 1=TOU, 3=3rd party control (VPP), 4=User-defined, 6=AI mode, 7=Dynamic price") },
        { Active_Power_Control, Holding<Types.Int32>(nameof(Active_Power_Control), Active_Power_Control, "W", 1, "Active power setpoint: positive=PCS grid port discharging, negative=grid charging. Only valid in 3rd party control work mode") },
        { Export_Power_Limitation_Enable, Holding<Types.UInt16>(nameof(Export_Power_Limitation_Enable), Export_Power_Limitation_Enable, "", 1, "Export power limitation: 0=Disable, 1=Enable") },
        { Export_Power_Limit_Control_Value, Holding<Types.Int32>(nameof(Export_Power_Limit_Control_Value), Export_Power_Limit_Control_Value, "W", 1, "Export power limit value") },

        // Summary – Settings
        { Charge_Limit_SOC, Holding<Types.UInt16>(nameof(Charge_Limit_SOC), Charge_Limit_SOC, "%", 1, "Upper SOC limit for charging") },
        { Discharge_Limit_SOC, Holding<Types.UInt16>(nameof(Discharge_Limit_SOC), Discharge_Limit_SOC, "%", 1, "Lower SOC limit for discharging") },
        { Reserve_SOC, Holding<Types.UInt16>(nameof(Reserve_SOC), Reserve_SOC, "%", 1, "Reserved SOC (backup reserve)") },
        { Backup_Reserve_Enable, Holding<Types.UInt16>(nameof(Backup_Reserve_Enable), Backup_Reserve_Enable, "", 1, "Backup reserve: 0=Disable, 1=Enable") },
    };

    private static RegisterDefinition Input<T>(string name, ushort address, string units, ushort gain, string description)
        where T : ModbusType, new()
        => Create<T>(name, address, RegisterKind.Input, units, gain, description);

    private static RegisterDefinition Holding<T>(string name, ushort address, string units, ushort gain, string description)
        where T : ModbusType, new()
        => Create<T>(name, address, RegisterKind.Holding, units, gain, description);

    private static RegisterDefinition Create<T>(string name, ushort address, RegisterKind kind, string units, ushort gain, string description)
        where T : ModbusType, new()
        => new()
        {
            Name = name,
            Address = address,
            Size = new T().Size,
            Type = typeof(T),
            Kind = kind,
            Units = units,
            Gain = gain,
            Description = description
        };
}
