using Chatter.MessageBrokers.SqlServiceBroker.Configuration;
using Chatter.MessageBrokers.SqlServiceBroker.Receiving;
using FluentAssertions;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Chatter.MessageBrokers.SqlServiceBroker.Tests.Receiving.UsingSqlClientConnectionSource
{
    public class WhenOpening : Testing.Core.Context
    {
        [Fact]
        public async Task MustThrowArgumentExceptionOnEveryOpenAndNotOnConstructionForMalformedConnectionString()
        {
            var source = new SqlClientConnectionSource(new SqlServiceBrokerOptions("not a connection string", "application/json"));

            await source.Invoking(s => s.OpenAsync(CancellationToken.None)).Should().ThrowAsync<ArgumentException>();
            await source.Invoking(s => s.OpenAsync(CancellationToken.None)).Should().ThrowAsync<ArgumentException>();
        }
    }
}
