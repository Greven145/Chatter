using Chatter.MessageBrokers.Reliability.Cosmos.Diagnostics;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using System;
using Xunit;

namespace Chatter.MessageBrokers.Reliability.Cosmos.Tests.UsingGuardedRelayLog
{
    public class WhenWritingThroughAGeneratedLogMethod
    {
        [Fact]
        public void MustSwallowASinkThrow()
        {
            var log = new GuardedRelayLog(new ThrowingLogger());

            Action reporting = () => log.Write(static (logger, leaseToken) => logger.LogError("the change feed faulted on lease {LeaseToken}", leaseToken), "lease-7");

            reporting.Should().NotThrow("a faulty optional sink may never replace the failure the caller must observe");
        }

        [Fact]
        public void MustNotInvokeTheWriterWhenNoLoggerWasSupplied()
        {
            var log = new GuardedRelayLog(logger: null);
            var invoked = false;

            log.Write((_, _) => invoked = true, 0);

            invoked.Should().BeFalse();
        }

        private sealed class ThrowingLogger : ILogger
        {
            public IDisposable BeginScope<TState>(TState state) => throw new InvalidOperationException("the logging sink is broken");

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
                => throw new InvalidOperationException("the logging sink is broken");
        }
    }
}
