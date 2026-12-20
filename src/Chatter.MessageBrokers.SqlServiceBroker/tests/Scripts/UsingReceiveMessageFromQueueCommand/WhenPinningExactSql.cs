using Chatter.MessageBrokers.SqlServiceBroker.Scripts;
using FluentAssertions;
using System;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Chatter.MessageBrokers.SqlServiceBroker.Tests.Scripts.UsingReceiveMessageFromQueueCommand
{
    public class WhenPinningExactSql : Testing.Core.Context
    {
        private const string Head =
            "WAITFOR (RECEIVE TOP(1) " +
            "conversation_group_id, conversation_handle, " +
            "message_sequence_number, service_name, service_contract_name, " +
            "message_type_name, " +
            "CASE WHEN SUBSTRING(message_body, 1, 2) = 0x1F8B " +
            "THEN CAST(decompress(message_body) AS VARBINARY(MAX)) " +
            "ELSE message_body END as message_body " +
            "FROM ";

        [Theory]
        [InlineData("dbo.MyQueue", false, false, Head + "[dbo].[MyQueue])")]
        [InlineData("dbo.MyQueue", true, false, Head + "[dbo].[MyQueue] WHERE conversation_handle = @conversationHandle)")]
        [InlineData("dbo.MyQueue", false, true, Head + "[dbo].[MyQueue]), TIMEOUT @timeoutInMilliseconds")]
        [InlineData("dbo.MyQueue", true, true, Head + "[dbo].[MyQueue] WHERE conversation_handle = @conversationHandle), TIMEOUT @timeoutInMilliseconds")]
        [InlineData("OtherQueue", false, false, Head + "[OtherQueue])")]
        [InlineData("OtherQueue", true, true, Head + "[OtherQueue] WHERE conversation_handle = @conversationHandle), TIMEOUT @timeoutInMilliseconds")]
        public void MustEmitExactSqlForEveryVariant(string queueName, bool withHandle, bool withTimeout, string expected)
            => new ReceiveMessageFromQueueCommand(
                    new SqlConnection(),
                    queueName,
                    withTimeout ? 5 : -1,
                    withHandle ? Guid.NewGuid() : default)
                .Create().CommandText.Should().Be(expected);

        [Fact]
        public void MustEmitEachQueueOwnSqlWhenQueuesAlternate()
        {
            Create("AltQueueA").Should().Be(Head + "[AltQueueA])");
            Create("AltQueueB").Should().Be(Head + "[AltQueueB])");
            Create("AltQueueA").Should().Be(Head + "[AltQueueA])");

            static string Create(string queueName)
                => new ReceiveMessageFromQueueCommand(new SqlConnection(), queueName).Create().CommandText;
        }

        [Fact]
        public void MustThrowOnEveryCreateForQueueNameWithEmptyPart()
        {
            var command = new ReceiveMessageFromQueueCommand(new SqlConnection(), "dbo.");
            command.Invoking(c => c.Create()).Should().Throw<ArgumentException>();
            command.Invoking(c => c.Create()).Should().Throw<ArgumentException>();
        }
    }
}
