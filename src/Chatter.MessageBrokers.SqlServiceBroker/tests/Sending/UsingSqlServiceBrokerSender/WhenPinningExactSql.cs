using Chatter.MessageBrokers.Sending;
using Chatter.MessageBrokers.SqlServiceBroker.Configuration;
using Chatter.MessageBrokers.SqlServiceBroker.Sending;
using Chatter.MessageBrokers.SqlServiceBroker.Tests.Receiving;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chatter.MessageBrokers.SqlServiceBroker.Tests.Sending.UsingSqlServiceBrokerSender
{
    public class WhenPinningExactSql : Testing.Core.Context
    {
        private const string Begin = "BEGIN DIALOG @conversationHandle FROM SERVICE [InitiatorSvc] TO SERVICE @targetService ON CONTRACT @contractName WITH ENCRYPTION = OFF , LIFETIME = @lifetime;";
        private const string Send = " IF @@ERROR <> 0 RETURN; SEND ON CONVERSATION @conversationHandle MESSAGE TYPE @messageType (compress(@message));";

        private static SqlCommand CreateSendBatch(bool endConversationAfterDispatch, bool cleanupOnEndConversation)
        {
            var sender = new SqlServiceBrokerSender(
                new SqlServiceBrokerOptions("unused", "application/json; charset=utf-16",
                    cleanupOnEndConversation: cleanupOnEndConversation,
                    endConversationAfterDispatch: endConversationAfterDispatch),
                Mock.Of<ILogger<SqlServiceBrokerSender>>(),
                Mock.Of<IBodyConverterFactory>(),
                new InMemorySqlConnectionSource());
            var message = new OutboundBrokeredMessage(Guid.NewGuid().ToString(), new byte[] { 1 }, new Dictionary<string, object>(), "TargetSvc", Mock.Of<IBrokeredMessageBodyConverter>());
            return sender.CreateSendBatch(new SqlConnection(), null, message, "InitiatorSvc", "TestContract", "MyType");
        }

        [Theory]
        [InlineData(false, false, Begin + Send)]
        [InlineData(false, true, Begin + Send)]
        [InlineData(true, false, Begin + Send + " IF @@ERROR <> 0 RETURN; END CONVERSATION @conversationHandle;")]
        [InlineData(true, true, Begin + Send + " IF @@ERROR <> 0 RETURN; END CONVERSATION @conversationHandle WITH CLEANUP;")]
        public void MustEmitExactSqlForEveryVariant(bool endConversationAfterDispatch, bool cleanupOnEndConversation, string expected)
            => CreateSendBatch(endConversationAfterDispatch, cleanupOnEndConversation).CommandText.Should().Be(expected);

        [Fact]
        public void MustDeclareTheConversationHandleOnceAsTheOnlyOutputParameter()
            => CreateSendBatch(true, false).Parameters.Cast<SqlParameter>()
                .Select(p => (p.ParameterName, p.Direction))
                .Should().BeEquivalentTo(new[]
                {
                    ("@contractName", System.Data.ParameterDirection.Input),
                    ("@targetService", System.Data.ParameterDirection.Input),
                    ("@conversationHandle", System.Data.ParameterDirection.Output),
                    ("@lifetime", System.Data.ParameterDirection.Input),
                    ("@message", System.Data.ParameterDirection.Input),
                    ("@messageType", System.Data.ParameterDirection.Input),
                });
    }
}
