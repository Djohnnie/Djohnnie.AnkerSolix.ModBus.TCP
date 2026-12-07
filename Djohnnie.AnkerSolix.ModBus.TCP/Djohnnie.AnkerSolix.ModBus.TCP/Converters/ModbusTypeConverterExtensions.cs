using Djohnnie.AnkerSolix.ModBus.TCP.Types;

namespace Djohnnie.AnkerSolix.ModBus.TCP.Converters;

internal static class ModbusTypeConverterExtensions
{
    internal static void SetValue<TType>(this TType result, ushort[] data) where TType : ModbusType
    {
        switch (result)
        {
            case Types.UInt16 uint16:
                uint16.SetValue(data.AsSpan());
                break;
            case Types.Int16 int16:
                int16.SetValue(data.AsSpan());
                break;
            case Types.UInt32 uint32:
                uint32.SetValue(data.AsSpan());
                break;
            case Types.Int32 int32:
                int32.SetValue(data.AsSpan());
                break;
            default:
                throw new NotImplementedException("Type not implemented");
        }
    }
}
