using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.Converters;
using Djohnnie.AnkerSolix.ModBus.TCP.Exceptions;
using Djohnnie.AnkerSolix.ModBus.TCP.Types;
using NModbus;
using System.Net.Sockets;

namespace Djohnnie.AnkerSolix.ModBus.TCP;

/// <summary>
/// Low-level MODBUS TCP client for an Anker SOLIX device.
/// Read-only registers are input registers (FC 0x04); read/write registers are
/// holding registers (FC 0x03 / 0x06 / 0x10).
/// </summary>
public interface IModbusClient : IDisposable
{
    bool IsConnected { get; }
    void Disconnect();
    Task ConnectAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads <paramref name="count"/> raw words from the given register table.</summary>
    Task<ushort[]> ReadRawRegistersAsync(RegisterKind kind, ushort startAddress, ushort count, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads a single typed register. The register table (input or holding) is resolved from
    /// <see cref="AnkerSolixConsts.RegisterDefinitions"/>; unknown addresses are read as holding registers.
    /// </summary>
    Task<TResult> ReadRegisterAsync<TResult>(ushort address, CancellationToken cancellationToken = default) where TResult : ModbusType, new();

    /// <summary>Writes one 16-bit holding register (FC 0x06).</summary>
    Task WriteSingleRegisterAsync(ushort address, ushort value, CancellationToken cancellationToken = default);

    /// <summary>Writes one signed 16-bit holding register (FC 0x06).</summary>
    Task WriteSingleRegisterAsync(ushort address, short value, CancellationToken cancellationToken = default);

    /// <summary>Writes an unsigned 32-bit value to two consecutive holding registers, high word first (FC 0x10).</summary>
    Task WriteMultipleRegistersAsync(ushort address, uint value, CancellationToken cancellationToken = default);

    /// <summary>Writes a signed 32-bit value to two consecutive holding registers, high word first (FC 0x10).</summary>
    Task WriteMultipleRegistersAsync(ushort address, int value, CancellationToken cancellationToken = default);
}

public class ModbusClient : IModbusClient
{
    /// <summary>Maximum number of reconnect attempts before an operation throws.</summary>
    private const int MaxReconnectAttempts = 3;

    /// <summary>Base delay in milliseconds between reconnect attempts (multiplied by attempt number).</summary>
    private const int ReconnectDelayMs = 500;

    private TcpClient? _client;
    private IModbusMaster? _master;

    public string IpAddress { get; init; }
    public int Port { get; init; }
    public byte UnitIdentifier { get; init; }
    public int ConnectionTimeout { get; init; }
    public bool IsConnected => _client?.Connected ?? false;

    public ModbusClient(
        string ipAddress,
        int port = AnkerSolixConsts.DefaultPort,
        byte unitIdentifier = AnkerSolixConsts.DefaultUnitIdentifier,
        int connectionTimeout = 10000)
    {
        IpAddress = ipAddress;
        Port = port;
        UnitIdentifier = unitIdentifier;
        ConnectionTimeout = connectionTimeout;
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConnected)
        {
            _client = new TcpClient()
            {
                ReceiveTimeout = ConnectionTimeout,
                SendTimeout = ConnectionTimeout,
            };
            await _client.ConnectAsync(IpAddress, Port, cancellationToken);
            var factory = new ModbusFactory();
            _master = factory.CreateMaster(_client);
        }
    }

    public void Disconnect()
    {
        _master?.Dispose();
        _master = null;
        _client?.Dispose();
        _client = null;
    }

    public async Task<TResult> ReadRegisterAsync<TResult>(ushort address, CancellationToken cancellationToken = default) where TResult : ModbusType, new()
    {
        AnkerSolixConsts.RegisterDefinitions.TryGetValue(address, out var definition);

        var result = new TResult()
        {
            Address = address,
            Name = definition?.Name ?? "Unknown",
            Description = definition?.Description ?? "No description available"
        };

        var kind = definition?.Kind ?? RegisterKind.Holding;
        var data = await ReadRawRegistersAsync(kind, address, result.Size, cancellationToken);
        result.SetValue(data);

        return result;
    }

    public async Task<ushort[]> ReadRawRegistersAsync(RegisterKind kind, ushort startAddress, ushort count, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken);

        var task = kind == RegisterKind.Input
            ? _master!.ReadInputRegistersAsync(UnitIdentifier, startAddress, count)
            : _master!.ReadHoldingRegistersAsync(UnitIdentifier, startAddress, count);

        return await task.WaitAsync(cancellationToken);
    }

    public async Task WriteSingleRegisterAsync(ushort address, ushort value, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken);

        await _master!.WriteSingleRegisterAsync(UnitIdentifier, address, value)
            .WaitAsync(cancellationToken);
    }

    public Task WriteSingleRegisterAsync(ushort address, short value, CancellationToken cancellationToken = default)
        => WriteSingleRegisterAsync(address, unchecked((ushort)value), cancellationToken);

    public async Task WriteMultipleRegistersAsync(ushort address, uint value, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken);

        // Anker SOLIX devices use standard MODBUS big-endian word order
        // (high word first), consistent with how 32-bit values are read back.
        await _master!.WriteMultipleRegistersAsync(UnitIdentifier, address, NumericConverter.ToRegisters(value))
            .WaitAsync(cancellationToken);
    }

    public Task WriteMultipleRegistersAsync(ushort address, int value, CancellationToken cancellationToken = default)
        => WriteMultipleRegistersAsync(address, unchecked((uint)value), cancellationToken);

    public void Dispose()
    {
        Disconnect();
    }

    // -------------------------------------------------------------------------
    // Reconnect logic
    // -------------------------------------------------------------------------

    /// <summary>
    /// Ensures the client is connected before an operation.
    /// If the connection has been lost, attempts to reconnect up to
    /// <see cref="MaxReconnectAttempts"/> times with linear back-off before throwing
    /// <see cref="ModbusClientNotConnectedException"/>.
    /// </summary>
    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (IsConnected)
            return;

        // Clean up any stale connection state before attempting to reconnect.
        Disconnect();

        Exception? lastException = null;

        for (int attempt = 1; attempt <= MaxReconnectAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await ConnectAsync(cancellationToken);
                return;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastException = ex;

                if (attempt < MaxReconnectAttempts)
                    await Task.Delay(ReconnectDelayMs * attempt, cancellationToken);
            }
        }

        throw new ModbusClientNotConnectedException(lastException);
    }
}
