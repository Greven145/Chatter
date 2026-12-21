using Chatter.MessageBrokers.Reliability.Cosmos.Diagnostics;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using Xunit;

namespace Chatter.MessageBrokers.Reliability.Cosmos.Tests.UsingGuardedRelayLog
{
    /// <summary>
    /// The module's only handle on the application-supplied logging sink. Every relay type holds THIS instead of an
    /// <see cref="ILogger"/>, which is what makes an unguarded optional-sink log call unrepresentable in the relay
    /// rather than merely absent from the call sites written so far: a logging provider that throws can never escape
    /// into the control flow of a path whose purpose is to preserve or emit something load-bearing.
    /// </summary>
    public class WhenTheLoggingSinkIsBroken
    {
        private static readonly Exception _fault = new InvalidOperationException("the reported fault");

        // Each write mirrors a relay call site: one generated log method per shape the relay uses (exception only,
        // exception plus one or two arguments, and an informational record with no exception).
        private static void WriteCleanupStopFailed(GuardedRelayLog log)
            => log.Write(static (logger, fault) => logger.RelayHostCleanupStopFailed(fault), _fault);

        private static void WriteChangeFeedFaulted(GuardedRelayLog log)
            => log.Write(static (logger, leaseToken) => logger.ChangeFeedFaulted(_fault, leaseToken), "lease-7");

        private static void WriteLeaseDrainSuspended(GuardedRelayLog log)
            => log.Write(static (logger, args) => logger.LeaseDrainSuspended(_fault, args.LeaseToken, args.Count), (LeaseToken: "lease-7", Count: 3));

        private static void WriteLeaseDrainResumed(GuardedRelayLog log)
            => log.Write(static (logger, leaseToken) => logger.LeaseDrainResumed(leaseToken), "lease-7");

        /// <summary>A broken provider may not escape an exception-only log method.</summary>
        [Fact]
        public void MustSwallowASinkThrowOnAnExceptionOnlyLogMethod()
        {
            var log = new GuardedRelayLog(new ThrowingLogger());

            Action reporting = () => WriteCleanupStopFailed(log);

            reporting.Should().NotThrow("a faulty optional sink may never replace the failure the caller must observe");
        }

        /// <summary>The same guarantee on a one-argument log method.</summary>
        [Fact]
        public void MustSwallowASinkThrowOnAOneArgumentLogMethod()
        {
            var log = new GuardedRelayLog(new ThrowingLogger());

            Action reporting = () => WriteChangeFeedFaulted(log);

            reporting.Should().NotThrow("a faulty optional sink may never replace the failure the caller must observe");
        }

        /// <summary>The same guarantee on a two-argument log method.</summary>
        [Fact]
        public void MustSwallowASinkThrowOnATwoArgumentLogMethod()
        {
            var log = new GuardedRelayLog(new ThrowingLogger());

            Action reporting = () => WriteLeaseDrainSuspended(log);

            reporting.Should().NotThrow("a faulty optional sink may never replace the failure the caller must observe");
        }

        /// <summary>The same guarantee on an informational log method.</summary>
        [Fact]
        public void MustSwallowASinkThrowOnAnInformationLogMethod()
        {
            var log = new GuardedRelayLog(new ThrowingLogger());

            Action reporting = () => WriteLeaseDrainResumed(log);

            reporting.Should().NotThrow("a faulty optional sink may never break the delivery path it reports on");
        }

        /// <summary>What is logged is UNCHANGED: same level, same rendered template, same exception.</summary>
        [Fact]
        public void MustReportThroughTheStructuredTemplateAtError()
        {
            var logger = new RecordingLogger();
            var log = new GuardedRelayLog(logger);

            WriteChangeFeedFaulted(log);

            var entry = logger.Entries.Should().ContainSingle().Subject;
            entry.Level.Should().Be(LogLevel.Error);
            entry.Message.Should().Contain("lease-7");
            entry.Exception.Should().BeSameAs(_fault);
        }

        /// <summary>Both structured arguments reach the sink, and the reported exception is still the original one.</summary>
        [Fact]
        public void MustReportBothStructuredArgumentsAtError()
        {
            var logger = new RecordingLogger();
            var log = new GuardedRelayLog(logger);

            WriteLeaseDrainSuspended(log);

            var entry = logger.Entries.Should().ContainSingle().Subject;
            entry.Level.Should().Be(LogLevel.Error);
            entry.Message.Should().Contain("lease-7").And.Contain("3 consecutive");
            entry.Exception.Should().BeSameAs(_fault);
        }

        /// <summary>
        /// A resumption is not a fault of the reporting path, so it is reported at
        /// <see cref="LogLevel.Information"/> and carries no exception.
        /// </summary>
        [Fact]
        public void MustReportThroughTheStructuredTemplateAtInformation()
        {
            var logger = new RecordingLogger();
            var log = new GuardedRelayLog(logger);

            WriteLeaseDrainResumed(log);

            var entry = logger.Entries.Should().ContainSingle().Subject;
            entry.Level.Should().Be(LogLevel.Information);
            entry.Message.Should().Contain("lease-7");
            entry.Exception.Should().BeNull();
        }

        /// <summary>The sink is OPTIONAL: a host that resolved no logger gets a silent no-op, not a null dereference.</summary>
        [Fact]
        public void MustBeASilentNoOpWhenNoLoggerWasSupplied()
        {
            var log = new GuardedRelayLog(logger: null);

            Action reporting = () =>
            {
                WriteCleanupStopFailed(log);
                WriteChangeFeedFaulted(log);
                WriteLeaseDrainSuspended(log);
                WriteLeaseDrainResumed(log);
            };

            reporting.Should().NotThrow("observability may never be a prerequisite of the path it reports on");
        }

        /// <summary>An <see cref="ILogger"/> recorder that captures the rendered message of each log call.</summary>
        private sealed class RecordingLogger : ILogger
        {
            public List<(LogLevel Level, string Message, Exception Exception)> Entries { get; } = new List<(LogLevel, string, Exception)>();

            public IDisposable BeginScope<TState>(TState state) => NullScope.Instance;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
                => Entries.Add((logLevel, formatter(state, exception), exception));

            private sealed class NullScope : IDisposable
            {
                public static readonly NullScope Instance = new NullScope();

                public void Dispose()
                {
                }
            }
        }

        /// <summary>An <see cref="ILogger"/> whose sink is broken, as a misconfigured application's can be.</summary>
        private sealed class ThrowingLogger : ILogger
        {
            public IDisposable BeginScope<TState>(TState state) => throw new InvalidOperationException("the logging sink is broken");

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
                => throw new InvalidOperationException("the logging sink is broken");
        }
    }
}
