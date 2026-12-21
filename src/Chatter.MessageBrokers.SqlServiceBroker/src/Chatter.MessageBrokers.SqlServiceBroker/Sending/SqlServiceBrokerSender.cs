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

                    var conversationHandle = await BeginConversation(connection, transaction, brokeredMessage, contextInitiatorService, contextServiceContractName).ConfigureAwait(false);
                    _logger.ConversationBegun();
                    _logger.ConversationDetails(conversationHandle, Convert.ToString(contextInitiatorService), Convert.ToString(contextServiceContractName));

                    await SendMessageOnConversation(connection, transaction, brokeredMessage, (string)contextMessageTypeName, conversationHandle).ConfigureAwait(false);
                    _logger.MessageSentOnConversation();
                    _logger.SentMessageDetails(conversationHandle, Convert.ToString(contextMessageTypeName));

                    if (_options.EndConversationAfterDispatch)
                    {
                        await EndConversation(connection, transaction, conversationHandle).ConfigureAwait(false);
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

        private Task EndConversation(SqlConnection connection, SqlTransaction transaction, Guid conversationHandle)
            => new EndDialogConversationCommand(connection, conversationHandle, enableCleanup: _options.CleanupOnEndConversation, transaction: transaction).ExecuteAsync();

        private Task SendMessageOnConversation(SqlConnection connection, SqlTransaction transaction, OutboundBrokeredMessage brokeredMessage, string messageTypeName, Guid newConvHandle)
        {
            byte[] message = brokeredMessage.Body;
            if (messageTypeName == ServicesMessageTypes.ChatterBrokeredMessageType)
            {
                var bodyConverter = _bodyConverterFactory.CreateBodyConverter(_options.MessageBodyType);
                message = bodyConverter.Convert(brokeredMessage);
            }

            return new SendOnConversationCommand(connection, newConvHandle, message, transaction, _options.CompressMessageBody, messageTypeName).ExecuteAsync();
        }

        private Task<Guid> BeginConversation(SqlConnection connection, SqlTransaction transaction, OutboundBrokeredMessage brokeredMessage, object initiatorService, object serviceContractName)
            => CreateBeginDialogConversationCommand(connection, transaction, brokeredMessage, initiatorService, serviceContractName).ExecuteAsync();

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
