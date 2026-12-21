using Chatter.MessageBrokers.Context;
using Chatter.MessageBrokers.Receiving;
using Chatter.MessageBrokers.Sending;
using Chatter.MessageBrokers.SqlServiceBroker.Configuration;
using Chatter.MessageBrokers.SqlServiceBroker.Receiving;
using Chatter.MessageBrokers.SqlServiceBroker.Scripts;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.SqlServiceBroker.Sending
{
    internal class SqlServiceBrokerSender : IMessagingInfrastructureDispatcher
    {
        private readonly SqlServiceBrokerOptions _options;
        private readonly ILogger<SqlServiceBrokerSender> _logger;
        private readonly IBodyConverterFactory _bodyConverterFactory;
        private readonly ISqlConnectionSource _connectionSource;

        public SqlServiceBrokerSender(SqlServiceBrokerOptions options,
                                      ILogger<SqlServiceBrokerSender> logger,
                                      IBodyConverterFactory bodyConverterFactory,
                                      ISqlConnectionSource connectionSource)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _bodyConverterFactory = bodyConverterFactory ?? throw new ArgumentNullException(nameof(bodyConverterFactory));
            _connectionSource = connectionSource ?? throw new ArgumentNullException(nameof(connectionSource));
        }

        public async Task Dispatch(IEnumerable<OutboundBrokeredMessage> brokeredMessages, TransactionContext transactionContext)
        {
            _logger.SendingMessages();
            SqlTransaction contextTransaction = null;
            transactionContext?.Container.TryGet(out contextTransaction);
            var contextTransactionMode = transactionContext?.TransactionMode ?? TransactionMode.None;
            var decision = OutboundTransactionPolicy.Resolve(contextTransactionMode, contextTransaction != null);
            var useContextTransaction = decision.UseContextTransaction;

            SqlConnection connection;
            if (decision.ConnectionOrigin == OutboundConnectionOrigin.ReuseContext)
            {
                connection = contextTransaction.Connection;

                if (connection.State != ConnectionState.Open)
                {
                    await connection.OpenAsync();
                    _logger.SqlConnectionOpened();
                }
            }
            else
            {
                connection = await _connectionSource.OpenAsync(CancellationToken.None);
                _logger.SqlConnectionOpened();
            }

            var transaction = useContextTransaction
                                    ? contextTransaction
                                    : (SqlTransaction)await connection.BeginTransactionAsync();

            try
            {
                foreach (var brokeredMessage in brokeredMessages)
                {
                    _logger.SendingBrokeredMessage(brokeredMessage.Destination ?? string.Empty);
                    brokeredMessage.MessageContext.TryGetValue(SSBMessageContext.ServiceName, out var contextInitiatorService);
                    brokeredMessage.MessageContext.TryGetValue(SSBMessageContext.ServiceContractName, out var contextServiceContractName);
                    brokeredMessage.MessageContext.TryGetValue(SSBMessageContext.MessageTypeName, out var contextMessageTypeName);

                    using var batch = CreateSendBatch(connection, transaction, brokeredMessage, contextInitiatorService, contextServiceContractName, (string)contextMessageTypeName);
                    await batch.ExecuteNonQueryAsync().ConfigureAwait(false);
                    var conversationHandle = (Guid)batch.Parameters["@conversationHandle"].Value;
                    _logger.ConversationBegun();
                    _logger.ConversationDetails(conversationHandle, Convert.ToString(contextInitiatorService), Convert.ToString(contextServiceContractName));
                    _logger.MessageSentOnConversation();
                    _logger.SentMessageDetails(conversationHandle, Convert.ToString(contextMessageTypeName));

                    if (_options.EndConversationAfterDispatch)
                    {
                        _logger.ConversationEnded(conversationHandle);
                    }
                }

                if (!useContextTransaction)
                {
                    transaction?.Commit();
                    _logger.SendTransactionCommitted();
                }
            }
            catch (Exception e)
            {
                _logger.SendFailure(e);

                if (!useContextTransaction)
                {
                    transaction?.Rollback();
                    _logger.SendTransactionRolledBack();
                }

                throw;
            }
            finally
            {
                if (!useContextTransaction)
                {
                    transaction?.Dispose();
                    connection.Dispose();
                    _logger.SendResourcesDisposed();
                }

                _logger.SendingMessagesComplete();
            }
        }

        /// <summary>
        /// Builds the one batch that dispatches a message: BEGIN DIALOG, SEND and, when
        /// <see cref="SqlServiceBrokerOptions.EndConversationAfterDispatch"/> is on, END CONVERSATION. The dialog
        /// handle flows between the statements through the <c>@conversationHandle</c> output parameter.
        /// </summary>
        internal SqlCommand CreateSendBatch(SqlConnection connection, SqlTransaction transaction, OutboundBrokeredMessage brokeredMessage, object initiatorService, object serviceContractName, string messageTypeName)
        {
            byte[] message = brokeredMessage.Body;
            if (messageTypeName == ServicesMessageTypes.ChatterBrokeredMessageType)
            {
                var bodyConverter = _bodyConverterFactory.CreateBodyConverter(_options.MessageBodyType);
                message = bodyConverter.Convert(brokeredMessage);
            }

            var batch = CreateBeginDialogConversationCommand(connection, transaction, brokeredMessage, initiatorService, serviceContractName).Create();
            AppendStatement(batch, new SendOnConversationCommand(connection, default, message, transaction, _options.CompressMessageBody, messageTypeName).Create());
            if (_options.EndConversationAfterDispatch)
            {
                AppendStatement(batch, new EndDialogConversationCommand(connection, enableCleanup: _options.CleanupOnEndConversation, transaction: transaction).Create());
            }

            return batch;
        }

        // INVARIANT: a statement that fails without aborting the batch (such as SEND error 8431) stops it, so
        // no later statement runs, as when each statement ran as its own command. Pinned by
        // Integration.SsbSendRoundTripCountTests.AFailedSendStopsTheBatchBeforeItEndsTheConversation
        // (Docker-gated; SKIPPED when Docker is absent), which removing the IF @@ERROR guard reddens.
        private static void AppendStatement(SqlCommand batch, SqlCommand statement)
        {
            using (statement)
            {
                batch.CommandText += " IF @@ERROR <> 0 RETURN; " + statement.CommandText;
                var parameters = new SqlParameter[statement.Parameters.Count];
                statement.Parameters.CopyTo(parameters, 0);
                statement.Parameters.Clear();
                foreach (var parameter in parameters)
                {
                    if (parameter.ParameterName != "@conversationHandle")
                    {
                        batch.Parameters.Add(parameter);
                    }
                }
            }
        }

        /// <summary>
        /// Builds the <see cref="BeginDialogConversationCommand"/> a dispatch begins its dialog with. Construction only —
        /// no execution — so the options-to-dialog passthrough is assertable without a live Service Broker.
        /// </summary>
        internal BeginDialogConversationCommand CreateBeginDialogConversationCommand(SqlConnection connection, SqlTransaction transaction, OutboundBrokeredMessage brokeredMessage, object initiatorService, object serviceContractName)
            => new BeginDialogConversationCommand(connection, brokeredMessage.Destination, (string)initiatorService, (string)serviceContractName, _options.ConversationLifetimeInSeconds, _options.ConversationEncryption, transaction: transaction);

        public Task Dispatch(OutboundBrokeredMessage brokeredMessage, TransactionContext transactionContext)
            => Dispatch(new[] { brokeredMessage }, transactionContext);
    }
}
