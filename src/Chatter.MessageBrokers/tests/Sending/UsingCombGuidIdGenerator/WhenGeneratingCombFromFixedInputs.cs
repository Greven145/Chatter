using Chatter.MessageBrokers.Sending;
using FluentAssertions;
using System;
using System.Globalization;
using Xunit;

namespace Chatter.MessageBrokers.Tests.Sending.UsingCombGuidIdGenerator
{
    public class WhenGeneratingCombFromFixedInputs : Testing.Core.Context
    {
        private static readonly Guid Random = Guid.Parse("01234567-89ab-cdef-0123-456789abcdef");

        // Golden ids harvested from the BitConverter/Array.Reverse implementation; the last 6 bytes
        // carry SQL Server-ordered days and 1/300 s ticks.
        [Theory]
        [InlineData("1900-01-01T00:00:00.0000000Z", "01234567-89ab-cdef-0123-000000000000")]
        [InlineData("2026-12-20T13:37:42.1234567Z", "01234567-89ab-cdef-0123-b52600e096ae")]
        [InlineData("2079-06-06T23:59:59.9999999Z", "01234567-89ab-cdef-0123-ffff018b8202")]
        public void MustReturnTheGoldenGuid(string now, string expected)
            => CombGuidIdGenerator.GenerateComb(Random, DateTime.Parse(now, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal))
                .Should().Be(Guid.Parse(expected));
    }
}
