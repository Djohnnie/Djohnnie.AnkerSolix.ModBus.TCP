namespace Djohnnie.AnkerSolix.ModBus.TCP.Enums;

/// <summary>
/// Overall plant status (register Plant_Status, 10000).
/// </summary>
public enum PlantStatus : ushort
{
    OnGrid = 1,
    OffGrid = 2,
    Standby = 3,
    Fault = 4
}

/// <summary>
/// Aggregated battery status (register Battery_Status, 10001).
/// </summary>
public enum BatteryStatus : ushort
{
    Standby = 0,
    Charging = 1,
    Discharging = 2
}

/// <summary>
/// Plant work mode (register Work_Mode, 10064).
/// </summary>
public enum WorkMode : ushort
{
    SelfConsumption = 0,
    TimeOfUse = 1,

    /// <summary>
    /// 3rd party control (VPP, home energy management, ...). Required for
    /// <c>Active_Power_Control</c> (10071) to take effect.
    /// </summary>
    ThirdPartyControl = 3,

    UserDefined = 4,
    AiMode = 6,
    DynamicPrice = 7
}

/// <summary>
/// Generic disable/enable switch used by Export_Power_Limitation_Enable (10074)
/// and Backup_Reserve_Enable (60003).
/// </summary>
public enum EnableState : ushort
{
    Disabled = 0,
    Enabled = 1
}
