using Microsoft.Extensions.Logging;

namespace Chatter.MessageBrokers.RabbitMQ
{
    internal static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Trace, Message = "No {receivedMessage} contained in context; nothing to acknowledge.")]
        internal static partial void NothingToAcknowledge(this ILogger logger, string receivedMessage);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No {receivedMessage} contained in context; nothing to negatively acknowledge.")]
        internal static partial void NothingToNegativelyAcknowledge(this ILogger logger, string receivedMessage);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No {receivedMessage} contained in context; nothing to deadletter.")]
        internal static partial void NothingToDeadletter(this ILogger logger, string receivedMessage);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Skipping settlement of delivery tag {deliveryTag}: carried epoch {carriedEpoch} no longer matches current channel epoch {currentEpoch}; broker will redeliver.")]
        internal static partial void SettlementSkippedForStaleChannelEpoch(this ILogger logger, ulong deliveryTag, long carriedEpoch, long currentEpoch);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Publishing brokered message to exchange '{exchange}' with routing key '{routingKey}'.")]
        internal static partial void PublishingBrokeredMessage(this ILogger logger, string exchange, string routingKey);
    }
}
