using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Xunit;

namespace Chatter.MessageBrokers.Tests.Serialization.UsingChatterJson
{
    // ====================================================================================
    // CHARACTERIZATION tests for the READ-leniency edges of the shared ChatterJson.Options —
    // the corners of NumericWriteStringReadEnumConverter and NewtonsoftLenientBooleanConverter
    // that the happy-path coverage in WhenSerializing.cs does not reach. Every value below is
    // accepted TODAY; the leniency is deliberate Newtonsoft read-parity, so that a body written
    // by one version of a message handler still deserializes in another during a rolling deploy.
    // These are a guard against a later narrowing of the read paths, not a specification of
    // desired behavior — nothing here should be "fixed" by tightening a converter.
    //
    // NOT repeated here (already pinned elsewhere): valid enum name, case-insensitive enum name,
    // numeric enum member, numeric write-parity and unknown-enum-name-throws in WhenSerializing.cs;
    // the common quoted/numeric boolean forms ("True"/"FALSE"/"1"/"0" and a bare 1/0) in
    // UsingJsonBodyConverter/WhenConverting.cs (MustAcceptQuotedBooleanOnReadForBoolMember).
    // ====================================================================================
    public class WhenLenientlyReadingEnumsAndBooleans : Testing.Core.Context
    {
        private enum BookingStatus
        {
            Pending = 0,
            Booked = 1,
            Cancelled = 2,
        }

        private class EnumPoco
        {
            public BookingStatus Status { get; set; }
        }

        private class BooleanPoco
        {
            public bool Enabled { get; set; }
        }

        // The numeric read path calls Enum.ToObject, which does NOT check membership. A value that
        // names no declared member deserializes into the enum-typed property as-is.
        [Fact]
        public void MustReadUndefinedNumericEnumValue()
        {
            var deserialized = JsonSerializer.Deserialize<EnumPoco>("{\"Status\":999}", ChatterJson.Options);

            ((int)deserialized.Status).Should().Be(999);
        }

        // Enum.Parse accepts a numeric value expressed as a STRING, and applies no membership check
        // to it either — so the quoted form is lenient in exactly the same way as the bare one.
        [Fact]
        public void MustReadUndefinedNumericEnumValueWrittenAsString()
        {
            var deserialized = JsonSerializer.Deserialize<EnumPoco>("{\"Status\":\"999\"}", ChatterJson.Options);

            ((int)deserialized.Status).Should().Be(999);
        }

        // A negative numeric string is accepted for a signed-backed enum, again without membership
        // validation.
        [Fact]
        public void MustReadNegativeNumericEnumValueWrittenAsString()
        {
            var deserialized = JsonSerializer.Deserialize<EnumPoco>("{\"Status\":\"-1\"}", ChatterJson.Options);

            ((int)deserialized.Status).Should().Be(-1);
        }

        // Enum.Parse tolerates Newtonsoft's comma-separated combination syntax and ORs the members
        // together, whether or not the enum carries [Flags].
        [Fact]
        public void MustReadCommaSeparatedEnumNamesAsCombinedValue()
        {
            var deserialized = JsonSerializer.Deserialize<EnumPoco>("{\"Status\":\"Booked,Cancelled\"}", ChatterJson.Options);

            ((int)deserialized.Status).Should().Be((int)BookingStatus.Booked | (int)BookingStatus.Cancelled);
        }

        [Flags]
        private enum Access
        {
            None = 0,
            Read = 1,
            Write = 2,
        }

        private enum ByteStatus : byte { Low = 1, High = 255 }

        private enum SByteStatus : sbyte { Negative = -1 }

        private enum UIntStatus : uint { Max = uint.MaxValue }

        private enum LongStatus : long { Min = long.MinValue }

        private enum ULongStatus : ulong { Max = ulong.MaxValue }

        private class TypedEnumPoco
        {
            public Access Access { get; set; }
            public ByteStatus Byte { get; set; }
            public SByteStatus SByte { get; set; }
            public UIntStatus UInt { get; set; }
            public LongStatus Long { get; set; }
            public ULongStatus ULong { get; set; }
        }

        private class NullableEnumPoco
        {
            public BookingStatus? Status { get; set; }
        }

        private static readonly string BookingStatusName = typeof(BookingStatus).ToString();

        // Write zero-extends unsigned and sign-extends signed underlying types, as Convert.ToInt64 does.
        [Fact]
        public void MustRoundTripEveryUnderlyingTypeAsItsNumericValue()
        {
            var original = new TypedEnumPoco
            {
                Access = Access.Read | Access.Write,
                Byte = ByteStatus.High,
                SByte = SByteStatus.Negative,
                UInt = UIntStatus.Max,
                Long = LongStatus.Min,
                ULong = ULongStatus.Max,
            };

            var json = JsonSerializer.Serialize(original, ChatterJson.Options);

            json.Should().Be($"{{\"Access\":3,\"Byte\":255,\"SByte\":-1,\"UInt\":{uint.MaxValue},\"Long\":{long.MinValue},\"ULong\":{ulong.MaxValue}}}");
            JsonSerializer.Deserialize<TypedEnumPoco>(json, ChatterJson.Options).Should().BeEquivalentTo(original);
        }

        [Fact]
        public void MustReadFlagsEnumFromCommaSeparatedNames()
        {
            var deserialized = JsonSerializer.Deserialize<TypedEnumPoco>("{\"Access\":\"read, WRITE\"}", ChatterJson.Options);

            deserialized.Access.Should().Be(Access.Read | Access.Write);
        }

        // The numeric read path truncates to the underlying size, as Enum.ToObject does.
        [Fact]
        public void MustTruncateOutOfRangeNumberToTheUnderlyingType()
        {
            var deserialized = JsonSerializer.Deserialize<TypedEnumPoco>("{\"Byte\":300,\"SByte\":255,\"UInt\":-1}", ChatterJson.Options);

            ((byte)deserialized.Byte).Should().Be(44);
            ((sbyte)deserialized.SByte).Should().Be(-1);
            ((uint)deserialized.UInt).Should().Be(uint.MaxValue);
        }

        [Fact]
        public void MustReadNumericStringsForLongAndULongEnums()
        {
            var deserialized = JsonSerializer.Deserialize<TypedEnumPoco>($"{{\"Long\":\"{long.MinValue}\",\"ULong\":\"{ulong.MaxValue}\"}}", ChatterJson.Options);

            deserialized.Long.Should().Be(LongStatus.Min);
            deserialized.ULong.Should().Be(ULongStatus.Max);
        }

        // The converter once received Nullable<TEnum> as the type to convert and threw ArgumentException on read.
        [Fact]
        public void MustRoundTripNullableEnum()
        {
            JsonSerializer.Serialize(new NullableEnumPoco { Status = BookingStatus.Booked }, ChatterJson.Options).Should().Be("{\"Status\":1}");
            JsonSerializer.Serialize(new NullableEnumPoco(), ChatterJson.Options).Should().Be("{\"Status\":null}");
            JsonSerializer.Deserialize<NullableEnumPoco>("{\"Status\":\"booked\"}", ChatterJson.Options).Status.Should().Be(BookingStatus.Booked);
            JsonSerializer.Deserialize<NullableEnumPoco>("{\"Status\":2}", ChatterJson.Options).Status.Should().Be(BookingStatus.Cancelled);
            JsonSerializer.Deserialize<NullableEnumPoco>("{\"Status\":null}", ChatterJson.Options).Status.Should().BeNull();
        }

        // A JsonConverter<object> is wrapped per enum in a casting converter that boxes every value.
        // WhenReflectionIsDisabledUnderTheJit.MustReadEnumsLenientlyWithoutDynamicCode pins the boxed fallback.
        [Fact]
        public void MustUseATypedConverterPerEnum()
        {
            ChatterJson.Options.GetConverter(typeof(BookingStatus)).Should().BeAssignableTo<JsonConverter<BookingStatus>>();
            ChatterJson.Options.GetConverter(typeof(ULongStatus)).Should().BeAssignableTo<JsonConverter<ULongStatus>>();
        }

        [Fact]
        public void MustThrowNamingTheValueOnUnknownEnumName()
        {
            var act = () => JsonSerializer.Deserialize<EnumPoco>("{\"Status\":\"NotARealStatus\"}", ChatterJson.Options);

            act.Should().Throw<JsonException>().Which.Message.Should().Be($"The JSON value 'NotARealStatus' could not be converted to {BookingStatusName}.");
        }

        [Fact]
        public void MustThrowNamingTheValueOnNonIntegralNumber()
        {
            var act = () => JsonSerializer.Deserialize<EnumPoco>("{\"Status\":1.5}", ChatterJson.Options);

            act.Should().Throw<JsonException>().Which.Message.Should().Be($"The JSON value '1.5' could not be converted to {BookingStatusName}.");
        }

        [Fact]
        public void MustThrowNamingTheValueOnNegativeNumberForULongEnum()
        {
            var act = () => JsonSerializer.Deserialize<TypedEnumPoco>("{\"ULong\":-1}", ChatterJson.Options);

            act.Should().Throw<JsonException>().Which.Message.Should().Be($"The JSON value '-1' could not be converted to {typeof(ULongStatus)}.");
        }

        [Fact]
        public void MustThrowNamingTheTokenOnNonScalarToken()
        {
            var act = () => JsonSerializer.Deserialize<EnumPoco>("{\"Status\":true}", ChatterJson.Options);

            act.Should().Throw<JsonException>().Which.Message.Should().Be($"Unexpected token True when reading enum {BookingStatusName}.");
        }

        [Fact]
        public void MustThrowOnNullForNonNullableEnum()
        {
            var act = () => JsonSerializer.Deserialize<EnumPoco>("{\"Status\":null}", ChatterJson.Options);

            act.Should().Throw<JsonException>().Which.Message.Should().Be($"The JSON value could not be converted to {BookingStatusName}. Path: $.Status | LineNumber: 0 | BytePositionInLine: 14.");
        }

        // bool.TryParse trims surrounding whitespace, so a padded quoted boolean is accepted too.
        [Fact]
        public void MustReadQuotedBooleanWithSurroundingWhitespace()
        {
            var deserialized = JsonSerializer.Deserialize<BooleanPoco>("{\"Enabled\":\" true \"}", ChatterJson.Options);

            deserialized.Enabled.Should().BeTrue();
        }
    }
}
