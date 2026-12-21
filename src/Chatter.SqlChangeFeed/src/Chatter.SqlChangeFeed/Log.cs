using Microsoft.Extensions.Logging;

namespace Chatter.SqlChangeFeed
{
    internal static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Trace, Message = "No inserted or deleted records contained in {CommandType}")]
        internal static partial void NoChangesInCommand(this ILogger logger, string commandType);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Processing {TotalNumChanges} changes from Change Feed")]
        internal static partial void ProcessingChanges(this ILogger logger, int totalNumChanges);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Processed UPDATE from change feed")]
        internal static partial void ProcessedUpdate(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Processed INSERT from change feed")]
        internal static partial void ProcessedInsert(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Processed DELETE from change feed")]
        internal static partial void ProcessedDelete(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Warning, Message = "No changes to process in Change Feed")]
        internal static partial void NoChangesInChangeFeedItem(this ILogger logger);

        [LoggerMessage(Level = LogLevel.Trace, Message = "Finished processing {TotalNumChanges} changes. {NumInserts} inserts, {NumUpdates} updates, {NumDeletes} deletes.")]
        internal static partial void FinishedProcessingChanges(this ILogger logger, int totalNumChanges, int numInserts, int numUpdates, int numDeletes);
    }
}
