using System;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.Recovery.CircuitBreaker
{
    // Internal so that custom circuit breakers and mocks of ICircuitBreaker never see it; RetryWithCircuitBreakerStrategy
    // falls back to a closure through ICircuitBreaker for any circuit breaker that does not implement it.
    internal interface IStatefulCircuitBreaker
    {
        ValueTask<TResult> ExecuteAsync<TState, TResult>(Func<CircuitBreakerState, TState, Task<TResult>> action, TState state, CancellationToken cancellationToken);
    }
}
