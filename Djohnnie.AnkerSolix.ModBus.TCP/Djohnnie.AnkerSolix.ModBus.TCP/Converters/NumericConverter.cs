using Djohnnie.AnkerSolix.ModBus.TCP.Constants;
using NModbus.Utility;

namespace Djohnnie.AnkerSolix.ModBus.TCP.Converters;

/// <summary>
/// Converts raw register words to typed values. Anker SOLIX devices use standard
/// MODBUS big-endian ordering: most-significant byte first within a register, and
/// most-significant word (high word) first for 32-bit values.
/// </summary>
internal static class NumericConverter
{
    internal static void SetValue(this Types.UInt16 result, ReadOnlySpan<ushort> data)
    {
        result.SetValue(data[0]);
    }

    internal static void SetValue(this Types.Int16 result, ReadOnlySpan<ushort> data)
    {
        result.SetValue(unchecked((short)data[0]));
    }

    internal static void SetValue(this Types.UInt32 result, ReadOnlySpan<ushort> data)
    {
        result.SetValue(ModbusUtility.GetUInt32(data[0], data[1]));
    }

    internal static void SetValue(this Types.Int32 result, ReadOnlySpan<ushort> data)
    {
        result.SetValue(unchecked((int)ModbusUtility.GetUInt32(data[0], data[1])));
    }

    /// <summary>Splits a 32-bit value into two register words, high word first.</summary>
    internal static ushort[] ToRegisters(uint value)
        => [(ushort)(value >> 16), (ushort)(value & 0xFFFF)];

    // -------------------------------------------------------------------------
    // Batch-read factory: creates and populates a typed ModbusType from a slice
    // of a raw register buffer without an extra round-trip.
    // -------------------------------------------------------------------------

    /// <summary>
    /// Creates a <see cref="Types.ModbusType"/> instance for <paramref name="def"/>
    /// by parsing <paramref name="raw"/>[<paramref name="offset"/> .. offset+Size].
    /// </summary>
    internal static Types.ModbusType ParseFromSlice(RegisterDefinition def, ushort[] raw, int offset)
    {
        var slice = new ReadOnlySpan<ushort>(raw, offset, def.Size);

        if (def.Type == typeof(Types.UInt16))
        {
            var r = MakeBase<Types.UInt16>(def);
            r.SetValue(slice);
            return r;
        }
        if (def.Type == typeof(Types.Int16))
        {
            var r = MakeBase<Types.Int16>(def);
            r.SetValue(slice);
            return r;
        }
        if (def.Type == typeof(Types.UInt32))
        {
            var r = MakeBase<Types.UInt32>(def);
            r.SetValue(slice);
            return r;
        }
        if (def.Type == typeof(Types.Int32))
        {
            var r = MakeBase<Types.Int32>(def);
            r.SetValue(slice);
            return r;
        }

        throw new NotSupportedException($"Unsupported MODBUS type '{def.Type}' for address {def.Address}.");
    }

    private static T MakeBase<T>(RegisterDefinition def) where T : Types.ModbusType, new() =>
        new T { Address = def.Address, Name = def.Name, Description = def.Description };
}
