using Microsoft.Extensions.Logging;
using System;

namespace Chatter.MessageBrokers.Reliability.Cosmos
{
    internal static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Error, Message = "The Cosmos Outbox Relay suspended draining lease {LeaseToken} after {ConfirmationFailureCount} consecutive confirmation failures. Its messages published but could not be marked delivered, so every redrain republished them; draining resumes once a confirmation succeeds.")]
        internal static partial void LeaseDrainSuspended(this ILogger logger, Exception exception, string leaseToken, int confirmationFailureCount);

        [LoggerMessage(Level = LogLevel.Information, Message = "The Cosmos Outbox Relay resumed draining lease {LeaseToken}: a confirmation succeeded, so its documents are being marked delivered again.")]
        internal static partial void LeaseDrainResumed(this ILogger logger, string leaseToken);

        [LoggerMessage(Level = LogLevel.Error, Message = "The Cosmos Outbox Relay change feed faulted on lease {LeaseToken}; that lease does not advance until the fault clears, so every later pending Outbox Document in its partition range stays undrained.")]
        internal static partial void ChangeFeedFaulted(this ILogger logger, Exception exception, string leaseToken);

        [LoggerMessage(Level = LogLevel.Error, Message = "The Cosmos Outbox Relay host could not stop a change-feed processor while cleaning up after a failed start; the cleanup failure is swallowed so the start failure stays the one the host reports.")]
        internal static partial void RelayHostCleanupStopFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "The Standalone Cosmos Outbox Relay host could not stop its change-feed processor while cleaning up after a failed start; the cleanup failure is swallowed so the start failure stays the one the host reports.")]
        internal static partial void StandaloneRelayHostCleanupStopFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "The Cosmos Outbox Relay marked an Outbox Document undeliverable and stopped republishing it. {Violation}")]
        internal static partial void OutboxDocumentUndeliverable(this ILogger logger, Exception exception, string violation);
    }
}
