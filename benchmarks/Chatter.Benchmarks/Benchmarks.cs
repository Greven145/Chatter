using Azure.Messaging.ServiceBus;
using BenchmarkDotNet.Attributes;
using Chatter.CQRS;
using Chatter.CQRS.Commands;
using Chatter.CQRS.Context;
using Chatter.CQRS.DependencyInjection;
using Chatter.CQRS.Events;
using Chatter.CQRS.Pipeline;
using Chatter.CQRS.Queries;
using Chatter.MessageBrokers;
using Chatter.MessageBrokers.AzureServiceBus.Extensions;
using Chatter.MessageBrokers.Context;
using Chatter.MessageBrokers.Receiving;
using Chatter.MessageBrokers.Routing.Options;
using Chatter.MessageBrokers.Sending;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Chatter.Benchmarks;

[MemoryDiagnoser]
public class DispatchBenchmarks
{
    static readonly JsonBodyConverter Converter = new();
    IMessageDispatcher _dispatcher;
    IQueryDispatcher _queries;
    IReceivedMessageDispatcher _scoped;
    byte[] _commandBody, _eventBody;

    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddChatterCqrsWithExplicitHandlers(new ConfigurationBuilder().Build());
        services.AddCommandHandler<Ping, PingHandler>();
        services.AddCommandHandler<Guarded, GuardedHandler>();
        services.AddCommandBehavior<Guarded, PassBehavior>();
        services.AddEventHandler<Pinged, PingedA>();
        services.AddEventHandler<Pinged, PingedB>();
        services.AddQueryHandler<GetCount, int, GetCountHandler>();
        services.AddScoped<IBrokeredMessageDispatcher, NullBrokeredMessageDispatcher>();
        var sp = services.BuildServiceProvider();
        _dispatcher = sp.GetRequiredService<IMessageDispatcher>();
        _queries = sp.GetRequiredService<IQueryDispatcher>();
        _scoped = new ScopedReceivedMessageDispatcher(sp.GetRequiredService<IServiceScopeFactory>());
        _commandBody = Converter.Convert(new Ping());
        _eventBody = Converter.Convert(new Pinged());
    }

    static MessageBrokerContext Context(byte[] body) => new("id", body, new Dictionary<string, object>(), "q", CancellationToken.None, Converter);

    [Benchmark] public Task DirectCommand() => _dispatcher.Dispatch(new Ping());
    [Benchmark] public Task DirectCommandWithBehavior() => _dispatcher.Dispatch(new Guarded());
    [Benchmark] public Task DirectEventTwoHandlers() => _dispatcher.Dispatch(new Pinged());
    [Benchmark] public Task<int> DirectQuery() => _queries.Query(new GetCount());
    [Benchmark] public Task ScopedCommand() => _scoped.DispatchAsync(new Ping(), Context(_commandBody), CancellationToken.None);
    [Benchmark] public Task ScopedEvent() => _scoped.DispatchAsync(new Pinged(), Context(_eventBody), CancellationToken.None);
}

[MemoryDiagnoser]
public class SerializationBenchmarks
{
    const string EnumsAsStrings = "{\"P1\":\"B\",\"P2\":\"C\",\"P3\":\"B\",\"P4\":\"C\"}";
    const string EnumsAsNumbers = "{\"P1\":1,\"P2\":2,\"P3\":1,\"P4\":2}";
    static readonly EnumDto Dto = new() { P1 = E1.B, P2 = E2.C, P3 = E3.B, P4 = E4.C };
    static readonly ServiceBusMessage Message1K = new(Enumerable.Range(0, 1024).Select(i => (byte)i).ToArray());

    [Benchmark] public string EnumWrite() => ChatterJson.Serialize(Dto);
    [Benchmark] public EnumDto EnumReadString() => ChatterJson.Deserialize<EnumDto>(EnumsAsStrings);
    [Benchmark] public EnumDto EnumReadNumeric() => ChatterJson.Deserialize<EnumDto>(EnumsAsNumbers);
    [Benchmark] public string AsbHashedMessageId1K() => Message1K.WithHashedBodyMessageId(null).MessageId;
}

public enum E1 { A, B, C }
public enum E2 : byte { A, B, C }
public enum E3 : long { A, B, C }
public enum E4 : ulong { A, B, C }
public class EnumDto { public E1 P1 { get; set; } public E2 P2 { get; set; } public E3 P3 { get; set; } public E4 P4 { get; set; } }

public class Ping : ICommand { public int Id { get; set; } }
public class Pinged : IEvent { }
public class GetCount : IQuery<int> { }
public class Guarded : ICommand { }
public class GuardedHandler : IMessageHandler<Guarded> { public Task Handle(Guarded m, IMessageHandlerContext c) => Task.CompletedTask; }
public class PassBehavior : ICommandBehavior<Guarded> { public Task Handle(Guarded m, IMessageHandlerContext c, CommandHandlerDelegate next) => next(); }
public class PingHandler : IMessageHandler<Ping> { public Task Handle(Ping m, IMessageHandlerContext c) => Task.CompletedTask; }
public class PingedA : IMessageHandler<Pinged> { public Task Handle(Pinged m, IMessageHandlerContext c) => Task.CompletedTask; }
public class PingedB : IMessageHandler<Pinged> { public Task Handle(Pinged m, IMessageHandlerContext c) => Task.CompletedTask; }
public class GetCountHandler : IQueryHandler<GetCount, int> { public Task<int> Handle(GetCount q, IQueryHandlerContext c) => Task.FromResult(1); }

sealed class NullBrokeredMessageDispatcher : IBrokeredMessageDispatcher
{
    public Task Send<T>(T m, string p, TransactionContext t = null, SendOptions o = null) where T : ICommand => Task.CompletedTask;
    public Task Send<T>(T m, TransactionContext t = null, SendOptions o = null) where T : ICommand => Task.CompletedTask;
    public Task Send<T>(T m, string p, IMessageHandlerContext c, SendOptions o = null) where T : ICommand => Task.CompletedTask;
    public Task Send<T>(T m, IMessageHandlerContext c, SendOptions o = null) where T : ICommand => Task.CompletedTask;
    public Task Publish<T>(T m, string p, TransactionContext t = null, PublishOptions o = null) where T : IEvent => Task.CompletedTask;
    public Task Publish<T>(T m, TransactionContext t = null, PublishOptions o = null) where T : IEvent => Task.CompletedTask;
    public Task Publish<T>(IEnumerable<T> m, TransactionContext t = null, PublishOptions o = null) where T : IEvent => Task.CompletedTask;
    public Task Publish<T>(T m, string p, IMessageHandlerContext c, PublishOptions o = null) where T : IEvent => Task.CompletedTask;
    public Task Publish<T>(T m, IMessageHandlerContext c, PublishOptions o = null) where T : IEvent => Task.CompletedTask;
    public Task Publish<T>(IEnumerable<T> m, IMessageHandlerContext c, PublishOptions o = null) where T : IEvent => Task.CompletedTask;
    public Task Forward(InboundBrokeredMessage m, string d, TransactionContext t) => Task.CompletedTask;
    public Task Forward(string d, IMessageBrokerContext c) => Task.CompletedTask;
}
