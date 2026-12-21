using System;
using System.Threading;
using System.Threading.Tasks;

namespace Chatter.MessageBrokers.Recovery
{
    // Internal so that custom strategies and mocks of IRecoveryStrategy never see it; the receiver falls back to a
    // closure through IRecoveryStrategy for any strategy that does not implement it.
    internal interface IStatefulRecoveryStrategy
    {
        ValueTask<TResult> ExecuteAsync<TState, TResult>(Func<TState, Task<TResult>> action, TState state, CancellationToken token);
    }
}
