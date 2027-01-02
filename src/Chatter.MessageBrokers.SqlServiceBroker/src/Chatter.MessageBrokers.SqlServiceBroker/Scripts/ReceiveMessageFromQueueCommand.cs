using Chatter.MessageBrokers.SqlServiceBroker.Receiving;
using System;
using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.SqlServiceBroker.Scripts
{
    public class ReceiveMessageFromQueueCommand
    {
        private readonly SqlConnection _connection;
        private readonly SqlTransaction _transaction = null;
        private readonly string _queueName;
        private readonly Guid _conversationHandle;
        private readonly int _timeout;

        public ReceiveMessageFromQueueCommand(SqlConnection connection,
                                       string queueName,
                                       int timeout = -1,
                                       Guid conversationHandle = default,
                                       SqlTransaction transaction = null)
        {
            _connection = connection;
            _queueName = queueName;
            _conversationHandle = conversationHandle;
            _timeout = timeout;
            _transaction = transaction;
        }

        public async Task<ReceivedMessage> ExecuteAsync(CancellationToken cancellationToken = default)
        {
            using var receiveCommand = Create();
            // SequentialAccess: every column is read once, in ordinal order; IsDBNull(0) before GetGuid(0) is allowed.
            await using var reader = await receiveCommand.ExecuteReaderAsync(CommandBehavior.SingleRow | CommandBehavior.SequentialAccess, cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false) || reader.IsDBNull(0))
            {
                return null;
            }

            return new ReceivedMessage(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetInt64(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                await reader.IsDBNullAsync(6, cancellationToken).ConfigureAwait(false)
                    ? null
                    // INVARIANT: call through DbDataReader; do not let IDE0004 remove the cast. Under runtime async,
                    // net11 Native AOT fails fast on this generic virtual call when bound to the SqlDataReader override
                    // (https://github.com/dotnet/runtime/issues/140186).
                    // Oracle: CI aot-samples runs the SqlServer and EntityFramework AOT samples; removing the cast makes
                    // the net11 runs exit 134.
                    : await ((DbDataReader)reader).GetFieldValueAsync<byte[]>(6, cancellationToken).ConfigureAwait(false)
            );
        }

        public SqlCommand Create()
        {
            var receiveCommand = _connection.CreateCommand();
            receiveCommand.Transaction = _transaction;
            receiveCommand.Connection = _connection;
            receiveCommand.CommandType = CommandType.Text;
            receiveCommand.CommandTimeout = 0;

            var hasHandle = _conversationHandle != default;
            if (hasHandle)
            {
                receiveCommand.Parameters.Add(new SqlParameter("@conversationHandle", _conversationHandle));
            }

            // INVARIANT: WAITFOR ... TIMEOUT value is in milliseconds; -1 (or <= 0) means wait forever.
            var hasTimeout = _timeout > 0;
            if (hasTimeout)
            {
                receiveCommand.Parameters.Add(new SqlParameter("@timeoutInMilliseconds", _timeout));
            }

            receiveCommand.CommandText = QueryCache.GetOrAdd((_queueName, hasHandle, hasTimeout), BuildQuery);

            return receiveCommand;
        }

        // ponytail: unbounded, keyed by configured queue name (a handful per host); bound it if queue names become per-message.
        private static readonly ConcurrentDictionary<(string QueueName, bool HasHandle, bool HasTimeout), string> QueryCache = new();

        private static string BuildQuery((string QueueName, bool HasHandle, bool HasTimeout) key)
            => "WAITFOR (RECEIVE TOP(1) " +
               "conversation_group_id, conversation_handle, " +
               "message_sequence_number, service_name, service_contract_name, " +
               "message_type_name, " +
               "CASE WHEN SUBSTRING(message_body, 1, 2) = 0x1F8B " +
               "THEN CAST(decompress(message_body) AS VARBINARY(MAX)) " +
               "ELSE message_body END as message_body " +
               "FROM " + SqlIdentifier.QuoteMultiPart(key.QueueName) +
               (key.HasHandle ? " WHERE conversation_handle = @conversationHandle" : "") +
               ")" +
               (key.HasTimeout ? ", TIMEOUT @timeoutInMilliseconds" : "");
    }
}
