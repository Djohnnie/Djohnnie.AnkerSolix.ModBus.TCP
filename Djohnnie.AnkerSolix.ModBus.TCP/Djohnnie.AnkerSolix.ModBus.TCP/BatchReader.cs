using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using Djohnnie.AnkerSolix.ModBus.TCP.Converters;
using Djohnnie.AnkerSolix.ModBus.TCP.Model;
using Djohnnie.AnkerSolix.ModBus.TCP.Types;
using NModbus;

namespace Djohnnie.AnkerSolix.ModBus.TCP;

/// <summary>
/// Reads multiple MODBUS registers from an Anker SOLIX device in as few TCP round-trips
/// as possible by grouping contiguous (or nearly contiguous) address ranges into batches.
/// Input registers (FC 0x04) and holding registers (FC 0x03) are batched separately.
/// </summary>
public interface IBatchReader
{
    /// <summary>
    /// Reads all registers described by <paramref name="definitions"/> in optimised batches.
    /// Always returns a <see cref="BatchResult"/>; failed runs / failed parses are recorded
    /// in <see cref="BatchResult.Errors"/> rather than throwing.
    /// </summary>
    Task<BatchResult> ReadBatchAsync(
        IEnumerable<RegisterDefinition> definitions,
        CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IBatchReader"/>
public sealed class BatchReader : IBatchReader
{
    /// <summary>
    /// Maximum gap (in spare registers) between two adjacent definitions that will still
    /// be merged into a single read request. Larger gaps trigger a new request.
    /// </summary>
    private const int MaxGap = 8;

    /// <summary>MODBUS FC03/FC04 limit: maximum registers per read call.</summary>
    private const int MaxRegistersPerRequest = 125;

    private readonly IModbusClient _client;

    public BatchReader(IModbusClient client) => _client = client;

    /// <inheritdoc/>
    public async Task<BatchResult> ReadBatchAsync(
        IEnumerable<RegisterDefinition> definitions,
        CancellationToken cancellationToken = default)
    {
        var values = new Dictionary<ushort, ModbusType>();
        var errors = new Dictionary<ushort, Exception>();

        foreach (var run in BuildRuns(definitions))
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var raw = await _client.ReadRawRegistersAsync(
                    run.Kind, run.StartAddress, (ushort)run.Length, cancellationToken);

                foreach (var def in run.Definitions)
                    Parse(def, raw, def.Address - run.StartAddress, values, errors);
            }
            catch (SlaveException) when (run.Definitions.Count > 1)
            {
                // The device rejected the batched range (e.g. an undocumented address inside the
                // gap). Fall back to reading each register on its own so one bad address does not
                // take down the whole run.
                foreach (var def in run.Definitions)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var raw = await _client.ReadRawRegistersAsync(
                            def.Kind, def.Address, def.Size, cancellationToken);
                        Parse(def, raw, 0, values, errors);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex)
                    {
                        errors[def.Address] = ex;
                    }
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                foreach (var def in run.Definitions)
                    errors[def.Address] = ex;
            }
        }

        return new BatchResult(values, errors);
    }

    private static void Parse(
        RegisterDefinition def,
        ushort[] raw,
        int offset,
        Dictionary<ushort, ModbusType> values,
        Dictionary<ushort, Exception> errors)
    {
        try
        {
            values[def.Address] = NumericConverter.ParseFromSlice(def, raw, offset);
        }
        catch (Exception ex)
        {
            errors[def.Address] = ex;
        }
    }

    // -------------------------------------------------------------------------
    // Run-building logic
    // -------------------------------------------------------------------------

    private static List<Run> BuildRuns(IEnumerable<RegisterDefinition> definitions)
    {
        var runs = new List<Run>();

        // Input and holding registers are separate tables and need different function codes.
        foreach (var group in definitions.Where(d => d.Size > 0).GroupBy(d => d.Kind))
        {
            var sorted = group.OrderBy(d => d.Address).ToList();
            var current = new Run(sorted[0]);

            for (int i = 1; i < sorted.Count; i++)
            {
                var def = sorted[i];

                // Address where the current run ends (exclusive).
                int currentEnd = current.StartAddress + current.Length;

                int gap = def.Address - currentEnd;
                int newLength = (def.Address + def.Size) - current.StartAddress;

                if (gap <= MaxGap && newLength <= MaxRegistersPerRequest)
                {
                    current.Extend(def);
                }
                else
                {
                    runs.Add(current);
                    current = new Run(def);
                }
            }

            runs.Add(current);
        }

        return runs;
    }

    // -------------------------------------------------------------------------
    // Private helper: represents one contiguous read block
    // -------------------------------------------------------------------------

    private sealed class Run
    {
        public RegisterKind Kind { get; }
        public ushort StartAddress { get; }
        public int Length { get; private set; }
        public List<RegisterDefinition> Definitions { get; } = new();

        public Run(RegisterDefinition first)
        {
            Kind = first.Kind;
            StartAddress = first.Address;
            Length = first.Size;
            Definitions.Add(first);
        }

        public void Extend(RegisterDefinition def)
        {
            // New length = span from our start to the end of this definition.
            Length = Math.Max(Length, (def.Address + def.Size) - StartAddress);
            Definitions.Add(def);
        }
    }
}
