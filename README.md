# Djohnnie.AnkerSolix.ModBus.TCP
Implementation of the Anker SOLIX Modbus TCP specification in .NET

Supported devices (per the Anker SOLIX Modbus Protocol V1.0.0):

- Anker SOLIX Solarbank Max AC
- Anker SOLIX Solarbank Max
- Anker SOLIX XE AC
- Anker SOLIX XE

Enable Modbus TCP on the device with the Anker app or the Anker SOLIX Professional app. The SOLIX device
acts as the MODBUS server, and this library is the client.

---

## Quick start

```csharp
using Djohnnie.AnkerSolix.ModBus.TCP;
using Djohnnie.AnkerSolix.ModBus.TCP.Enums;

await using var client = new AnkerSolixClient("192.168.10.202"); // port 502, unit id 1 by default
await client.ConnectAsync();

var info = await client.GetPlantInformationAsync();
Console.WriteLine($"SOC {info.StateOfChargePct} %, battery {info.BatteryPowerW} W, grid {info.GridPowerW} W");

// Take over control and charge from the grid at 2.5 kW
await client.SetWorkModeAsync(WorkMode.ThirdPartyControl);
await client.SetActivePowerControlAsync(-2500);
```

| Method | Registers | Description |
|---|---|---|
| `GetPlantInformationAsync` | 10000–10041 | Status, power flows, SOC/SOH, lifetime energy counters, PCS count |
| `GetPlantControlAsync` | 10060–10076 | System time, work mode, active power setpoint, export limitation |
| `GetPlantSettingsAsync` | 60000–60003 | Charge/discharge limit SOC, reserve SOC, backup reserve |
| `SetSystemTimeAsync` | 10060 | Device time (Unix seconds) |
| `SetWorkModeAsync` | 10064 | Work mode |
| `SetActivePowerControlAsync` | 10071 | Active power setpoint (needs `WorkMode.ThirdPartyControl`) |
| `SetExportPowerLimitationAsync` | 10074 | Enable/disable export power limitation |
| `SetExportPowerLimitAsync` | 10075 | Export power limit (W) |
| `SetChargeLimitSocAsync` | 60000 | Upper SOC limit (0–100 %) |
| `SetDischargeLimitSocAsync` | 60001 | Lower SOC limit (0–100 %) |
| `SetReserveSocAsync` | 60002 | Reserve SOC (0–100 %) |
| `SetBackupReserveAsync` | 60003 | Enable/disable backup reserve |

Reads run in batches: registers that sit next to each other are fetched in one request. If a register
cannot be read, its property is `null` and `HasErrors` is set on the model. Nothing is thrown.
For raw access, use `ModbusClient` (`ReadRegisterAsync<T>`, `ReadRawRegistersAsync`,
`WriteSingleRegisterAsync`, `WriteMultipleRegistersAsync`).

### Test console

`Djohnnie.AnkerSolix.ModBus.TCP.TestConsole` is an interactive Spectre.Console app for trying out the device:

```
dotnet run --project Djohnnie.AnkerSolix.ModBus.TCP/Djohnnie.AnkerSolix.ModBus.TCP.TestConsole -- --ip 192.168.10.202 --port 502 --unit 1
```

It offers typed SDK models, SDK commands, a live monitor, and raw read/write per register group.
Every write asks for confirmation first.

---

## MODBUS Register Mappings

> **Source:** *Anker SOLIX Modbus Protocol – V1.0.0 (2026-10-26)*

- Default TCP port **502**, default unit identifier **1**.
- **RO** registers are *input registers*, read with function code **0x04**.
- **RW** registers are *holding registers*, read with **0x03** and written with **0x06** (single) or **0x10** (multiple).
- Values are big-endian, and 32-bit values occupy two registers with the high word first.
- Gain formula: `ActualValue = RegisterValue / Gain`

Error codes returned by the device: `0x01` Illegal Function, `0x02` Illegal Data Value,
`0x03` Illegal Register Address, `0x04` CRC Error.

### 1. Summary – Information (RO, FC 0x04)

| Address | Name | Type | Unit | Gain | Size | Comment |
|---|---|---|---|---|---|---|
| 10000 | Plant Status | UINT16 | | | 1 | 1: On-grid, 2: Off-grid, 3: Standby, 4: Fault |
| 10001 | Battery Status | UINT16 | | | 1 | 0: Standby, 1: Charging, 2: Discharging |
| 10002 | PV Power | INT32 | W | 1 | 2 | Not supported on AC-coupled devices |
| 10004 | 3rd Party PV Power | INT32 | W | 1 | 2 | |
| 10006 | Active Power | INT32 | W | 1 | 2 | Positive: output power. Negative: absorption power |
| 10008 | Battery Power | INT32 | W | 1 | 2 | Sum of all batteries. Positive: discharging. Negative: charging |
| 10010 | Load Power | INT32 | W | 1 | 2 | |
| 10012 | Grid Power | INT32 | W | 1 | 2 | Positive: from grid. Negative: feed to grid |
| 10014 | SOC | UINT16 | % | 1 | 1 | Integrated SOC for all batteries |
| 10015 | SOH | UINT16 | % | 1 | 1 | Integrated SOH for all batteries |
| 10016 | Reserved | | | | 2 | |
| 10018 | Total PV Generation | UINT32 | kWh | 10 | 2 | |
| 10020 | Reserved | | | | 2 | |
| 10022 | Total Battery Charge Energy | UINT32 | kWh | 10 | 2 | |
| 10024 | Total Battery Discharge Energy | UINT32 | kWh | 10 | 2 | |
| 10026 | Total Load Consumption Energy | UINT32 | kWh | 10 | 2 | |
| 10028 | Reserved | | | | 2 | |
| 10030 | Total Purchased Energy | UINT32 | kWh | 10 | 2 | |
| 10032 | Reserved | | | | 2 | |
| 10034 | Total Feed-in Energy | UINT32 | kWh | 10 | 2 | |
| 10036 | Rechargeable Power | INT32 | W | 1 | 2 | |
| 10038 | Dischargeable Power | INT32 | W | 1 | 2 | |
| 10040 | Number of PCS | UINT16 | | | 1 | |
| 10041 | Number of Available PCS | UINT16 | | | 1 | |
| 10050 | Reserved | | | | 10 | |

### 2. Summary – Control (RW, FC 0x03 / 0x06 / 0x10)

| Address | Name | Type | Unit | Gain | Size | Comment |
|---|---|---|---|---|---|---|
| 10060 | System Time | UINT32 | s | | 2 | Timestamp (Unix seconds) |
| 10062 | Reserved | | | | 1 | |
| 10063 | Reserved | | | | 1 | |
| 10064 | Work Mode | UINT16 | | | 1 | 0: Self-consumption, 1: TOU, 3: 3rd party control (VPP, etc.), 4: User-defined, 6: AI mode, 7: Dynamic price |
| 10065 | Reserved | | | | 2 | |
| 10067 | Reserved | | | | 2 | |
| 10069 | Reserved | | | | 1 | |
| 10070 | Reserved | | | | 1 | |
| 10071 | Active Power Control | INT32 | W | 1 | 2 | Positive: PCS grid port discharging power. Negative: grid charging power. Only valid in 3rd party control work mode |
| 10073 | Reserved | | | | 1 | (1: Switch on, 2: Switch off) |
| 10074 | Export Power Limitation Enable | UINT16 | | 1 | 1 | 0: Disable, 1: Enable |
| 10075 | Export Power Limit Control Value | INT32 | W | 1 | 2 | |
| 10077 | Reserved | | | | 1 | |
| 10078 | Reserved | | | | 2 | |
| 10080 | Reserved | | | | 1 | |
| 10081 | Reserved | | | | 9 | |

### 3. Summary – Settings (RW, FC 0x03 / 0x06 / 0x10)

| Address | Name | Type | Unit | Gain | Size | Comment |
|---|---|---|---|---|---|---|
| 60000 | Charge Limit SOC | UINT16 | % | 1 | 1 | |
| 60001 | Discharge Limit SOC | UINT16 | % | 1 | 1 | |
| 60002 | Reserve SOC | UINT16 | % | 1 | 1 | |
| 60003 | Backup Reserve Enable | UINT16 | | 1 | 1 | 0: Disable, 1: Enable |
