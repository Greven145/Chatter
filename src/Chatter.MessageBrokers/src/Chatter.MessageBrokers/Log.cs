using Microsoft.Extensions.Logging;
using System;

namespace Chatter.MessageBrokers
{
    internal static partial class Log
    {
        // MessagingInfrastructureProvider
        [LoggerMessage(Level = LogLevel.Information, Message = "Setting default IMessagingInfrastructure to '{defaultInfrastructureType}'.")]
        internal static partial void DefaultInfrastructureSet(this ILogger logger, string defaultInfrastructureType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Added infrastructure of type '{infrastructureType}' to provider")]
        internal static partial void InfrastructureAdded(this ILogger logger, string infrastructureType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No 'infrastructureType' was provided to GetInfrastructure. Using default infrastructure ({defaultInfrastructureType}).")]
        internal static partial void DefaultInfrastructureUsed(this ILogger logger, string defaultInfrastructureType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Found infrastructure for type '{infrastructureType}'.")]
        internal static partial void InfrastructureFound(this ILogger logger, string infrastructureType);

        // BrokeredMessageReceiver
        [LoggerMessage(Level = LogLevel.Critical, Message = "Critical unhandled error occured during {executingFunction}")]
        internal static partial void ReceiverLoopFaulted(this ILogger logger, Exception exception, string executingFunction);

        [LoggerMessage(Level = LogLevel.Information, Message = "Initializing '{executingFunction}' of type '{receiverMessageType}'.")]
        internal static partial void ReceiverInitializing(this ILogger logger, string executingFunction, string receiverMessageType);

        [LoggerMessage(Level = LogLevel.Information, Message = "'{executingFunction}' of type '{receiverMessageType}' was torn down before startup could begin; abandoning startup.")]
        internal static partial void ReceiverTornDownBeforeStartup(this ILogger logger, string executingFunction, string receiverMessageType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Initializing messaging infrastructure")]
        internal static partial void InfrastructureInitializing(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to dispose the startup-owned infrastructure receiver after initialization faulted; surfacing the original initialization failure.")]
        internal static partial void StartupInfrastructureReceiverDisposalFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Successfully initialized messaging infrastructure")]
        internal static partial void InfrastructureInitialized(this ILogger logger);


        [LoggerMessage(Level = LogLevel.Information, Message = "'{executingFunction}' of type '{receiverMessageType}' was torn down during startup; surrendering the startup-owned infrastructure receiver at the recorded teardown strength and abandoning go-live without constructing the receive loop.")]
        internal static partial void ReceiverTornDownDuringStartup(this ILogger logger, string executingFunction, string receiverMessageType);

        [LoggerMessage(Level = LogLevel.Information, Message = "'{executingFunction}' has started receiving messages of type '{receiverMessageType}'.")]
        internal static partial void ReceiverStarted(this ILogger logger, string executingFunction, string receiverMessageType);

        [LoggerMessage(Level = LogLevel.Information, Message = "'{executingFunction}' for messages of type '{receiverMessageType}' is shutting down.")]
        internal static partial void ReceiverShuttingDown(this ILogger logger, string executingFunction, string receiverMessageType);

        [LoggerMessage(Level = LogLevel.Error, Message = "Infrastructure receiver disposal faulted during teardown; swallowed so teardown completes terminally and is not retried.")]
        internal static partial void InfrastructureReceiverDisposalFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Receive loop faulted during shutdown; observed and swallowed so teardown completes.")]
        internal static partial void ReceiveLoopFaultedDuringShutdown(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Infrastructure receiver StopReceiver faulted during teardown; swallowed so teardown completes terminally.")]
        internal static partial void InfrastructureReceiverStopFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error receiving brokered message")]
        internal static partial void MessageReceiveFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message received successfully")]
        internal static partial void MessageReceived(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Critical, Message = "Receiver is unable continue due to critical error")]
        internal static partial void ReceiverCriticalFailure(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message processed successfully")]
        internal static partial void MessageProcessed(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Error, Message = "Poisoned message received. Deadlettering.")]
        internal static partial void PoisonedMessageDeadlettering(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error processing brokered message")]
        internal static partial void MessageProcessingFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Critical, Message = "Unrecoverable failure settling brokered message after a processing error; message may remain unsettled")]
        internal static partial void SettlementRecoveryFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error signaling the release of a brokered message delivery")]
        internal static partial void DeliveryReleaseSignalFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Dispatch of brokered message was cancelled because the receiver is shutting down.")]
        internal static partial void DispatchCancelledByShutdown(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error dispatching brokered message to handler(s)")]
        internal static partial void DispatchFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "{FailureDescription}")]
        internal static partial void SettlementFaulted(this ILogger logger, Exception exception, string failureDescription);

        [LoggerMessage(Level = LogLevel.Error, Message = "{FailureDescription}: {SettlementReason}")]
        internal static partial void SettlementReportedFailed(this ILogger logger, string failureDescription, string settlementReason);

        [LoggerMessage(Level = LogLevel.Error, Message = "Synchronous receiver teardown faulted; swallowed so Dispose does not throw and the receiver still completes terminally.")]
        internal static partial void SynchronousTeardownFailed(this ILogger logger, Exception exception);

        // Circuit breaker
        [LoggerMessage(Level = LogLevel.Information, Message = "Circuit Breaker admitted a HALF-OPEN trial.")]
        internal static partial void HalfOpenTrialAdmitted(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Circuit break not configured for exception type '{ExceptionType}'. Skipping.")]
        internal static partial void CircuitBreakNotConfigured(this ILogger logger, string exceptionType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Reporting a success against the issued admission")]
        internal static partial void AdmissionSuccessReported(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Reporting a failure against the issued admission")]
        internal static partial void AdmissionFailureReported(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Critical, Message = "Circuit breaker has been OPEN for {OpenDuration} seconds")]
        internal static partial void CircuitOpenTooLong(this ILogger logger, TimeSpan openDuration);

        [LoggerMessage(Level = LogLevel.Information, Message = "Circuit Breaker is now in the HALF-OPEN state.")]
        internal static partial void CircuitHalfOpened(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Success discarded: the half-open episode it was admitted to has ended")]
        internal static partial void StaleSuccessDiscarded(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Information, Message = "Circuit Breaker is now in the CLOSED state.")]
        internal static partial void CircuitClosed(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Incrementing success counter")]
        internal static partial void SuccessCounterIncrementing(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Failure discarded: the episode it was admitted to has ended")]
        internal static partial void StaleFailureDiscarded(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Information, Message = "Circuit Breaker is now in the OPEN state.")]
        internal static partial void CircuitOpened(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Incrementing failure counter")]
        internal static partial void FailureCounterIncrementing(this ILogger logger);

        // Recovery
        [LoggerMessage(Level = LogLevel.Debug, Message = "Dispatching 'CriticalFailureEvent'.")]
        internal static partial void CriticalFailureEventDispatching(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Dispatched 'CriticalFailureEvent'.")]
        internal static partial void CriticalFailureEventDispatched(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Debug, Message = "CriticalFailureEvent not dispatched. No IMessageDispatcher registered.")]
        internal static partial void CriticalFailureEventNotDispatched(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Retry aborted. Exception type '{ExceptionType}' not configured for retry.")]
        internal static partial void RetryAborted(this ILogger logger, Exception exception, string exceptionType);

        [LoggerMessage(Level = LogLevel.Information, Message = "Action was unsuccessful after max ({Attempts}) retries.")]
        internal static partial void RetriesExhausted(this ILogger logger, int attempts);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Retry attempt {Attempt} of {MaxRetryAttempts}")]
        internal static partial void RetryAttempt(this ILogger logger, Exception exception, int attempt, int maxRetryAttempts);

        // In-memory outbox and inbox
        [LoggerMessage(Level = LogLevel.Trace, Message = "Outbox message created for message with id: '{MessageId}'")]
        internal static partial void OutboxMessageCreated(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Error, Message = "Unable to add brokered message with id: '{MessageId}' to the in memory outbox.")]
        internal static partial void OutboxMessageAddFailed(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Outbox message with id: '{MessageId}' added to the in memory outbox.")]
        internal static partial void OutboxMessageAdded(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Brokered message of type '{MessageType}' with id: '{MessageId}' was already received.")]
        internal static partial void InboxMessageAlreadyReceived(this ILogger logger, string messageType, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Brokered message of type '{MessageType}' with id: '{MessageId}' was successfully received and added to inbox.")]
        internal static partial void InboxMessageReceived(this ILogger logger, string messageType, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Expired {Expired} received message id(s) from the in memory inbox.")]
        internal static partial void InboxEntriesExpired(this ILogger logger, int expired);

        [LoggerMessage(Level = LogLevel.Trace, Message = "The in memory inbox holds {Count} received message id(s), above its cap of {MaxEntries}, because every entry is still in flight.")]
        internal static partial void InboxOverCapInFlight(this ILogger logger, int count, int maxEntries);

        [LoggerMessage(Message = "The in memory inbox reached its cap of {MaxEntries} received message id(s) and evicted {Evicted} unexpired one(s). "
            + "Its configured deduplication window ({DeduplicationWindowInMinutes} minutes) is no longer being honoured under this load, so a "
            + "redelivery inside that window can be handled again. Raise " + nameof(Reliability.Configuration.ReliabilityOptions.InMemoryInboxMaxEntries) + " or shorten "
            + nameof(Reliability.Configuration.ReliabilityOptions.InMemoryInboxDeduplicationWindowInMinutes) + ".")]
        internal static partial void InboxCapEvicted(this ILogger logger, LogLevel level, int maxEntries, int evicted, long deduplicationWindowInMinutes);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Entering InboxBehavior")]
        internal static partial void InboxBehaviorEntering(this ILogger logger);

        // Outbox processing
        [LoggerMessage(Level = LogLevel.Information, Message = "BrokeredMessageOutboxProcessor is starting.")]
        internal static partial void OutboxProcessorStarting(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Debug, Message = " BrokeredMessageOutboxProcessor background task is stopping.")]
        internal static partial void OutboxProcessorStopRequested(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "BrokeredMessageOutboxProcessor is now processing messages...")]
        internal static partial void OutboxProcessorProcessing(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Information, Message = "BrokeredMessageOutboxProcessor background task is stopping.")]
        internal static partial void OutboxProcessorStopping(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Information, Message = "Outbox drain has run long enough at {Count} messages and is ending; the rest is taken on the next poll.")]
        internal static partial void OutboxDrainEnded(this ILogger logger, int count);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No messages available for processing in outbox.")]
        internal static partial void OutboxEmpty(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "{Count} messages available for processing in outbox.")]
        internal static partial void OutboxMessagesAvailable(this ILogger logger, int count);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error sending outbox messages")]
        internal static partial void OutboxSendFailed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Processing outbox messages via OutboxProcessingBehavior.")]
        internal static partial void OutboxProcessingBehaviorProcessing(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Retrieved transaction id '{TransactionId}' from TransactionContext.")]
        internal static partial void TransactionIdRetrieved(this ILogger logger, Guid transactionId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No TransactionContext found. Unable to process outbox messages.")]
        internal static partial void NoTransactionContext(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Outbox message did not contain content type. Retrieved from message context.")]
        internal static partial void OutboxContentTypeFromContext(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message '{MessageId}' carries a '{InfrastructureTypeKey}' that is not a string. Dispatching it via the default messaging infrastructure.")]
        internal static partial void OutboxInfrastructureTypeUnreadable(this ILogger logger, string messageId, string infrastructureTypeKey);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No content type set in outbox message or message context. Unable to dispatch message.")]
        internal static partial void OutboxContentTypeMissing(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Processing message '{MessageId}' from outbox.")]
        internal static partial void OutboxMessageProcessing(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message '{MessageId}' dispatched to messaging infrastructure from outbox.")]
        internal static partial void OutboxMessageDispatched(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Processing of outbox message with id '{OutboxMessageId}' was cancelled.")]
        internal static partial void OutboxMessageProcessingCancelled(this ILogger logger, int outboxMessageId);

        [LoggerMessage(Level = LogLevel.Error, Message = "Unable to process outbox message with id '{OutboxMessageId}'")]
        internal static partial void OutboxMessageProcessingFailed(this ILogger logger, Exception exception, int outboxMessageId);

        [LoggerMessage(Level = LogLevel.Error, Message = "Unable to record outbox message with id '{OutboxMessageId}' processed after it was dispatched")]
        internal static partial void OutboxMessageProcessedRecordFailed(this ILogger logger, Exception exception, int outboxMessageId);

        [LoggerMessage(Level = LogLevel.Error, Message = "Unable to record a failed dispatch attempt for outbox message with id '{OutboxMessageId}'")]
        internal static partial void OutboxDispatchFailureRecordFailed(this ILogger logger, Exception exception, int outboxMessageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Processing '{Count}' messages for batch '{BatchId}'.")]
        internal static partial void OutboxBatchProcessing(this ILogger logger, int count, Guid batchId);

        // Routing slips
        [LoggerMessage(Level = LogLevel.Warning, Message = "A malformed routing slip was found on message '{MessageId}'. The message will not be routed to its next destination.")]
        internal static partial void MalformedRoutingSlip(this ILogger logger, Exception exception, string messageId);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Entering RoutingSlipBehavior.")]
        internal static partial void RoutingSlipBehaviorEntering(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No brokered message context found. Continuing pipeline execution.")]
        internal static partial void NoBrokeredMessageContext(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No routing slip found. Continuing pipeline execution.")]
        internal static partial void NoRoutingSlip(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No routes left in routing slip. Continuing pipeline execution.")]
        internal static partial void RoutingSlipExhausted(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Continuing pipeline execution.")]
        internal static partial void PipelineContinuing(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Sending message to '{DestinationPath}'")]
        internal static partial void RoutingSlipSending(this ILogger logger, string destinationPath);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Sent message to next routing slip destination")]
        internal static partial void RoutingSlipSent(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Error routing message '{MessageType}' to next routing slip destination ({DestinationPath})")]
        internal static partial void RoutingSlipSendFailed(this ILogger logger, Exception exception, string messageType, string destinationPath);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Finishing RoutingSlipBehavior.")]
        internal static partial void RoutingSlipBehaviorFinishing(this ILogger logger);

        // BrokeredMessageDispatcher
        [LoggerMessage(Level = LogLevel.Warning, Message = "The message context carries a '{InfrastructureTypeKey}' of kind '{ValueType}' rather than a string. Dispatching via the default messaging infrastructure.")]
        internal static partial void InfrastructureTypeUnreadable(this ILogger logger, string infrastructureTypeKey, Type valueType);
    }
}
