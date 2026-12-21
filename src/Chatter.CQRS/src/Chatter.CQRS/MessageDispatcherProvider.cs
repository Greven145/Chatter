using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Chatter.CQRS
{
    /// <summary>
    /// Creates an <see cref="IMessageDispatcher"/>
    /// </summary>
    public class MessageDispatcherProvider : IMessageDispatcherProvider
    {
        private readonly Dictionary<Type, IDispatchMessages> _dispatchers = new Dictionary<Type, IDispatchMessages>();
        // INVARIANT: dispatchers resolved by walking implemented interfaces are memoized here and are never written
        // back to _dispatchers, which the interface walk itself reads. A resolved message type added to _dispatchers
        // would become a key a later message type could match, making dispatcher selection depend on resolution
        // history and on the unspecified order of TypeInfo.ImplementedInterfaces. No test pins this: the runtime
        // lists each declared interface right before its bases, so with that order a write-back changes no selection.
        // INVARIANT: this cache is per provider instance, never static. Both this provider and the IDispatchMessages
        // it holds are registered per scope, so a process-wide cache would dispatch through a disposed scope.
        // Pinned by MustSelectFromEachProvidersOwnDispatchersWhenProvidersShareAMessageType; making the field static
        // turns it red.
        private readonly ConcurrentDictionary<Type, IDispatchMessages> _resolvedDispatchers = new ConcurrentDictionary<Type, IDispatchMessages>(1, 1);

        public MessageDispatcherProvider(IEnumerable<IDispatchMessages> providers)
        {
            _ = providers ?? throw new ArgumentNullException(nameof(providers), $"Enumerable of {nameof(IDispatchMessages)} cannot be null");

            foreach (var prov in providers)
            {
                if (prov.DispatchType is null)
                {
                    throw new ArgumentNullException(nameof(prov.DispatchType), $"A non-null dispatch type is required");
                }

                _dispatchers[prov.DispatchType] = prov;
            }
        }

        ///<inheritdoc/>
        public IDispatchMessages GetDispatcher<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] TMessage>() where TMessage : IMessage
        {
            if (_dispatchers.TryGetValue(typeof(TMessage), out var self))
            {
                return self;
            }

            if (_resolvedDispatchers.TryGetValue(typeof(TMessage), out var resolved))
            {
                return resolved;
            }

            if (TryGetDispatcherByImplementedInterface(ImplementedInterfaces<TMessage>.All, out var dispatcher))
            {
                _resolvedDispatchers[typeof(TMessage)] = dispatcher;
                return dispatcher;
            }

            throw new KeyNotFoundException($"No {typeof(IDispatchMessages).Name} exists for type '{typeof(TMessage).Name}'.");
        }

        internal virtual bool TryGetDispatcherByImplementedInterface(Type[] implementedInterfaces, out IDispatchMessages dispatcher)
        {
            foreach (var i in implementedInterfaces)
            {
                if (_dispatchers.TryGetValue(i, out dispatcher))
                {
                    return true;
                }
            }

            dispatcher = null;
            return false;
        }

        // INVARIANT: this process-wide cache holds only the message type's interfaces, in GetInterfaces order, and
        // never a dispatcher or a matched dispatch type. Each provider walks the list against its own _dispatchers,
        // so providers with different dispatcher sets select independently. Pinned by
        // MustSelectFromEachProvidersOwnDispatchersWhenProvidersShareAMessageType; caching the dispatch type the
        // first provider matched turns it red.
        private static class ImplementedInterfaces<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] TMessage>
        {
            internal static readonly Type[] All = typeof(TMessage).GetInterfaces();
        }
    }
}
