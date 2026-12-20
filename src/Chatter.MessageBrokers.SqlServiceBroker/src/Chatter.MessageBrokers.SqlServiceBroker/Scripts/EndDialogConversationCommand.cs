using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.SqlServiceBroker.Scripts
{
    public class EndDialogConversationCommand
    {
        private readonly SqlConnection _connection;
        private readonly Guid _conversationHandle;
        private readonly SqlTransaction _transaction = null;
        private readonly int _errorCode;
        private readonly string _errorDescription;
        private readonly bool _enableCleanup;

        public EndDialogConversationCommand(SqlConnection connection,
                                            Guid conversationHandle = default,
                                            int errorCode = 0,
                                            string errorDescription = "",
                                            bool enableCleanup = false,
                                            SqlTransaction transaction = null)
        {
            _connection = connection;
            _conversationHandle = conversationHandle;
            _errorCode = errorCode;
            _errorDescription = errorDescription;
            _enableCleanup = enableCleanup;
            _transaction = transaction;
        }

        public async Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            using var endConvoCommand = Create();
            await endConvoCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public SqlCommand Create()
        {
            var endConvoCommand = _connection.CreateCommand();
            endConvoCommand.Transaction = _transaction;
            endConvoCommand.Connection = _connection;
            endConvoCommand.CommandType = CommandType.Text;

            endConvoCommand.Parameters.Add(new SqlParameter("@conversationHandle", _conversationHandle));

            if (_errorCode != 0 && !string.IsNullOrWhiteSpace(_errorDescription))
            {
                endConvoCommand.Parameters.Add(new SqlParameter("@errorCode", _errorCode));
                endConvoCommand.Parameters.Add("@errorDescription", SqlDbType.NVarChar, 3000).Value = _errorDescription;
                endConvoCommand.CommandText = "END CONVERSATION @conversationHandle WITH ERROR = @errorCode DESCRIPTION = @errorDescription;";
                return endConvoCommand;
            }

            endConvoCommand.CommandText = _enableCleanup
                ? "END CONVERSATION @conversationHandle WITH CLEANUP;"
                : "END CONVERSATION @conversationHandle;";
            return endConvoCommand;
        }
    }
}
