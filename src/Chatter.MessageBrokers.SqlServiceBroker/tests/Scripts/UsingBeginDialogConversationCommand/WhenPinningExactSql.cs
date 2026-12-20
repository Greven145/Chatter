using Chatter.MessageBrokers.SqlServiceBroker.Scripts;
using FluentAssertions;
using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Chatter.MessageBrokers.SqlServiceBroker.Tests.Scripts.UsingBeginDialogConversationCommand
{
    public class WhenPinningExactSql : Testing.Core.Context
    {
        public static IEnumerable<object[]> EveryVariant()
        {
            foreach (var initiator in new[] { "", "MyInitiator", "//company.com/service" })
            foreach (var contract in new[] { "", "MyContract" })
            foreach (var encryption in new[] { false, true })
            foreach (var related in new[] { "none", "conversation", "group", "both" })
            foreach (var lifetime in new[] { 0, 60 })
            {
                var from = initiator == "" ? "[TargetSvc]" : "[" + initiator + "]";
                var expected = "BEGIN DIALOG @conversationHandle FROM SERVICE " + from + " TO SERVICE @targetService"
                    + (contract == "" ? "" : " ON CONTRACT @contractName")
                    + (encryption ? " WITH ENCRYPTION = ON" : " WITH ENCRYPTION = OFF")
                    + related switch
                    {
                        "conversation" or "both" => " , RELATED_CONVERSATION = @conversationId",
                        "group" => " , RELATED_CONVERSATION_GROUP = @conversationGroupId",
                        _ => "",
                    }
                    + (lifetime > 0 ? " , LIFETIME = @lifetime" : "")
                    + ";";
                yield return new object[] { initiator, contract, encryption, related, lifetime, expected };
            }
        }

        [Theory]
        [MemberData(nameof(EveryVariant))]
        public void MustEmitExactSqlForEveryVariant(string initiator, string contract, bool encryption, string related, int lifetime, string expected)
            => new BeginDialogConversationCommand(
                    new SqlConnection(),
                    "TargetSvc",
                    initiator,
                    contract,
                    lifetime,
                    encryption,
                    related is "group" or "both" ? Guid.NewGuid() : default,
                    related is "conversation" or "both" ? Guid.NewGuid() : default)
                .Create().CommandText.Should().Be(expected);

        [Fact]
        public void MustEmitExactSqlWithNegativeLifetimeAsNoLifetime()
            => new BeginDialogConversationCommand(new SqlConnection(), "TargetSvc", lifetime: -1)
                .Create().CommandText.Should().Be("BEGIN DIALOG @conversationHandle FROM SERVICE [TargetSvc] TO SERVICE @targetService WITH ENCRYPTION = OFF;");
    }
}
