using Chatter.MessageBrokers.Recovery.CircuitBreaker;
using Chatter.MessageBrokers.Recovery.Options;
using Chatter.MessageBrokers.Recovery.Retry;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.Recovery
{
    class RetryWithCircuitBreakerStrategy : IRecoveryStrategy, IStatefulRecoveryStrategy
    {
        private readonly RecoveryOptions _options;
        private readonly ICircuitBreaker _circuitBreaker;
        private readonly IRetryStrategy _retry;

        public RetryWithCircuitBreakerStrategy(RecoveryOptions options, ICircuitBreaker circuitBreaker, IRetryStrategy retry)
        {
            _options = options;
            _circuitBreaker = circuitBreaker;
            _retry = retry;
        }

        public Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> action, CancellationToken token)
            => ExecuteAsync(static a => a(), action, token).AsTask();

        // Closure-free only when BOTH collaborators are the built-in ones; a custom retry strategy or circuit breaker
        // is called through its public interface, exactly as before.
        public ValueTask<TResult> ExecuteAsync<TState, TResult>(Func<TState, Task<TResult>> action, TState state, CancellationToken token)
            => _retry is IStatefulRetryStrategy retry && _circuitBreaker is IStatefulCircuitBreaker circuitBreaker
                ? retry.ExecuteAsync(
                    static s => s.circuitBreaker.ExecuteAsync(static (_, s) => s.action(s.state), s, s.token),
                    (circuitBreaker, action, state, token),
                    token)
                : new ValueTask<TResult>(ExecuteWithClosuresAsync(action, state, token));

        private Task<TResult> ExecuteWithClosuresAsync<TState, TResult>(Func<TState, Task<TResult>> action, TState state, CancellationToken token)
            => _retry.ExecuteAsync(() => _circuitBreaker.ExecuteAsync(_ => action(state), token), token);
    }
}
