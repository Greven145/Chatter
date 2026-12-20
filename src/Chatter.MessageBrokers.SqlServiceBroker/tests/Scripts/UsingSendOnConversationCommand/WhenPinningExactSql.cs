using Chatter.MessageBrokers.SqlServiceBroker.Scripts;
using FluentAssertions;
using System;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Chatter.MessageBrokers.SqlServiceBroker.Tests.Scripts.UsingSendOnConversationCommand
{
    public class WhenPinningExactSql : Testing.Core.Context
    {
        [Theory]
        [InlineData(false, "", "SEND ON CONVERSATION @conversationHandle (@message);")]
        [InlineData(true, "", "SEND ON CONVERSATION @conversationHandle (compress(@message));")]
        [InlineData(false, "MyType", "SEND ON CONVERSATION @conversationHandle MESSAGE TYPE @messageType (@message);")]
        [InlineData(true, "MyType", "SEND ON CONVERSATION @conversationHandle MESSAGE TYPE @messageType (compress(@message));")]
        [InlineData(false, " ", "SEND ON CONVERSATION @conversationHandle (@message);")]
        [InlineData(false, null, "SEND ON CONVERSATION @conversationHandle (@message);")]
        public void MustEmitExactSqlForEveryVariant(bool compress, string messageType, string expected)
            => new SendOnConversationCommand(new SqlConnection(), Guid.NewGuid(), new byte[] { 1 }, compress: compress, messageType: messageType)
                .Create().CommandText.Should().Be(expected);
    }
}
