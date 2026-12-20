using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.SqlServiceBroker.Scripts
{
    public class BeginDialogConversationCommand
    {
        private readonly SqlConnection _connection;
        private readonly SqlTransaction _transaction = null;
        public string _targetServiceName;
        private string _initiatorServiceName;
        private readonly string _serviceContractName;
        private readonly int _lifetime;
        private readonly bool _encryption;
        private readonly Guid _relatedConversationGroupId;
        private readonly Guid _relatedConversationId;

        public BeginDialogConversationCommand(SqlConnection connection,
                                              string targetServiceName,
                                              string initiatorServiceName = "",
                                              string serviceContractName = "",
                                              int lifetime = 0,
                                              bool encryption = false,
                                              Guid relatedConversationGroupId = default,
                                              Guid relatedConversationId = default,
                                              SqlTransaction transaction = null)
        {
            if (string.IsNullOrWhiteSpace(initiatorServiceName))
            {
                initiatorServiceName = targetServiceName;
            }

            _connection = connection;
            _transaction = transaction;
            _targetServiceName = targetServiceName;
            _initiatorServiceName = initiatorServiceName;
            _serviceContractName = serviceContractName;
            _lifetime = lifetime;
            _encryption = encryption;
            _relatedConversationGroupId = relatedConversationGroupId;
            _relatedConversationId = relatedConversationId;
        }

        public async Task<Guid> ExecuteAsync(CancellationToken cancellationToken = default)
        {
            using var beginConvoCommand = Create();
            await beginConvoCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            var convoHandle = beginConvoCommand.Parameters["@conversationHandle"];
            return (Guid)convoHandle.Value;
        }

        public SqlCommand Create()
        {
            var beginConvoCommand = _connection.CreateCommand();
            beginConvoCommand.Transaction = _transaction;
            beginConvoCommand.Connection = _connection;
            beginConvoCommand.CommandType = CommandType.Text;

            // INVARIANT: a Service Broker service name is a single identifier, never schema-qualified,
            // so the dots and slashes of a URL-shaped name must not be split into parts.
            var initiatorServiceName = SqlIdentifier.Quote(_initiatorServiceName);
            var targetServiceName = SqlIdentifier.Unquote(_targetServiceName);

            var hasContract = !string.IsNullOrWhiteSpace(_serviceContractName);
            if (hasContract)
            {
                beginConvoCommand.Parameters.Add(new SqlParameter("@contractName", _serviceContractName));
            }

            beginConvoCommand.Parameters.Add(new SqlParameter("@targetService", targetServiceName));
            beginConvoCommand.Parameters.Add("@conversationHandle", SqlDbType.UniqueIdentifier).Direction = ParameterDirection.Output;

            var related = "";
            if (_relatedConversationId != default)
            {
                related = " , RELATED_CONVERSATION = @conversationId";
                beginConvoCommand.Parameters.Add(new SqlParameter("@conversationId", _relatedConversationId));
            }
            else if (_relatedConversationGroupId != default)
            {
                related = " , RELATED_CONVERSATION_GROUP = @conversationGroupId";
                beginConvoCommand.Parameters.Add(new SqlParameter("@conversationGroupId", _relatedConversationGroupId));
            }

            if (_lifetime > 0)
            {
                beginConvoCommand.Parameters.Add(new SqlParameter("@lifetime", _lifetime));
            }

            // ponytail: one concat per call, not cached, because the initiator service name comes per message.
            beginConvoCommand.CommandText = string.Concat(
                "BEGIN DIALOG @conversationHandle FROM SERVICE ",
                initiatorServiceName,
                hasContract ? " TO SERVICE @targetService ON CONTRACT @contractName" : " TO SERVICE @targetService",
                _encryption ? " WITH ENCRYPTION = ON" : " WITH ENCRYPTION = OFF",
                related,
                _lifetime > 0 ? " , LIFETIME = @lifetime;" : ";");
            return beginConvoCommand;
        }
    }
}
