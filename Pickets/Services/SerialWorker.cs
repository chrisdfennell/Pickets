using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Pickets.Services
{
    /// <summary>
    /// Runs work one item at a time on its own background thread, and gives up on it once an item
    /// takes longer than <see cref="Timeout"/>: for good, or (with recovers) until that item comes
    /// back after all. For Windows calls that can block forever: performance counters load other
    /// programs' plug-ins into Pickets, and one waiting on a service that never answers can leave
    /// the call stuck in the kernel, where nothing can end it. The caller is never held up past the
    /// timeout, and nothing more is queued behind it.
    /// </summary>
    internal sealed class SerialWorker
    {
        private readonly BlockingCollection<Action> _queue = new();
        private readonly bool _recovers;
        private int _stalled;

        public SerialWorker(string name, TimeSpan timeout, bool recovers = false)
        {
            Timeout = timeout;
            _recovers = recovers;
            var thread = new Thread(() =>
            {
                foreach (var work in _queue.GetConsumingEnumerable()) work();
            })
            { IsBackground = true, Name = name };
            thread.Start();
        }

        /// <summary>How long one item (with any wait behind the one before it) may take.</summary>
        public TimeSpan Timeout { get; }

        /// <summary>An item took too long, so nothing runs here any more (or not until it's back).</summary>
        public bool Stalled => Volatile.Read(ref _stalled) != 0;

        /// <summary>Raised on a thread-pool thread each time an item takes too long: once, unless the
        /// worker recovers.</summary>
        public event Action? HasStalled;

        /// <summary>Runs <paramref name="work"/> on the worker's thread. Done is false (and the work
        /// may never run) when the worker is stalled, or stalls now. Exceptions come back here.</summary>
        public async Task<(bool Done, T Value)> TryRun<T>(Func<T> work)
        {
            if (Stalled) return (false, default!);
            var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            int abandoned = 0;
            _queue.Add(() =>
            {
                // Its caller gave up while it waited its turn: too late to do it now.
                if (Volatile.Read(ref abandoned) == 0)
                {
                    try { result.TrySetResult(work()); }
                    catch (Exception ex) { result.TrySetException(ex); }
                }
                if (_recovers && _queue.Count == 0) Volatile.Write(ref _stalled, 0);
            });
            if (await Task.WhenAny(result.Task, Task.Delay(Timeout)).ConfigureAwait(false) == result.Task)
                return (true, await result.Task.ConfigureAwait(false));
            Volatile.Write(ref abandoned, 1);
            if (Interlocked.Exchange(ref _stalled, 1) == 0) HasStalled?.Invoke();
            // It came back just as time ran out: nobody else would clear the stall.
            if (_recovers && result.Task.IsCompleted && _queue.Count == 0) Volatile.Write(ref _stalled, 0);
            return (false, default!);
        }
    }
}
