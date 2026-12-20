using Chatter.MessageBrokers.SqlServiceBroker.Scripts;
using FluentAssertions;
using System;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Chatter.MessageBrokers.SqlServiceBroker.Tests.Scripts.UsingEndDialogConversationCommand
{
    public class WhenPinningExactSql : Testing.Core.Context
    {
        private const string Plain = "END CONVERSATION @conversationHandle;";
        private const string Cleanup = "END CONVERSATION @conversationHandle WITH CLEANUP;";
        private const string Error = "END CONVERSATION @conversationHandle WITH ERROR = @errorCode DESCRIPTION = @errorDescription;";

        [Theory]
        [InlineData(0, "", false, Plain)]
        [InlineData(0, "", true, Cleanup)]
        [InlineData(5, "boom", false, Error)]
        [InlineData(5, "boom", true, Error)]
        [InlineData(5, " ", true, Cleanup)]
        [InlineData(5, null, false, Plain)]
        [InlineData(0, "boom", true, Cleanup)]
        public void MustEmitExactSqlForEveryVariant(int errorCode, string errorDescription, bool enableCleanup, string expected)
            => new EndDialogConversationCommand(new SqlConnection(), Guid.NewGuid(), errorCode, errorDescription, enableCleanup)
                .Create().CommandText.Should().Be(expected);
    }
}
