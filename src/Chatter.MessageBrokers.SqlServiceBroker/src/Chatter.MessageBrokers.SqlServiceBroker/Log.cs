using Microsoft.Extensions.Logging;
using System;

namespace Chatter.MessageBrokers.SqlServiceBroker
{
    internal static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Warning, Message = "Failure to receive message from Sql Service Broker due to transient error")]
        internal static partial void TransientReceiveFailure(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error receiving sql service broker message from queue '{MessageReceiverPath}'")]
        internal static partial void ReceiveFailure(this ILogger logger, Exception exception, string messageReceiverPath);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Error creating body converter for content type '{MessageBodyType}'. Defaulting to JsonUnicodeBodyConverter.")]
        internal static partial void BodyConverterCreationFailed(this ILogger logger, Exception exception, string messageBodyType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No ReceivedMessage contained in context.")]
        internal static partial void NoReceivedMessageInContext(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Unable end dialog conversation during message acknowledgment. msg is null.")]
        internal static partial void AcknowledgmentWithoutReceivedMessage(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message acknowledgment complete")]
        internal static partial void MessageAcknowledged(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message negative acknowledgment complete")]
        internal static partial void MessageNegativelyAcknowledged(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message deadlettered.")]
        internal static partial void MessageDeadlettered(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Information, Message = "Sending sql service broker message(s)")]
        internal static partial void SendingMessages(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Sql connection opened.")]
        internal static partial void SqlConnectionOpened(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Sending brokered message to '{Destination}'")]
        internal static partial void SendingBrokeredMessage(this ILogger logger, string destination);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Dialog conversation has begun.")]
        internal static partial void ConversationBegun(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Conversation Handle: '{ConversationHandle}', Initiator Service: '{InitiatorService}', Service Contract Name: '{ServiceContractName}'")]
        internal static partial void ConversationDetails(this ILogger logger, Guid conversationHandle, string initiatorService, string serviceContractName);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Message sent on conversation.")]
        internal static partial void MessageSentOnConversation(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Conversation Handle: '{ConversationHandle}', Message Type Name: '{MessageTypeName}'")]
        internal static partial void SentMessageDetails(this ILogger logger, Guid conversationHandle, string messageTypeName);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Conversation ended with handle '{ConversationHandle}'.")]
        internal static partial void ConversationEnded(this ILogger logger, Guid conversationHandle);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Sending sql transaction committed")]
        internal static partial void SendTransactionCommitted(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error sending sql service broker message")]
        internal static partial void SendFailure(this ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Rolled back message sending transaction")]
        internal static partial void SendTransactionRolledBack(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Sending sql connection and sql transaction disposed.")]
        internal static partial void SendResourcesDisposed(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Information, Message = "Sending sql service broker message complete.")]
        internal static partial void SendingMessagesComplete(this ILogger logger);
    }
}
