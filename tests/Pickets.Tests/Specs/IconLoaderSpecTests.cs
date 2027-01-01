using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>docs/specs/items.md, ITEM-136, ITEM-137 and ITEM-152: icons load without flooding Windows, and one
    /// that never comes holds up nothing.</summary>
    public class IconLoaderSpecTests
    {
        private static List<FenceItem> Items(string name, int count) =>
            Enumerable.Range(0, count).Select(i => new FenceItem { Path = $@"C:\Stand-in\{name}{i}.lnk" }).ToList();

        private static bool Until(Func<bool> condition, int ms = 10000)
        {
            var watch = Stopwatch.StartNew();
            while (!condition())
            {
                if (watch.ElapsedMilliseconds > ms) return false;
                Thread.Sleep(5);
            }
            return true;
        }

        [Fact]
        public void Asking_115_times_loads_the_icons_once_on_three_threads()
        {
            var loader = new IconLoader(TimeSpan.FromSeconds(2));
            var owner = new object();
            var items = Items("a", 115);
            int now = 0, peak = 0;
            var loaded = new ConcurrentBag<string>();
            void Load(FenceItem i)
            {
                int n = Interlocked.Increment(ref now);
                lock (loaded) peak = Math.Max(peak, n);
                Thread.Sleep(2);
                loaded.Add(i.Path);
                Interlocked.Decrement(ref now);
            }
            for (int i = 0; i < 115; i++) loader.Load(owner, items, Load); // a fence redrawn for each item
            Assert.True(Until(() => loader.Threads == 0), "ITEM-136 the threads end when there's nothing left");
            Assert.True(peak <= 3, $"ITEM-136 at most three at a time, not {peak}");
            Assert.True(items.All(i => loaded.Contains(i.Path)), "ITEM-136 every icon is loaded");
            Assert.True(loaded.Count < 115 * 5, $"ITEM-136 a new list replaces the old one ({loaded.Count} loads, not {115 * 115})");
        }

        [Fact]
        public void The_fences_take_turns()
        {
            var loader = new IconLoader(TimeSpan.FromSeconds(2));
            var order = new ConcurrentQueue<string>();
            using var go = new ManualResetEventSlim();
            void Load(FenceItem i) { go.Wait(); order.Enqueue(i.Path); Thread.Sleep(1); }
            loader.Load(new object(), Items("big", 300), Load);
            loader.Load(new object(), Items("small", 3), Load);
            go.Set();
            Assert.True(Until(() => loader.Threads == 0));
            Assert.True(order.ToList().FindLastIndex(p => p.Contains("small")) < 60, "ITEM-136 a big folder doesn't hold up a small fence");
        }

        [Fact]
        public void An_icon_that_never_comes_is_given_up_and_the_rest_load()
        {
            var loader = new IconLoader(TimeSpan.FromMilliseconds(40));
            var gaveUp = new ConcurrentBag<string>();
            loader.GaveUp += gaveUp.Add;
            using var never = new ManualResetEventSlim();
            var items = Items("a", 30);
            var stuck = items[4].Path;
            var loaded = new ConcurrentBag<string>();
            var threads = new ConcurrentDictionary<int, bool>();
            void Load(FenceItem i)
            {
                threads[Environment.CurrentManagedThreadId] = true;
                if (i.Path == stuck) never.Wait();
                loaded.Add(i.Path);
            }
            try
            {
                loader.Load(this, items, Load);
                Assert.True(Until(() => gaveUp.Count == 1 && loader.Threads == 0), "ITEM-137 the stuck one is given up");
                // ITEM-137 the other icons still load
                Assert.Equal(29, loaded.Distinct().Count());
                Assert.Equal(stuck, gaveUp.Single()); // ITEM-137 its path goes to the log

                loader.Load(this, items, Load);
                Assert.True(Until(() => loader.Threads == 0) && gaveUp.Count == 1, "ITEM-137 it isn't tried again");
                Assert.Equal(58, loaded.Count);

                // Two more stuck ones, and no new threads are started for icons.
                foreach (var n in new[] { 1, 2 })
                {
                    stuck = items[n].Path;
                    loader.Load(this, new[] { items[n] }, Load);
                    Assert.True(Until(() => gaveUp.Count == n + 1));
                }
                int before = loaded.Count;
                loader.Load(this, new[] { items[20] }, Load);
                Assert.True(loader.Threads == 0 && loaded.Count == before, "ITEM-137 after three no new threads are started");
                // ITEM-137 about 10 seconds: five looks, two seconds apart
                Assert.Equal(5, IconLoader.MaxLooks);
            }
            finally { never.Set(); }
        }

        [Fact]
        public async Task A_worker_that_recovers_works_again_and_skips_what_came_too_late()
        {
            var worker = new SerialWorker("test", TimeSpan.FromMilliseconds(1500), recovers: true);
            using var gate = new ManualResetEventSlim();
            bool lateRan = false;
            var stuck = worker.TryRun(() => { gate.Wait(); return 1; });
            var late = worker.TryRun(() => lateRan = true);
            Assert.False((await stuck).Done || (await late).Done);
            Assert.True(worker.Stalled);
            gate.Set();
            Assert.True(Until(() => !worker.Stalled), "ITEM-152 it recovers when the stuck item comes back");
            // ITEM-152 and works again
            Assert.Equal((true, 7), await worker.TryRun(() => 7));
            Assert.False(lateRan, "ITEM-152 work whose caller had given up never runs");
        }
    }
}
