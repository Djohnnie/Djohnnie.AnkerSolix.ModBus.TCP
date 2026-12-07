using Djohnnie.AnkerSolix.ModBus.TCP.Constants;

namespace Djohnnie.AnkerSolix.ModBus.TCP.Model;

/// <summary>
/// Internal helpers for reading typed values from a <see cref="BatchResult"/>, applying the
/// Anker "Gain" (<c>ActualValue = RegisterValue / Gain</c>), and building definition lists.
/// </summary>
internal static class GainHelper
{
    internal static ushort? U16(this BatchResult r, ushort addr)
        => r.TryGet<Types.UInt16>(addr, out var v) ? v.Value : null;

    internal static int? I32(this BatchResult r, ushort addr)
        => r.TryGet<Types.Int32>(addr, out var v) ? v.Value : null;

    internal static uint? U32(this BatchResult r, ushort addr)
        => r.TryGet<Types.UInt32>(addr, out var v) ? v.Value : null;

    /// <summary>UInt32 raw value / Gain → double. Returns null if the register failed.</summary>
    internal static double? GainedU32(this BatchResult r, ushort addr)
        => r.U32(addr) is uint raw ? raw / (double)GainOf(addr) : null;

    /// <summary>Maps a UInt16 register onto an enum. Returns null if the register failed.</summary>
    internal static TEnum? Enum<TEnum>(this BatchResult r, ushort addr) where TEnum : struct, System.Enum
        => r.U16(addr) is ushort raw ? (TEnum)System.Enum.ToObject(typeof(TEnum), raw) : null;

    private static ushort GainOf(ushort addr)
        => AnkerSolixConsts.RegisterDefinitions.TryGetValue(addr, out var def) && def.Gain > 0 ? def.Gain : (ushort)1;

    /// <summary>
    /// Returns the <see cref="RegisterDefinition"/>s for the given register addresses,
    /// silently skipping any address not present in <see cref="AnkerSolixConsts.RegisterDefinitions"/>.
    /// </summary>
    internal static IReadOnlyList<RegisterDefinition> DefinitionsFor(params ushort[] addresses)
        => addresses
            .Where(AnkerSolixConsts.RegisterDefinitions.ContainsKey)
            .Select(a => AnkerSolixConsts.RegisterDefinitions[a])
            .ToList();
}
