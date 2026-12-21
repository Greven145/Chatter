using Chatter.CQRS;
using Chatter.MessageBrokers;
using Chatter.MessageBrokers.Configuration;
using Chatter.MessageBrokers.Context;
using Chatter.MessageBrokers.Receiving;
using Chatter.MessageBrokers.Recovery;
using Chatter.MessageBrokers.Sending;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.SqlChangeFeed
{
    class ChangeFeedReceiver<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] TRowChangeData> : BrokeredMessageReceiver<ProcessChangeFeedCommand<TRowChangeData>>
        where TRowChangeData : class, IMessage
    {
        private readonly IServiceScopeFactory _serviceFactory;

        public ChangeFeedReceiver(IMessagingInfrastructureProvider infrastructureProvider,
                                   MessageBrokerOptions messageBrokerOptions,
                                   ILogger<BrokeredMessageReceiver<ProcessChangeFeedCommand<TRowChangeData>>> logger,
                                   IServiceScopeFactory serviceFactory,
                                   IMaxReceivesExceededAction recoveryAction,
                                   ICriticalFailureNotifier criticalFailureNotifier,
                                   IRecoveryStrategy recoveryStrategy,
                                   IReceivedMessageDispatcher receivedMessageDispatcher)
            : base(infrastructureProvider, messageBrokerOptions, logger, recoveryAction, criticalFailureNotifier, recoveryStrategy, receivedMessageDispatcher)
        {
            _serviceFactory = serviceFactory ?? throw new ArgumentNullException(nameof(serviceFactory));
        }

        public override async Task DispatchReceivedMessageAsync(ProcessChangeFeedCommand<TRowChangeData> payload, MessageBrokerContext messageContext, CancellationToken receiverTokenSource)
        {
            receiverTokenSource.ThrowIfCancellationRequested();

            using var scope = _serviceFactory.CreateScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<IMessageDispatcher>();
            messageContext.Container.Include((IExternalDispatcher)scope.ServiceProvider.GetRequiredService<IBrokeredMessageDispatcher>());

            int totalChangeCount = payload.Changes.Count();

            if (totalChangeCount == 0)
            {
                _logger.NoChangesInCommand(nameof(ProcessChangeFeedCommand<TRowChangeData>));
                return;
            }

            int inserted = 0, updated = 0, deleted = 0;
            _logger.ProcessingChanges(totalChangeCount);
            foreach(var changeFeedItem in payload.Changes)
            {
                if (changeFeedItem.Inserted != null && changeFeedItem.Deleted != null)
                {
                    await dispatcher.Dispatch(new RowUpdatedEvent<TRowChangeData>(changeFeedItem.Inserted, changeFeedItem.Deleted), messageContext).ConfigureAwait(false);
                    _logger.ProcessedUpdate();
                    updated++;
                }
                else if (changeFeedItem.Inserted != null && changeFeedItem.Deleted == null)
                {
                    await dispatcher.Dispatch(new RowInsertedEvent<TRowChangeData>(changeFeedItem.Inserted), messageContext).ConfigureAwait(false);
                    _logger.ProcessedInsert();
                    inserted++;
                }
                else if (changeFeedItem.Inserted == null && changeFeedItem.Deleted != null)
                {
                    await dispatcher.Dispatch(new RowDeletedEvent<TRowChangeData>(changeFeedItem.Deleted), messageContext).ConfigureAwait(false);
                    _logger.ProcessedDelete();
                    deleted++;
                }
                else
                {
                    _logger.NoChangesInChangeFeedItem();
                }
            }
            _logger.FinishedProcessingChanges(totalChangeCount, inserted, updated, deleted);
        }
    }
}
