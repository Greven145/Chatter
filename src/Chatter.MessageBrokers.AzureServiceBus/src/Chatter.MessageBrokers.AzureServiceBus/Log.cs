using Chatter.MessageBrokers.AzureServiceBus.Receiving;
using Microsoft.Extensions.Logging;
using System;

namespace Chatter.MessageBrokers.AzureServiceBus
{
    internal static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Trace, Message = "SdkServiceBusReceiver created for '{MessageReceiverPath}' on endpoint '{FullyQualifiedNamespace}'")]
        internal static partial void SdkReceiverCreated(this ILogger logger, string messageReceiverPath, string fullyQualifiedNamespace);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Failure to receive message from Azure Service Bus due to transient error")]
        internal static partial void TransientReceiveFailure(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Service Bus receiver connection was closed.")]
        internal static partial void ReceiverConnectionClosed(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Critical, Message = "Azure Service Bus rejected the receiver because cross-entity transactions cannot span multiple top-level entities")]
        internal static partial void CrossEntityTransactionRejected(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Failure to receive message from Azure Serivce Bus")]
        internal static partial void ReceiveFailure(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message '{MessageId}' completed")]
        internal static partial void MessageCompleted(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message '{MessageId}' sucessfully abandoned")]
        internal static partial void MessageAbandoned(this ILogger logger, string messageId);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message '{MessageId}' sucessfully deadlettered")]
        internal static partial void MessageDeadlettered(this ILogger logger, string messageId);

        // The message is passed whole because the call it replaces logged it with no arguments, so it was never parsed as a template.
        [LoggerMessage(Level = LogLevel.Warning, Message = "{Message}")]
        internal static partial void ReceiverCloseFailed(this ILogger logger, Exception exception, string message);

        // The message is passed whole because the call it replaces logged it with no arguments, so it was never parsed as a template.
        [LoggerMessage(Message = "{Message}")]
        internal static partial void LockRenewalReport(this ILogger logger, LogLevel level, Exception exception, string message);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No Azure Service Bus session available for '{EntityPath}'; re-polling")]
        internal static partial void NoSessionAvailable(this ILogger logger, ServiceBusSessionEntityPath entityPath);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Azure Service Bus session lock lost for '{EntityPath}'; releasing session and re-polling")]
        internal static partial void SessionLockLost(this ILogger logger, Exception exception, ServiceBusSessionEntityPath entityPath);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Error creating body converter for content type '{ContentType}'. Defaulting to JsonBodyConverter.")]
        internal static partial void BodyConverterCreationFailed(this ILogger logger, Exception exception, string contentType);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Azure Service Bus session '{SessionId}' on '{ReceiverPath}' has held its slot for {HeldFor} but its session lock expired at {LockedUntil:O}; the slot stays occupied until the worker releases the delivery")]
        internal static partial void StaleSessionHold(this ILogger logger, string sessionId, string receiverPath, TimeSpan heldFor, DateTimeOffset lockedUntil);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Azure Service Bus session child receiver for '{ReceiverPath}' was disposed; it has been closed and replaced")]
        internal static partial void SessionChildReceiverReplaced(this ILogger logger, Exception exception, string receiverPath);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Failure closing a session child receiver for '{ReceiverPath}'")]
        internal static partial void SessionChildReceiverCloseFailed(this ILogger logger, Exception exception, string receiverPath);

        [LoggerMessage(Level = LogLevel.Trace, Message = "A session child receive for '{ReceiverPath}' faulted while the multiplexer was closing")]
        internal static partial void SessionChildReceiveFaultedOnClose(this ILogger logger, Exception exception, string receiverPath);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Renewed Azure Service Bus lock for {Description}")]
        internal static partial void LockRenewed(this ILogger logger, string description);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Azure Service Bus lock lost during renewal for {Description}; stopping renewal")]
        internal static partial void LockLostDuringRenewal(this ILogger logger, Exception exception, string description);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Azure Service Bus receiver disposed during renewal for {Description}; stopping renewal")]
        internal static partial void ReceiverDisposedDuringRenewal(this ILogger logger, Exception exception, string description);
    }
}
