using Microsoft.Extensions.Logging;
using System;

namespace Chatter.MessageBrokers.Reliability.Cosmos.Diagnostics
{
    /// <summary>
    /// The module's ONLY handle on the application-supplied logging sink: an optional <see cref="ILogger"/> that can
    /// never escape into the caller's control flow. Every relay type holds THIS instead of an <see cref="ILogger"/>,
    /// so an unguarded optional-sink log call is not reachable from the relay at all.
    /// </summary>
    /// <remarks>
    /// WHY A TYPE AND NOT A TRY/CATCH PER CALL SITE. A logging provider is an OPTIONAL, application-supplied sink, and
    /// this module invokes it on paths whose whole purpose is to preserve or emit something LOAD-BEARING: the
    /// start-failure cleanup that must rethrow the ORIGINAL start failure, and the #361 always-on change-feed-fault
    /// report that is the only channel a meter-less application has. A faulty sink that throws out of one of those
    /// calls REPLACES the essential thing with the optional thing's failure. Guarding each call site individually
    /// completes the known set and leaves the next call site to be found by the next reviewer; holding the sink
    /// through this type instead means the relay owns no raw <see cref="ILogger"/> field to misuse, so the unguarded
    /// form is unrepresentable rather than merely absent.
    /// INVARIANT: <see cref="Write{TArgs}"/> never throws. A sink fault is swallowed — it is never re-reported through
    /// the sink that just faulted, which could only fault again. Observability may never break delivery, and may never
    /// decide which exception a caller observes. Pinned by the WhenTheLoggingSinkIsBroken.MustSwallowASinkThrowOn*
    /// tests, which go red when the try/catch is removed.
    /// INVARIANT: the sink is OPTIONAL. A null logger is a silent no-op, and the null check happens BEFORE the log
    /// method runs, so an application that wired no logger pays one reference comparison and, with a static lambda
    /// and a value-tuple, allocates nothing (the same off-cost the diagnostics guards keep, ADR-0010 R1). Pinned by
    /// WhenWritingThroughAGeneratedLogMethod.MustNotInvokeTheWriterWhenNoLoggerWasSupplied, which goes red when the
    /// null check is removed; no test pins the absence of allocation.
    /// INVARIANT: logging goes through <see cref="Write{TArgs}"/> with a source-generated log method — never string
    /// interpolation, which would render the message before the level is checked. No test pins the absence of
    /// interpolation.
    /// This type changes NOTHING about WHAT is logged: same level, same template, same arguments, same exception.
    /// </remarks>
    internal readonly struct GuardedRelayLog
    {
        private readonly ILogger _logger;

        internal GuardedRelayLog(ILogger logger) => _logger = logger;

        /// <summary>Hands the sink to <paramref name="write"/>, normally a source-generated log method.</summary>
        /// <remarks>
        /// INVARIANT: <paramref name="write"/> runs inside the swallow, and is not
        /// invoked without a logger. Pinned by WhenWritingThroughAGeneratedLogMethod.MustSwallowASinkThrow, which
        /// goes red when the try/catch is removed, and MustNotInvokeTheWriterWhenNoLoggerWasSupplied, which goes red
        /// when the null check is removed. Pass a static lambda and a value-tuple so the null-logger path allocates
        /// nothing.
        /// </remarks>
        internal void Write<TArgs>(Action<ILogger, TArgs> write, TArgs args)
        {
            ILogger logger = _logger;
            if (logger is null)
            {
                return;
            }

            try
            {
                write(logger, args);
            }
            catch (Exception)
            {
                // Swallowed, and deliberately not re-reported: the sink that just faulted is the only one there is.
            }
        }
    }
}
