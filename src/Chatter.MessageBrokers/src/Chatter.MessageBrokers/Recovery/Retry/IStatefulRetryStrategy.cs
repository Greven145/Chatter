using System;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.Recovery.Retry
{
    // Internal so that custom retry strategies and mocks of IRetryStrategy never see it; RetryWithCircuitBreakerStrategy
    // falls back to a closure through IRetryStrategy for any retry strategy that does not implement it.
    internal interface IStatefulRetryStrategy
    {
        ValueTask<TResult> ExecuteAsync<TState, TResult>(Func<TState, ValueTask<TResult>> action, TState state, CancellationToken cancellationToken);
    }
}
