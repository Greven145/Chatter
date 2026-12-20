using Chatter.MessageBrokers.Sending;
using FluentAssertions;
using System;
using System.Text;
using Xunit;

namespace Chatter.MessageBrokers.Tests.Sending.UsingHashedBodyGuidGenerator
{
    public class WhenGeneratingIdFromFixedSeed : Testing.Core.Context
    {
        private readonly HashedBodyGuidGenerator _sut = new HashedBodyGuidGenerator();

        // Golden ids harvested from the SHA256CryptoServiceProvider implementation; message ids are
        // persisted and deduplicated on, so the seed-to-id mapping is a cross-version contract.
        [Theory]
        [InlineData("", "42c4b0e3-fc98-141c-9afb-f4c8996fb924")]
        [InlineData("deterministic-seed", "d996bc7f-da9f-07a8-650d-482f55f989d3")]
        [InlineData("{\"Name\":\"éü\U0001F600\"}", "fce56ef3-9174-c314-8434-a0f8d3684d7b")]
        public void MustReturnTheGoldenGuid(string seed, string expected)
            => _sut.GenerateId(Encoding.UTF8.GetBytes(seed)).Should().Be(Guid.Parse(expected));
    }
}
