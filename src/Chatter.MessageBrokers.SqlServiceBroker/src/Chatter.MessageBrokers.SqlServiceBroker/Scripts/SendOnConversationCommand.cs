using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.SqlServiceBroker.Scripts
{
    public class SendOnConversationCommand
    {
        private readonly SqlConnection _connection;
        private readonly Guid _conversationHandle;
        private readonly string _messageType;
        private readonly byte[] _body;
        private readonly SqlTransaction _transaction = null;
        private readonly bool _compress;

        public SendOnConversationCommand(SqlConnection connection,
                                         Guid conversationHandle,
                                         byte[] body,
                                         SqlTransaction transaction = null,
                                         bool compress = false,
                                         string messageType = "")
        {
            _connection = connection;
            _conversationHandle = conversationHandle;
            _messageType = messageType;
            _body = body;
            _transaction = transaction;
            _compress = compress;
        }

        public async Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            using var sendOnConvoCommand = Create();
            await sendOnConvoCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public SqlCommand Create()
        {
            var sendOnConvoCommand = _connection.CreateCommand();
            sendOnConvoCommand.Transaction = _transaction;
            sendOnConvoCommand.Connection = _connection;
            sendOnConvoCommand.CommandType = CommandType.Text;

            sendOnConvoCommand.Parameters.Add(new SqlParameter("@conversationHandle", _conversationHandle));
            sendOnConvoCommand.Parameters.Add("@message", SqlDbType.VarBinary).Value = _body;

            var hasMessageType = !string.IsNullOrWhiteSpace(_messageType);
            if (hasMessageType)
            {
                sendOnConvoCommand.Parameters.Add(new SqlParameter("@messageType", _messageType));
            }

            sendOnConvoCommand.CommandText = (hasMessageType, _compress) switch
            {
                (false, false) => "SEND ON CONVERSATION @conversationHandle (@message);",
                (false, true) => "SEND ON CONVERSATION @conversationHandle (compress(@message));",
                (true, false) => "SEND ON CONVERSATION @conversationHandle MESSAGE TYPE @messageType (@message);",
                (true, true) => "SEND ON CONVERSATION @conversationHandle MESSAGE TYPE @messageType (compress(@message));",
            };
            sendOnConvoCommand.Transaction = _transaction;
            return sendOnConvoCommand;
        }
    }
}
