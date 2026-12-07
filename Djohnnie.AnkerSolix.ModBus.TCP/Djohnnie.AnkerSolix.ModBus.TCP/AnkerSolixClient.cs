using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.Enums;
using Djohnnie.AnkerSolix.ModBus.TCP.Model;

namespace Djohnnie.AnkerSolix.ModBus.TCP;

/// <summary>
/// High-level SDK façade for an Anker SOLIX home battery (Solarbank Max AC, Solarbank Max,
/// XE AC, XE) accessible over MODBUS TCP.
/// Reads are performed in optimised batches; gains are applied internally.
/// All model properties are nullable — check <c>HasErrors</c> on each result for
/// partial-read diagnostics.
/// </summary>
public interface IAnkerSolixClient : IAsyncDisposable
{
    /// <summary><c>true</c> when the underlying TCP connection is established.</summary>
    bool IsConnected { get; }

    /// <summary>Establishes the TCP connection to the device.</summary>
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>Closes the TCP connection without disposing the client.</summary>
    void Disconnect();

    // ── Reads ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Reads plant status, power flows, SOC/SOH and lifetime energy counters (registers 10000–10041).
    /// </summary>
    Task<PlantInformation> GetPlantInformationAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the control registers: system time, work mode, active power setpoint and
    /// export power limitation (registers 10060–10076).
    /// </summary>
    Task<PlantControl> GetPlantControlAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the SOC settings: charge/discharge limits, reserve SOC and backup reserve (registers 60000–60003).
    /// </summary>
    Task<PlantSettings> GetPlantSettingsAsync(CancellationToken cancellationToken = default);

    // ── Control ────────────────────────────────────────────────────────────────

    /// <summary>Sets the device system time (register 10060, Unix seconds).</summary>
    Task SetSystemTimeAsync(DateTimeOffset time, CancellationToken cancellationToken = default);

    /// <summary>Sets the plant work mode (register 10064).</summary>
    Task SetWorkModeAsync(WorkMode workMode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the active power setpoint (register 10071). Positive = discharge to the grid port,
    /// negative = charge from the grid. Only effective in <see cref="WorkMode.ThirdPartyControl"/>.
    /// </summary>
    Task SetActivePowerControlAsync(int powerW, CancellationToken cancellationToken = default);

    /// <summary>Enables or disables export power limitation (register 10074).</summary>
    Task SetExportPowerLimitationAsync(bool enabled, CancellationToken cancellationToken = default);

    /// <summary>Sets the export power limit (register 10075).</summary>
    Task SetExportPowerLimitAsync(int limitW, CancellationToken cancellationToken = default);

    // ── Settings ───────────────────────────────────────────────────────────────

    /// <summary>Sets the upper SOC limit for charging (register 60000, 0–100 %).</summary>
    Task SetChargeLimitSocAsync(ushort socPct, CancellationToken cancellationToken = default);

    /// <summary>Sets the lower SOC limit for discharging (register 60001, 0–100 %).</summary>
    Task SetDischargeLimitSocAsync(ushort socPct, CancellationToken cancellationToken = default);

    /// <summary>Sets the reserved SOC (register 60002, 0–100 %).</summary>
    Task SetReserveSocAsync(ushort socPct, CancellationToken cancellationToken = default);

    /// <summary>Enables or disables the backup reserve (register 60003).</summary>
    Task SetBackupReserveAsync(bool enabled, CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IAnkerSolixClient"/>
public sealed class AnkerSolixClient : IAnkerSolixClient
{
    private readonly IModbusClient _modbusClient;
    private readonly IBatchReader _batchReader;

    /// <inheritdoc/>
    public bool IsConnected => _modbusClient.IsConnected;

    /// <summary>
    /// Creates a new <see cref="AnkerSolixClient"/> that connects to the device at
    /// <paramref name="ipAddress"/>:<paramref name="port"/>.
    /// </summary>
    public AnkerSolixClient(
        string ipAddress,
        int port = AnkerSolixConsts.DefaultPort,
        byte unitIdentifier = AnkerSolixConsts.DefaultUnitIdentifier,
        int connectionTimeoutMs = 10_000)
    {
        _modbusClient = new ModbusClient(ipAddress, port, unitIdentifier, connectionTimeoutMs);
        _batchReader = new BatchReader(_modbusClient);
    }

    /// <summary>
    /// Creates an <see cref="AnkerSolixClient"/> wrapping existing client instances,
    /// useful for testing or custom DI configurations.
    /// </summary>
    public AnkerSolixClient(IModbusClient modbusClient, IBatchReader batchReader)
    {
        _modbusClient = modbusClient;
        _batchReader = batchReader;
    }

    /// <inheritdoc/>
    public Task ConnectAsync(CancellationToken cancellationToken = default)
        => _modbusClient.ConnectAsync(cancellationToken);

    /// <inheritdoc/>
    public void Disconnect() => _modbusClient.Disconnect();

    // ── Reads ──────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public async Task<PlantInformation> GetPlantInformationAsync(CancellationToken cancellationToken = default)
    {
        var batch = await _batchReader.ReadBatchAsync(PlantInformation.RequiredRegisters, cancellationToken);
        return PlantInformation.FromBatch(batch);
    }

    /// <inheritdoc/>
    public async Task<PlantControl> GetPlantControlAsync(CancellationToken cancellationToken = default)
    {
        var batch = await _batchReader.ReadBatchAsync(PlantControl.RequiredRegisters, cancellationToken);
        return PlantControl.FromBatch(batch);
    }

    /// <inheritdoc/>
    public async Task<PlantSettings> GetPlantSettingsAsync(CancellationToken cancellationToken = default)
    {
        var batch = await _batchReader.ReadBatchAsync(PlantSettings.RequiredRegisters, cancellationToken);
        return PlantSettings.FromBatch(batch);
    }

    // ── Control ────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public Task SetSystemTimeAsync(DateTimeOffset time, CancellationToken cancellationToken = default)
    {
        var seconds = time.ToUnixTimeSeconds();
        if (seconds is < 0 or > uint.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(time), time, "Time must be representable as an unsigned 32-bit Unix timestamp.");

        return _modbusClient.WriteMultipleRegistersAsync(AnkerSolixConsts.System_Time, (uint)seconds, cancellationToken);
    }

    /// <inheritdoc/>
    public Task SetWorkModeAsync(WorkMode workMode, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(workMode))
            throw new ArgumentOutOfRangeException(nameof(workMode), workMode, "Unknown work mode.");

        return _modbusClient.WriteSingleRegisterAsync(AnkerSolixConsts.Work_Mode, (ushort)workMode, cancellationToken);
    }

    /// <inheritdoc/>
    public Task SetActivePowerControlAsync(int powerW, CancellationToken cancellationToken = default)
        => _modbusClient.WriteMultipleRegistersAsync(AnkerSolixConsts.Active_Power_Control, powerW, cancellationToken);

    /// <inheritdoc/>
    public Task SetExportPowerLimitationAsync(bool enabled, CancellationToken cancellationToken = default)
        => _modbusClient.WriteSingleRegisterAsync(AnkerSolixConsts.Export_Power_Limitation_Enable, ToEnableState(enabled), cancellationToken);

    /// <inheritdoc/>
    public Task SetExportPowerLimitAsync(int limitW, CancellationToken cancellationToken = default)
        => _modbusClient.WriteMultipleRegistersAsync(AnkerSolixConsts.Export_Power_Limit_Control_Value, limitW, cancellationToken);

    // ── Settings ───────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    public Task SetChargeLimitSocAsync(ushort socPct, CancellationToken cancellationToken = default)
        => _modbusClient.WriteSingleRegisterAsync(AnkerSolixConsts.Charge_Limit_SOC, ValidateSoc(socPct), cancellationToken);

    /// <inheritdoc/>
    public Task SetDischargeLimitSocAsync(ushort socPct, CancellationToken cancellationToken = default)
        => _modbusClient.WriteSingleRegisterAsync(AnkerSolixConsts.Discharge_Limit_SOC, ValidateSoc(socPct), cancellationToken);

    /// <inheritdoc/>
    public Task SetReserveSocAsync(ushort socPct, CancellationToken cancellationToken = default)
        => _modbusClient.WriteSingleRegisterAsync(AnkerSolixConsts.Reserve_SOC, ValidateSoc(socPct), cancellationToken);

    /// <inheritdoc/>
    public Task SetBackupReserveAsync(bool enabled, CancellationToken cancellationToken = default)
        => _modbusClient.WriteSingleRegisterAsync(AnkerSolixConsts.Backup_Reserve_Enable, ToEnableState(enabled), cancellationToken);

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        _modbusClient.Dispose();
        return ValueTask.CompletedTask;
    }

    private static ushort ToEnableState(bool enabled)
        => (ushort)(enabled ? EnableState.Enabled : EnableState.Disabled);

    private static ushort ValidateSoc(ushort socPct, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(socPct))] string? paramName = null)
        => socPct <= 100
            ? socPct
            : throw new ArgumentOutOfRangeException(paramName, socPct, "SOC must be between 0 and 100 %.");
}
