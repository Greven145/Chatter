using System.Collections.Concurrent;
using BenchmarkDotNet.Attributes;
using Chatter.CQRS;
using Chatter.CQRS.DependencyInjection;
using Chatter.MessageBrokers;
using Chatter.MessageBrokers.Configuration;
using Chatter.MessageBrokers.Context;
using Chatter.MessageBrokers.Receiving;
using Chatter.MessageBrokers.Recovery;
using Chatter.MessageBrokers.Sending;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Chatter.Benchmarks;

// One invocation feeds a batch to a running BrokeredMessageReceiver<T> over an in-memory receiver and waits for every ack.
// The receive loop hops threads, so MemoryDiagnoser's process-wide count includes the feeder's dequeue cost.
[MemoryDiagnoser]
public class ReceiverBenchmarks
{
    const int Batch = 10_000;
    static readonly JsonBodyConverter Converter = new();
    static readonly byte[] Body = Converter.Convert(new Msg { Value = "hello" });

    [Params(Strategy.PassThrough, Strategy.RetryWithCircuitBreaker)]
    public Strategy Recovery { get; set; }

    readonly InMemoryReceiver _infra = new();
    CancellationTokenSource _cts;
    BrokeredMessageReceiver<Msg> _receiver;
    List<MessageBrokerContext> _next;
    int _target;

    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddChatterCqrsWithExplicitHandlers(new ConfigurationBuilder().Build()).AddMessageBrokersWithExplicitReceivers();
        var recovery = Recovery == Strategy.PassThrough
            ? new PassThroughRecovery()
            : services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<IRecoveryStrategy>();

        _receiver = new BrokeredMessageReceiver<Msg>(new InfrastructureProvider(_infra), new MessageBrokerOptions(),
            NullLogger<BrokeredMessageReceiver<Msg>>.Instance, new NoAction(), new NoNotify(), recovery, new NoDispatch());
        var options = new ReceiverOptions
        {
            InfrastructureType = InfrastructureProvider.Type,
            MessageReceiverPath = "q", SendingPath = "q", ErrorQueuePath = "e", DeadLetterQueuePath = "d",
            TransactionMode = TransactionMode.None, MaxReceiveAttempts = 10, MaxConcurrentCalls = 1,
        };
        _cts = new CancellationTokenSource();
        _ = Task.Run(() => _receiver.StartReceiver(options, _cts.Token));
    }

    [IterationSetup]
    public void BuildBatch()
    {
        _next = new List<MessageBrokerContext>(Batch);
        for (var i = 0; i < Batch; i++)
            _next.Add(new MessageBrokerContext(i.ToString(), Body, new Dictionary<string, object>(), "q", CancellationToken.None, Converter));
        _target += Batch;
    }

    [Benchmark(OperationsPerInvoke = Batch)]
    public void Deliver()
    {
        _infra.Enqueue(_next);
        while (Volatile.Read(ref _infra.Acks) < _target) Thread.Sleep(1);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _cts.Cancel();
        _receiver.StopReceiver().GetAwaiter().GetResult();
    }

    public enum Strategy { PassThrough, RetryWithCircuitBreaker }

    public class Msg : IMessage { public string Value { get; set; } }

    sealed class PassThroughRecovery : IRecoveryStrategy
    {
        public Task<T> ExecuteAsync<T>(Func<Task<T>> action, CancellationToken token) => action();
    }

    sealed class NoDispatch : IReceivedMessageDispatcher
    {
        public Task DispatchAsync<TMessage>(TMessage payload, MessageBrokerContext messageContext, CancellationToken t) where TMessage : class, IMessage => Task.CompletedTask;
    }

    sealed class NoAction : IMaxReceivesExceededAction
    {
        public Task ExecuteAsync(FailureContext failureContext) => Task.CompletedTask;
    }

    sealed class NoNotify : ICriticalFailureNotifier
    {
        public Task Notify(FailureContext failureContext) => Task.CompletedTask;
    }

    sealed class InMemoryReceiver : IMessagingInfrastructureReceiver
    {
        static readonly Task<SettlementResult> Settled = Task.FromResult(SettlementResult.Settled());
        readonly ConcurrentQueue<MessageBrokerContext> _queue = new();
        readonly SemaphoreSlim _available = new(0);
        public int Acks;

        public void Enqueue(List<MessageBrokerContext> items)
        {
            foreach (var i in items) _queue.Enqueue(i);
            _available.Release(items.Count);
        }

        public async Task<MessageBrokerContext> ReceiveMessageAsync(TransactionContext tc, CancellationToken ct)
        {
            await _available.WaitAsync(ct);
            _queue.TryDequeue(out var c);
            return c;
        }

        public Task InitializeAsync(ReceiverOptions o, CancellationToken ct) => Task.CompletedTask;
        public Task StopReceiver() => Task.CompletedTask;
        public Task<SettlementResult> AckMessageAsync(MessageBrokerContext c, TransactionContext tc, CancellationToken ct) { Interlocked.Increment(ref Acks); return Settled; }
        public Task<SettlementResult> NackMessageAsync(MessageBrokerContext c, TransactionContext tc, CancellationToken ct) => Settled;
        public Task<SettlementResult> DeadletterMessageAsync(MessageBrokerContext c, TransactionContext tc, string r, string d, CancellationToken ct) => Settled;
        public ValueTask DisposeAsync() => default;
        public void Dispose() { }
    }

    sealed class InfrastructureProvider : IMessagingInfrastructureProvider, IMessagingInfrastructureReceiverFactory, IMessagingInfrastructureDispatcherFactory
    {
        public const string Type = "bench";
        readonly IMessagingInfrastructureReceiver _receiver;
        readonly IMessagingInfrastructure _infrastructure;

        public InfrastructureProvider(IMessagingInfrastructureReceiver receiver)
        {
            _receiver = receiver;
            _infrastructure = new MessagingInfrastructure(Type, this, this);
        }

        public IMessagingInfrastructure GetInfrastructure(string type) => _infrastructure;
        public IMessagingInfrastructureReceiver GetReceiver(string type) => _receiver;
        public IMessagingInfrastructureDispatcher GetDispatcher(string type) => throw new NotSupportedException();
        IMessagingInfrastructureReceiver IMessagingInfrastructureReceiverFactory.Create() => _receiver;
        IMessagingInfrastructureDispatcher IMessagingInfrastructureDispatcherFactory.Create() => throw new NotSupportedException();
    }
}
