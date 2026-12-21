using Chatter.MessageBrokers.Recovery.CircuitBreaker;
using Chatter.MessageBrokers.Recovery.Options;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.Recovery.Retry
{
    class RetryStrategy : IRetryStrategy, IStatefulRetryStrategy
    {
        private readonly RecoveryOptions _options;
        private readonly IRetryDelayStrategy _delayedRecovery;
        private readonly IRetryExceptionEvaluator _exceptionEvaluator;
        private readonly ILogger<RetryStrategy> _logger;

        public RetryStrategy(RecoveryOptions options, ILogger<RetryStrategy> logger, IRetryDelayStrategy delayedRecovery, IRetryExceptionEvaluator exceptionEvaluator)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _delayedRecovery = delayedRecovery ?? throw new ArgumentNullException(nameof(delayedRecovery));
            _exceptionEvaluator = exceptionEvaluator ?? throw new ArgumentNullException(nameof(exceptionEvaluator));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> action, CancellationToken cancellationToken = default)
            => ExecuteAsync(static a => new ValueTask<TResult>(a()), action, cancellationToken).AsTask();

        public async ValueTask<TResult> ExecuteAsync<TState, TResult>(Func<TState, ValueTask<TResult>> action, TState state, CancellationToken cancellationToken)
        {
            int attempts = 1;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    return await action(state);
                }
                catch (CircuitBreakerOpenException e)
                {
                    // An open circuit refused to run the action; it is not a fault the action raised, so it
                    // never goes to the retry exception evaluator. It still consumes retry budget.
                    attempts = await ConsumeAttemptOrThrowAsync(e, attempts, cancellationToken);
                }
                catch (Exception e)
                {
                    if (!_exceptionEvaluator.ShouldRetry(e))
                    {
                        _logger.RetryAborted(e, e.GetType().FullName);
                        throw;
                    }

                    attempts = await ConsumeAttemptOrThrowAsync(e, attempts, cancellationToken);
                }
            }
        }

        // INVARIANT: the loop's single progress-accounting site. Every catch continues here, so no failure —
        // an action fault or a circuit-breaker refusal — can re-enter the loop without spending an attempt.
        private async Task<int> ConsumeAttemptOrThrowAsync(Exception failure, int attempts, CancellationToken cancellationToken)
        {
            if (attempts >= _options.MaxRetryAttempts)
            {
                _logger.RetriesExhausted(attempts);
                throw new MaxRetryAttemptsExceededException(failure, attempts);
            }

            _logger.RetryAttempt(failure, attempts, _options.MaxRetryAttempts);
            await _delayedRecovery.ExecuteAsync(attempts, cancellationToken);
            return attempts + 1;
        }
    }
}
