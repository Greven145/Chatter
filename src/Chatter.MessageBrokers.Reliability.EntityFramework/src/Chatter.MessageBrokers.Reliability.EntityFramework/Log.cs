using Microsoft.Extensions.Logging;
using System;

namespace Chatter.MessageBrokers.Reliability.EntityFramework
{
    internal static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Trace, Message = "Outbox message created. MessageId: '{MessageId}', BatchId: {BatchId}")]
        internal static partial void OutboxMessageCreated(this ILogger logger, string messageId, Guid batchId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Outbox message added to outbox. MessageId: '{MessageId}', BatchId: {BatchId}")]
        internal static partial void OutboxMessageAdded(this ILogger logger, string messageId, Guid batchId);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Conflicted outbox message row was deleted from the outbox, nothing to resync")]
        internal static partial void ConflictedOutboxMessageDeleted(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message with id '{MessageId}' was already processed at '{ProcessedTime}'")]
        internal static partial void ConflictedOutboxMessageAlreadyProcessed(this ILogger logger, Exception exception, string messageId, string processedTime);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to resync a conflicted outbox message after a concurrency conflict; reporting the concurrency conflict instead")]
        internal static partial void ConflictedOutboxMessageResyncFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Unit of work completed successfully.")]
        internal static partial void UnitOfWorkCompleted(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error occurred during unit of work")]
        internal static partial void UnitOfWorkFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to {CleanUpDescription} the unit of work's transaction {CleanUpCircumstance}.")]
        internal static partial void UnitOfWorkCleanUpFailed(this ILogger logger, Exception exception, string cleanUpDescription, string cleanUpCircumstance);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Change(s) saved for context '{Context}'.")]
        internal static partial void ChangesSaved(this ILogger logger, string context);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Transaction id '{TransactionId}' was begun by the caller. Leaving it open for its owner to commit.")]
        internal static partial void CommitLeftToCaller(this ILogger logger, Guid transactionId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Committing transaction id '{TransactionId}'.")]
        internal static partial void CommittingTransaction(this ILogger logger, Guid transactionId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Transaction committed for context '{Context}'.")]
        internal static partial void TransactionCommitted(this ILogger logger, string context);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Cannot create new transaction as the unit of work is already part of transaction id '{TransactionId}'.")]
        internal static partial void JoinedAmbientTransaction(this ILogger logger, Guid transactionId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Transaction created for context '{Context}' with transaction id '{TransactionId}'")]
        internal static partial void TransactionCreated(this ILogger logger, string context, Guid transactionId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Transaction id '{TransactionId}' was begun by the caller. Leaving it to its owner to roll back.")]
        internal static partial void RollbackLeftToCaller(this ILogger logger, Guid transactionId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Rolling back transaction id '{TransactionId}'.")]
        internal static partial void RollingBackTransaction(this ILogger logger, Guid transactionId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Transaction rolled back for context '{Context}'.")]
        internal static partial void TransactionRolledBack(this ILogger logger, string context);

        [LoggerMessage(Level = LogLevel.Information, Message = "Reliability retention is disabled for {Context}; no inbox or outbox rows will be purged.")]
        internal static partial void RetentionDisabled(this ILogger logger, string context);

        [LoggerMessage(Level = LogLevel.Information, Message = "Reliability retention purge is starting for {Context}.")]
        internal static partial void RetentionPurgeStarting(this ILogger logger, string context);

        [LoggerMessage(Level = LogLevel.Error, Message = "Reliability retention purge failed for {Context}; the next pass will retry.")]
        internal static partial void RetentionPurgeFailed(this ILogger logger, Exception exception, string context);

        [LoggerMessage(Level = LogLevel.Information, Message = "Reliability retention purge is stopping for {Context}.")]
        internal static partial void RetentionPurgeStopping(this ILogger logger, string context);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Purged {PurgedMarkers} inbox markers received before '{InboxCutoffUtc:O}'.")]
        internal static partial void InboxMarkersPurged(this ILogger logger, int purgedMarkers, DateTime inboxCutoffUtc);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Purged {PurgedMessages} outbox messages processed before '{OutboxCutoffUtc:O}'.")]
        internal static partial void OutboxMessagesPurged(this ILogger logger, int purgedMessages, DateTime outboxCutoffUtc);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Unable to receve message using inbox because message id is null or whitespace. Executing handler.")]
        internal static partial void InboxSkippedForMissingMessageId(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Checking inbox for brokered message with message id '{MessageId}'.")]
        internal static partial void CheckingInbox(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Information, Message = "Message with id '{MessageId}' found in inbox. Message will not be handled.")]
        internal static partial void MessageFoundInInbox(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Information, Message = "Message with id '{MessageId}' was found in the inbox but was received before the deduplication window of '{InboxDeduplicationWindow}'. Message will be handled again.")]
        internal static partial void MessageFoundInInboxOutsideDeduplicationWindow(this ILogger logger, string messageId, string inboxDeduplicationWindow);

        [LoggerMessage(Level = LogLevel.Information, Message = "Message with id '{MessageId}' was found in the inbox as a claim no handler completed. Message will be handled again.")]
        internal static partial void UncompletedInboxClaimFound(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Executing message handler from inbox")]
        internal static partial void ExecutingInboxHandler(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Message handler executed successfully from inbox")]
        internal static partial void InboxHandlerExecuted(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Stamping the inbox claim on message id '{MessageId}' as handled at '{ReceivedByInboxAtUtc}'.")]
        internal static partial void StampingInboxClaim(this ILogger logger, string messageId, string receivedByInboxAtUtc);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Claiming message id '{MessageId}' in the inbox with no date received.")]
        internal static partial void ClaimingInboxMessageId(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Reclaiming message id '{MessageId}' in the inbox with no date received.")]
        internal static partial void ReclaimingInboxMessageId(this ILogger logger, string messageId);
    }
}
