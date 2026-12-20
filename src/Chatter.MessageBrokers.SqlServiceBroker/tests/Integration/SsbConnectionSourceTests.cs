using System.Threading;
using System.Threading.Tasks;
using Chatter.MessageBrokers.SqlServiceBroker.Configuration;
using Chatter.MessageBrokers.SqlServiceBroker.Receiving;
using Chatter.Testing.Core.Integration;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Chatter.MessageBrokers.SqlServiceBroker.Tests.Integration
{
    [Trait("Category", "Integration")]
    [Collection(SqlServiceBrokerCollection.Name)]
    public class SsbConnectionSourceTests
    {
        private readonly SqlServiceBrokerFixture _fixture;

        public SsbConnectionSourceTests(SqlServiceBrokerFixture fixture)
            => _fixture = fixture;

        [RequiresDockerFact]
        public async Task EveryOpenedConnectionHasMarsOnEvenWhenTheConfiguredStringTurnsItOff()
        {
            var configured = new SqlConnectionStringBuilder(_fixture.GetAppConnectionString()) { MultipleActiveResultSets = false };
            var source = new SqlClientConnectionSource(new SqlServiceBrokerOptions(configured.ConnectionString, "application/json"));

            for (var open = 0; open < 2; open++)
            {
                await using var connection = await source.OpenAsync(CancellationToken.None);
                new SqlConnectionStringBuilder(connection.ConnectionString).MultipleActiveResultSets.Should().BeTrue();
                new SqlConnectionStringBuilder(connection.ConnectionString).InitialCatalog.Should().Be(configured.InitialCatalog);
            }
        }
    }
}
