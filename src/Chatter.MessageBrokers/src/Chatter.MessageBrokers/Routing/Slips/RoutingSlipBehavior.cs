using Chatter.CQRS.Commands;
using Chatter.CQRS.Context;
using Chatter.CQRS.Pipeline;
using Chatter.MessageBrokers.Context;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.Routing.Slips
{
    public class RoutingSlipBehavior<TMessage> : ICommandBehavior<TMessage> where TMessage : ICommand
    {
        private readonly ILogger<RoutingSlipBehavior<TMessage>> _logger;

        public RoutingSlipBehavior(ILogger<RoutingSlipBehavior<TMessage>> logger)
            => _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        public async Task Handle(TMessage message, IMessageHandlerContext messageHandlerContext, CommandHandlerDelegate next)
        {
            _logger.RoutingSlipBehaviorEntering();
            if (!(messageHandlerContext is IMessageBrokerContext messageBrokerContext))
            {
                _logger.NoBrokeredMessageContext();
                await next().ConfigureAwait(false);
                return;
            }

            if (!(messageBrokerContext.TryGetRoutingSlip(_logger, out var theSlip)))
            {
                _logger.NoRoutingSlip();
                await next().ConfigureAwait(false);
                return;
            }

            messageBrokerContext.Container.Include(theSlip);

            if (theSlip.Route?.FirstOrDefault() == null)
            {
                _logger.RoutingSlipExhausted();
                await next().ConfigureAwait(false);
                return;
            }

            _logger.PipelineContinuing();
            await next().ConfigureAwait(false);

            try
            {
                _logger.RoutingSlipSending(theSlip.Route?.FirstOrDefault()?.DestinationPath ?? string.Empty);
                await messageHandlerContext.Send(message, theSlip).ConfigureAwait(false);
                _logger.RoutingSlipSent();

            }
            catch (Exception e)
            {
                _logger.RoutingSlipSendFailed(e, typeof(TMessage).Name, theSlip.Route?.FirstOrDefault().DestinationPath ?? string.Empty);
                throw;
            }
            finally
            {
                _logger.RoutingSlipBehaviorFinishing();
            }
        }
    }
}
