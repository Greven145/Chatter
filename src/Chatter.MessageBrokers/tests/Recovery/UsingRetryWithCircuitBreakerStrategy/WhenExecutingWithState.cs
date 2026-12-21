using Chatter.MessageBrokers.Recovery;
using Chatter.MessageBrokers.Recovery.CircuitBreaker;
using Chatter.MessageBrokers.Recovery.Options;
using Chatter.MessageBrokers.Recovery.Retry;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Chatter.MessageBrokers.Tests.Recovery.UsingRetryWithCircuitBreakerStrategy
{
    // Every case runs through BOTH overloads against the real retry and circuit breaker, so the state overload is
    // pinned to the original overload's retry count, fault propagation and cancellation.
    public class WhenExecutingWithState
    {
        private const int MaxRetryAttempts = 3;
        private readonly RetryWithCircuitBreakerStrategy _sut = BuildStrategy();

        private static RetryWithCircuitBreakerStrategy BuildStrategy(InMemoryCircuitBreakerStateStore store = null, int failuresBeforeOpen = 100)
        {
            var circuitBreaker = new Chatter.MessageBrokers.Recovery.CircuitBreaker.CircuitBreaker(
                store ?? new InMemoryCircuitBreakerStateStore(NullLogger<InMemoryCircuitBreakerStateStore>.Instance),
                new CircuitBreakerOptions
                {
                    OpenToHalfOpenWaitTimeInSeconds = 0,
                    ConcurrentHalfOpenAttempts = 1,
                    NumberOfFailuresBeforeOpen = failuresBeforeOpen,
                    NumberOfHalfOpenSuccessesToClose = 1,
                    SecondsOpenBeforeCriticalFailureNotification = 0,
                },
                NullLogger<Chatter.MessageBrokers.Recovery.CircuitBreaker.CircuitBreaker>.Instance,
                new CircuitBreakerExceptionEvaluator(new[] { new ConfigCircuitBreakerExceptionPredicatesProvider(
                    new Predicate<Exception>[] { e => e is InvalidOperationException }) }));
            var recoveryOptions = new RecoveryOptions { MaxRetryAttempts = MaxRetryAttempts };
            var retryStrategy = new RetryStrategy(
                recoveryOptions,
                NullLogger<RetryStrategy>.Instance,
                new NoDelayRetry(),
                new RetryExceptionEvaluator(new[] { new ConfigRetryExceptionPredicatesProvider(
                    new Predicate<Exception>[] { e => e is InvalidOperationException }) }));
            return new RetryWithCircuitBreakerStrategy(recoveryOptions, circuitBreaker, retryStrategy);
        }

        private Task<int> Execute(bool viaState, Func<Task<int>> action, CancellationToken token)
            => Execute(_sut, viaState, action, token);

        private static async Task<int> Execute(RetryWithCircuitBreakerStrategy sut, bool viaState, Func<Task<int>> action, CancellationToken token)
            => viaState
                ? await ((IStatefulRecoveryStrategy)sut).ExecuteAsync(static a => a(), action, token)
                : await ((IRecoveryStrategy)sut).ExecuteAsync(action, token);

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task MustOpenTheCircuitOnAFailureAndCloseItOnTheTrialSuccess(bool viaState)
        {
            var store = new InMemoryCircuitBreakerStateStore(NullLogger<InMemoryCircuitBreakerStateStore>.Instance);
            var failure = new InvalidOperationException();
            var calls = 0;

            var result = await Execute(BuildStrategy(store, failuresBeforeOpen: 1), viaState,
                () => ++calls == 1 ? throw failure : Task.FromResult(7), CancellationToken.None);

            result.Should().Be(7);
            calls.Should().Be(2);
            store.LastException.Should().BeSameAs(failure);
            store.State.Should().Be(CircuitBreakerState.Closed);
        }

        // Debug builds emit async state machines as classes, which allocate on every call; CI runs Release.
#if DEBUG
        [Fact(Skip = "Allocation-free only in Release builds")]
#else
        [Fact]
#endif
        public void MustNotAllocateOnTheStateOverloadWhenEveryStepCompletesSynchronously()
        {
            var stateful = (IStatefulRecoveryStrategy)_sut;
            var completed = Task.FromResult(7);

            for (var i = 0; i < 10; i++)
            {
                Run();
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100; i++)
            {
                Run();
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            allocated.Should().Be(0);

            void Run()
            {
                var result = stateful.ExecuteAsync(static s => s, completed, CancellationToken.None);
                if (!result.IsCompletedSuccessfully || result.Result != 7)
                {
                    throw new InvalidOperationException("the action did not complete synchronously");
                }
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task MustRetryRetryableFaultsUntilSuccess(bool viaState)
        {
            var calls = 0;

            var result = await Execute(viaState, () => ++calls < MaxRetryAttempts
                ? throw new InvalidOperationException()
                : Task.FromResult(7), CancellationToken.None);

            result.Should().Be(7);
            calls.Should().Be(MaxRetryAttempts);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task MustThrowMaxRetryAttemptsExceededAfterTheRetryBudget(bool viaState)
        {
            var calls = 0;

            Func<Task> act = () => Execute(viaState, () => { calls++; throw new InvalidOperationException(); }, CancellationToken.None);

            await act.Should().ThrowAsync<MaxRetryAttemptsExceededException>();
            calls.Should().Be(MaxRetryAttempts);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task MustPropagateANonRetryableFaultWithoutRetrying(bool viaState)
        {
            var calls = 0;

            Func<Task> act = () => Execute(viaState, () => { calls++; throw new ArgumentException("fatal"); }, CancellationToken.None);

            await act.Should().ThrowAsync<ArgumentException>().WithMessage("fatal");
            calls.Should().Be(1);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task MustNotRunTheActionWhenAlreadyCancelled(bool viaState)
        {
            var calls = 0;
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            Func<Task> act = () => Execute(viaState, () => Task.FromResult(++calls), cts.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
            calls.Should().Be(0);
        }

        [Fact]
        public async Task MustHandTheStateToTheAction()
        {
            var result = await ((IStatefulRecoveryStrategy)_sut).ExecuteAsync(static s => Task.FromResult(s.Length), "state", CancellationToken.None);

            result.Should().Be(5);
        }
    }
}
