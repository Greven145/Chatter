using Chatter.MessageBrokers.Context;
using Chatter.MessageBrokers.Receiving;
using FluentAssertions;
using System;
using Xunit;

namespace Chatter.MessageBrokers.Tests.Context.UsingTransactionContext
{
    public class WhenConstructing : Testing.Core.Context
    {
        [Fact]
        public void MustDefaultReceiverToNullForParameterlessConstructor()
            => new TransactionContext().TransactionReceiver.Should().BeNull();

        [Fact]
        public void MustDefaultModeToReceiveOnlyForParameterlessConstructor()
            => new TransactionContext().TransactionMode.Should().Be(TransactionMode.ReceiveOnly);

        [Fact]
        public void MustMapReceiverForSingleArgConstructor()
            => new TransactionContext("receiver").TransactionReceiver.Should().Be("receiver");

        [Fact]
        public void MustDefaultModeToReceiveOnlyForSingleArgConstructor()
            => new TransactionContext("receiver").TransactionMode.Should().Be(TransactionMode.ReceiveOnly);

        [Fact]
        public void MustMapReceiverForTwoArgConstructor()
            => new TransactionContext("receiver", TransactionMode.FullAtomicityViaInfrastructure).TransactionReceiver.Should().Be("receiver");

        [Fact]
        public void MustMapModeForTwoArgConstructor()
            => new TransactionContext("receiver", TransactionMode.FullAtomicityViaInfrastructure)
                .TransactionMode.Should().Be(TransactionMode.FullAtomicityViaInfrastructure);

        [Fact]
        public void MustExposeContextContainer()
            => new TransactionContext().Container.Should().NotBeNull();

        [Fact]
        public void MustExposeTheSameContextContainerOnEveryRead()
        {
            var sut = new TransactionContext();
            sut.Container.Include("value");

            sut.Container.Should().BeSameAs(sut.Container);
            sut.Container.Get<string>().Should().Be("value");
        }

        [Fact]
        public void MustNotAllocateAContextContainerUntilItIsRead()
        {
            new TransactionContext();
            var before = GC.GetAllocatedBytesForCurrentThread();

            _ = new TransactionContext("receiver", TransactionMode.None);

            (GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThanOrEqualTo(40);
        }
    }
}
