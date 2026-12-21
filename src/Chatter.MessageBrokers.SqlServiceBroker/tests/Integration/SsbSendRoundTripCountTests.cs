using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Chatter.MessageBrokers.Context;
using Chatter.MessageBrokers.Receiving;
using Chatter.MessageBrokers.Sending;
using Chatter.MessageBrokers.SqlServiceBroker.Configuration;
using Chatter.MessageBrokers.SqlServiceBroker.Sending;
using Chatter.MessageBrokers.SqlServiceBroker.Tests.Receiving;
using Chatter.Testing.Core.Integration;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Chatter.MessageBrokers.SqlServiceBroker.Tests.Integration
{
    // Counts the server round trips SqlServiceBrokerSender.Dispatch takes per message, through SqlClient's own
    // connection statistics. Dispatch reuses a caller-owned transaction that is rolled back afterwards, so no
    // message reaches a queue another test reads.
    [Trait("Category", "Integration")]
    [Collection(SqlServiceBrokerCollection.Name)]
    public class SsbSendRoundTripCountTests
    {
        private readonly SqlServiceBrokerFixture _fixture;

        public SsbSendRoundTripCountTests(SqlServiceBrokerFixture fixture)
            => _fixture = fixture;

        private static SqlServiceBrokerSender CreateSender(bool endConversationAfterDispatch)
        {
            var converter = new Mock<IBrokeredMessageBodyConverter>();
            converter.Setup(c => c.Convert(It.IsAny<object>())).Returns(new byte[] { 1, 2, 3 });
            var factory = new Mock<IBodyConverterFactory>();
            factory.Setup(f => f.CreateBodyConverter(It.IsAny<string>())).Returns(converter.Object);

            return new SqlServiceBrokerSender(
                new SqlServiceBrokerOptions("unused", "application/json; charset=utf-16", endConversationAfterDispatch: endConversationAfterDispatch),
                Mock.Of<ILogger<SqlServiceBrokerSender>>(),
                factory.Object,
                new InMemorySqlConnectionSource());
        }

        private static OutboundBrokeredMessage Message(string initiatorService, string messageType = ServicesMessageTypes.ChatterBrokeredMessageType)
            => new OutboundBrokeredMessage(
                Guid.NewGuid().ToString(),
                new byte[] { 1, 2, 3 },
                new Dictionary<string, object>
                {
                    [SSBMessageContext.ServiceName] = initiatorService,
                    [SSBMessageContext.ServiceContractName] = ServicesMessageTypes.ChatterServiceContract,
                    [SSBMessageContext.MessageTypeName] = messageType,
                },
                ServiceBrokerProvisioning.RoundTripSet.TargetServiceName,
                Mock.Of<IBrokeredMessageBodyConverter>());

        private async Task<(long RoundTrips, Exception Failure, int DialogsLeftOpen)> DispatchInRolledBackTransactionAsync(bool endConversationAfterDispatch, string initiatorService, string messageType = ServicesMessageTypes.ChatterBrokeredMessageType)
        {
            await using var connection = new SqlConnection(_fixture.GetAppConnectionString()) { StatisticsEnabled = true };
            await connection.OpenAsync();
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
            var transactionContext = new TransactionContext("round-trip-count", TransactionMode.FullAtomicityViaInfrastructure);
            transactionContext.Container.Include(transaction);
            var openBefore = await CountTargetEndpointsAsync(connection, transaction);
            connection.ResetStatistics();

            Exception failure = null;
            try
            {
                await CreateSender(endConversationAfterDispatch).Dispatch(Message(initiatorService, messageType), transactionContext);
            }
            catch (Exception e)
            {
                failure = e;
            }

            var roundTrips = (long)connection.RetrieveStatistics()["ServerRoundtrips"];
            var openAfter = await CountTargetEndpointsAsync(connection, transaction);
            await transaction.RollbackAsync();
            return (roundTrips, failure, openAfter - openBefore);
        }

        // END CONVERSATION on a dialog that sent nothing deletes its endpoint, so a surviving endpoint shows END
        // CONVERSATION did not run.
        private static async Task<int> CountTargetEndpointsAsync(SqlConnection connection, SqlTransaction transaction)
        {
            await using var command = new SqlCommand("SELECT COUNT(*) FROM sys.conversation_endpoints WHERE far_service = @target;", connection, transaction);
            command.Parameters.AddWithValue("@target", ServiceBrokerProvisioning.RoundTripSet.TargetServiceName);
            return (int)await command.ExecuteScalarAsync();
        }

        [RequiresDockerFact]
        public async Task DispatchTakesOneRoundTripPerMessageWhenTheConversationIsEnded()
        {
            var (roundTrips, failure, _) = await DispatchInRolledBackTransactionAsync(true, ServiceBrokerProvisioning.InitiatorServiceName);

            failure.Should().BeNull();
            roundTrips.Should().Be(1, "BEGIN DIALOG, SEND and END CONVERSATION run as one batch");
        }

        [RequiresDockerFact]
        public async Task DispatchTakesOneRoundTripPerMessageWhenTheConversationIsKeptOpen()
        {
            var (roundTrips, failure, _) = await DispatchInRolledBackTransactionAsync(false, ServiceBrokerProvisioning.InitiatorServiceName);

            failure.Should().BeNull();
            roundTrips.Should().Be(1, "BEGIN DIALOG and SEND run as one batch");
        }

        [RequiresDockerFact]
        public async Task AFailedSendStopsTheBatchBeforeItEndsTheConversation()
        {
            var (_, failure, dialogsLeftOpen) = await DispatchInRolledBackTransactionAsync(true, ServiceBrokerProvisioning.InitiatorServiceName, "DEFAULT");

            failure.Should().BeOfType<SqlException>()
                .Which.Errors.Count.Should().Be(1, "only the failed SEND reports an error");
            dialogsLeftOpen.Should().Be(1, "END CONVERSATION must not run after a failed SEND");
        }
    }
}
