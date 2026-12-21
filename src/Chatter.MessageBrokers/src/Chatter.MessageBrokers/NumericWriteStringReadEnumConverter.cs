using System;
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chatter.MessageBrokers
{
    /// <summary>
    /// Global enum <see cref="JsonConverterFactory"/> restoring Newtonsoft read-leniency parity for enum DTO
    /// properties: Newtonsoft's default <c>JsonConvert.DeserializeObject</c> accepted BOTH the enum NAME
    /// (e.g. <c>{"Status":"Booked"}</c>) and its numeric value on read, whereas System.Text.Json's shared
    /// <see cref="ChatterJson.Options"/> (no enum converter) reads numbers ONLY and throws
    /// <see cref="JsonException"/> on a name. This converter accepts names (case-insensitively, matching
    /// Newtonsoft) AND numbers on READ, while WRITING the numeric value so the wire output stays byte-identical
    /// to both the prior Newtonsoft serialization and the pre-converter STJ output (Newtonsoft's default and
    /// STJ's default both write enums as numbers). Golden byte-parity is therefore preserved.
    /// </summary>
    /// <remarks>
    /// READ-leniency-only by construction: the write path emits the numeric value via
    /// <see cref="Utf8JsonWriter.WriteNumberValue(long)"/> (signed) / <c>WriteNumberValue(ulong)</c>
    /// (for <c>ulong</c>-backed enums), never the name, so no <c>WriteAsString</c>-style wire change is
    /// introduced. Nullable enum members are handled by STJ's surrounding nullable wrapper (it unwraps to the
    /// underlying enum type and dispatches here), so this converter only needs to match non-nullable enum types.
    /// One closed <see cref="JsonConverter{T}"/> per enum avoids boxing each value. Native AOT cannot construct
    /// one with <c>MakeGenericType</c>, so without dynamic code each enum gets its own <c>object</c>-typed converter.
    /// </remarks>
    internal sealed class NumericWriteStringReadEnumConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

        // MakeGenericType needs no IL3050 suppression: the analyzer honors the IsDynamicCodeSupported guard.
        [UnconditionalSuppressMessage("Trimming", "IL2071", Justification = "typeToConvert is an enum, and every value type has the public parameterless constructor that TEnum's struct constraint demands.")]
        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
            => RuntimeFeature.IsDynamicCodeSupported
                ? (JsonConverter)Activator.CreateInstance(typeof(TypedEnumConverter<>).MakeGenericType(typeToConvert))
                : new BoxedEnumConverter(typeToConvert);

        private sealed class TypedEnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
        {
            private static readonly TypeCode _underlying = Type.GetTypeCode(typeof(TEnum));

            public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.String:
                        var name = reader.GetString();
                        return Enum.TryParse<TEnum>(name, ignoreCase: true, out var parsed)
                            ? parsed
                            : ThrowHelper.UnconvertibleValue<TEnum>(name, typeof(TEnum));

                    case JsonTokenType.Number when _underlying == TypeCode.UInt64:
                        return reader.TryGetUInt64(out var unsignedValue)
                            ? Unsafe.As<ulong, TEnum>(ref unsignedValue)
                            : ThrowHelper.UnconvertibleNumber<TEnum>(ref reader, typeof(TEnum));

                    case JsonTokenType.Number:
                        return reader.TryGetInt64(out var signedValue)
                            ? FromInt64(signedValue)
                            : ThrowHelper.UnconvertibleNumber<TEnum>(ref reader, typeof(TEnum));

                    case JsonTokenType.Null:
                        // STJ's own message for null into a value type, as the boxed converter's unbox raised.
                        throw new JsonException();

                    default:
                        return ThrowHelper.UnexpectedToken<TEnum>(reader.TokenType, typeof(TEnum));
                }
            }

            public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
            {
                // INVARIANT: widens as Convert.ToInt64 widens the boxed enum (sign-extend signed, zero-extend
                // unsigned). Oracle: MustRoundTripEveryUnderlyingTypeAsItsNumericValue; writing UInt32 as int
                // or SByte as byte reddens it.
                switch (_underlying)
                {
                    case TypeCode.UInt64: writer.WriteNumberValue(Unsafe.As<TEnum, ulong>(ref value)); break;
                    case TypeCode.Int64: writer.WriteNumberValue(Unsafe.As<TEnum, long>(ref value)); break;
                    case TypeCode.UInt32: writer.WriteNumberValue(Unsafe.As<TEnum, uint>(ref value)); break;
                    case TypeCode.Int32: writer.WriteNumberValue(Unsafe.As<TEnum, int>(ref value)); break;
                    case TypeCode.UInt16: writer.WriteNumberValue(Unsafe.As<TEnum, ushort>(ref value)); break;
                    case TypeCode.Int16: writer.WriteNumberValue(Unsafe.As<TEnum, short>(ref value)); break;
                    case TypeCode.Byte: writer.WriteNumberValue(Unsafe.As<TEnum, byte>(ref value)); break;
                    default: writer.WriteNumberValue(Unsafe.As<TEnum, sbyte>(ref value)); break;
                }
            }

            // INVARIANT: truncates to the underlying size, as Enum.ToObject(Type, long) does. Oracle:
            // MustTruncateOutOfRangeNumberToTheUnderlyingType; a checked or saturating cast reddens it.
            private static TEnum FromInt64(long value)
            {
                switch (Unsafe.SizeOf<TEnum>())
                {
                    case 1: var b = (byte)value; return Unsafe.As<byte, TEnum>(ref b);
                    case 2: var s = (ushort)value; return Unsafe.As<ushort, TEnum>(ref s);
                    case 4: var i = (uint)value; return Unsafe.As<uint, TEnum>(ref i);
                    default: return Unsafe.As<long, TEnum>(ref value);
                }
            }
        }

        // One instance per enum type: STJ passes Nullable<TEnum> as typeToConvert through a converter typed
        // object, so the enum type is fixed at creation instead of unwrapped and inspected on every read.
        private sealed class BoxedEnumConverter : JsonConverter<object>
        {
            private readonly Type _enumType;
            private readonly bool _unsigned;

            public BoxedEnumConverter(Type enumType)
            {
                _enumType = enumType;
                _unsigned = Enum.GetUnderlyingType(enumType) == typeof(ulong);
            }

            public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

            public override object Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.String:
                        // Newtonsoft parsed enum names case-insensitively (and tolerated comma-separated
                        // [Flags] combinations). Enum.TryParse(ignoreCase: true) restores both behaviors.
                        var name = reader.GetString();
                        return Enum.TryParse(_enumType, name, ignoreCase: true, out var parsed)
                            ? parsed
                            : ThrowHelper.UnconvertibleValue<object>(name, _enumType);

                    case JsonTokenType.Number:
                        // Route through the underlying integral type so values outside the int range
                        // (long/ulong-backed enums) round-trip.
                        if (_unsigned)
                        {
                            return reader.TryGetUInt64(out var unsignedValue)
                                ? Enum.ToObject(_enumType, unsignedValue)
                                : ThrowHelper.UnconvertibleNumber<object>(ref reader, _enumType);
                        }

                        return reader.TryGetInt64(out var signedValue)
                            ? Enum.ToObject(_enumType, signedValue)
                            : ThrowHelper.UnconvertibleNumber<object>(ref reader, _enumType);

                    default:
                        return ThrowHelper.UnexpectedToken<object>(reader.TokenType, _enumType);
                }
            }

            public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
            {
                // Write the NUMERIC value to preserve Newtonsoft/STJ default numeric wire parity.
                if (Enum.GetUnderlyingType(value.GetType()) == typeof(ulong))
                {
                    writer.WriteNumberValue(Convert.ToUInt64(value));
                }
                else
                {
                    writer.WriteNumberValue(Convert.ToInt64(value));
                }
            }
        }

        // Throws live out of line so the read paths stay small enough to inline.
        private static class ThrowHelper
        {
            [DoesNotReturn]
            internal static T UnconvertibleValue<T>(string value, Type enumType)
                => throw new JsonException($"The JSON value '{value}' could not be converted to {enumType}.");

            // The raw text of the current number token, so a numeric value with no integral representation
            // is named in the failure the way an unparseable enum name is.
            [DoesNotReturn]
            internal static T UnconvertibleNumber<T>(ref Utf8JsonReader reader, Type enumType)
                => UnconvertibleValue<T>(
                    reader.HasValueSequence
                        ? Encoding.UTF8.GetString(reader.ValueSequence.ToArray())
                        : Encoding.UTF8.GetString(reader.ValueSpan),
                    enumType);

            [DoesNotReturn]
            internal static T UnexpectedToken<T>(JsonTokenType tokenType, Type enumType)
                => throw new JsonException($"Unexpected token {tokenType} when reading enum {enumType}.");
        }
    }
}
