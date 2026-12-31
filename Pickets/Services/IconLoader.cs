using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Pickets.Services
{
    /// <summary>
    /// Loads the icons of every fence on at most three background threads, off the UI thread. Windows
    /// asks other programs' plug-ins for icons and thumbnails, and any of them can be slow or never
    /// answer. A fence that asks again drops what's left of its earlier list, so moving many items
    /// doesn't load the same icons over and over; an item that takes too long is given up and the
    /// rest carry on. STA threads: the shell's shortcut and icon objects need them.
    /// </summary>
    internal sealed class IconLoader
    {
        public static readonly IconLoader Shared = CreateShared();

        private static IconLoader CreateShared()
        {
            var loader = new IconLoader(TimeSpan.FromSeconds(2));
            loader.GaveUp += path => (System.Windows.Application.Current as App)?.SafeLog("Icon",
                new TimeoutException("Windows didn't give an icon for this item within 10 seconds: " + path));
            return loader;
        }

        internal const int MaxThreads = 3;
        /// <summary>An item is given up after this many looks (every two seconds: about 10 seconds).</summary>
        internal const int MaxLooks = 5;
        /// <summary>Threads stuck for good can pile up and can't be ended, so only this many are replaced.</summary>
        internal const int MaxStuck = 3;

        private sealed class Job
        {
            public required object Owner;
            public required Queue<FenceItem> Items;
            public required Action<FenceItem> Load;
        }

        private sealed class Worker
        {
            public string? Path; // the item being loaded
            public int Looks;
        }

        private readonly object _gate = new();
        private readonly List<Job> _jobs = new();
        private readonly HashSet<Worker> _workers = new();
        private readonly HashSet<string> _stuckPaths = new(StringComparer.OrdinalIgnoreCase);
        private readonly TimeSpan _lookEvery;
        private readonly System.Threading.Timer _watch;
        private int _stuck;

        public IconLoader(TimeSpan lookEvery)
        {
            _lookEvery = lookEvery;
            _watch = new System.Threading.Timer(_ => Look());
        }

        /// <summary>An item was given up (its path), raised on a thread-pool thread.</summary>
        public event Action<string>? GaveUp;

        internal int Threads { get { lock (_gate) return _workers.Count; } }

        /// <summary>Load these items for <paramref name="owner"/>, instead of what's left of the list it asked for before.</summary>
        public void Load(object owner, IEnumerable<FenceItem> items, Action<FenceItem> load)
        {
            lock (_gate)
            {
                _jobs.RemoveAll(j => ReferenceEquals(j.Owner, owner));
                var wanted = new Queue<FenceItem>(items.Where(i => !_stuckPaths.Contains(i.Path)));
                if (wanted.Count == 0) return;
                _jobs.Add(new Job { Owner = owner, Items = wanted, Load = load });
                StartThreads();
            }
        }

        // In the lock. Threads end when there's nothing left to load, so an idle Pickets has none.
        private void StartThreads()
        {
            int waiting = _jobs.Sum(j => j.Items.Count);
            while (_workers.Count < Math.Min(MaxThreads, waiting) && _stuck < MaxStuck)
            {
                var worker = new Worker();
                _workers.Add(worker);
                var thread = new Thread(() => Run(worker)) { IsBackground = true, Name = "Pickets icons" };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
            }
            if (_workers.Count > 0) _watch.Change(_lookEvery, _lookEvery);
        }

        private void Run(Worker worker)
        {
            while (Next(worker) is { } next)
            {
                try { next.Load(next.Item); }
                catch { /* that tile keeps no icon */ }
            }
        }

        private (FenceItem Item, Action<FenceItem> Load)? Next(Worker worker)
        {
            lock (_gate)
            {
                worker.Path = null;
                worker.Looks = 0;
                if (!_workers.Contains(worker)) return null; // given up on, and back after all
                while (_jobs.Count > 0)
                {
                    // The fences take turns, so a folder with thousands of files doesn't hold up the rest.
                    var job = _jobs[0];
                    _jobs.RemoveAt(0);
                    var item = job.Items.Dequeue();
                    if (job.Items.Count > 0) _jobs.Add(job);
                    if (_stuckPaths.Contains(item.Path)) continue;
                    worker.Path = item.Path;
                    return (item, job.Load);
                }
                _workers.Remove(worker);
                if (_workers.Count == 0) _watch.Change(Timeout.Infinite, Timeout.Infinite);
                return null;
            }
        }

        // Counts looks rather than time, so a PC that slept in between gives nothing up.
        private void Look()
        {
            var gaveUp = new List<string>();
            lock (_gate)
            {
                foreach (var w in _workers.ToList())
                {
                    if (w.Path == null || ++w.Looks < MaxLooks) continue;
                    _workers.Remove(w);
                    _stuck++;
                    _stuckPaths.Add(w.Path);
                    gaveUp.Add(w.Path);
                }
                if (gaveUp.Count > 0) StartThreads();
                if (_workers.Count == 0) _watch.Change(Timeout.Infinite, Timeout.Infinite);
            }
            foreach (var path in gaveUp) GaveUp?.Invoke(path);
        }
    }
}
