using Microsoft.Extensions.Logging;
using System;

namespace Chatter.CQRS
{
    internal static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Trace, Message = "Invoked event handler for '{MessageType}'.")]
        internal static partial void EventHandlerInvoked(this ILogger logger, string messageType);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Dispatch of event '{MessageType}' was cancelled by the caller.")]
        internal static partial void EventDispatchCancelled(this ILogger logger, Exception exception, string messageType);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error dispatching event of type '{MessageType}'.")]
        internal static partial void EventDispatchFailed(this ILogger logger, Exception exception, string messageType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "No command behavior pipeline found. Executing message handler for '{MessageType}'.")]
        internal static partial void ExecutingCommandHandlerWithoutPipeline(this ILogger logger, string messageType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Executing command behavior pipeline for '{MessageType}'.")]
        internal static partial void ExecutingCommandBehaviorPipeline(this ILogger logger, string messageType);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Dispatch of command '{MessageType}' was cancelled by the caller.")]
        internal static partial void CommandDispatchCancelled(this ILogger logger, Exception exception, string messageType);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error dispatching command of type '{MessageType}'.")]
        internal static partial void CommandDispatchFailed(this ILogger logger, Exception exception, string messageType);

        [LoggerMessage(Level = LogLevel.Debug, Message = "Dispatch of query '{QueryType}' was cancelled by the caller.")]
        internal static partial void QueryDispatchCancelled(this ILogger logger, Exception exception, string queryType);

        [LoggerMessage(Level = LogLevel.Error, Message = "Error dispatching query of type '{QueryType}'")]
        internal static partial void QueryDispatchFailed(this ILogger logger, Exception exception, string queryType);
    }
}
