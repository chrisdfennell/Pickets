using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Threading;
using Pickets.Services;
using Xunit;
using Xunit.Abstractions;

namespace Pickets.UiTests.ItemFindSpecs
{
    /// <summary>Issue #48: about 115 desktop items (the user's and the Public Desktop) put into six fences.
    /// Stand-in folders and shortcuts only, never the real desktop.</summary>
    public class ManyItemsUiTests
    {
        private readonly ITestOutputHelper _out;
        public ManyItemsUiTests(ITestOutputHelper output) => _out = output;

        /// <summary>115 shortcuts in two stand-in desktop folders.</summary>
        private static List<string> ManyItems()
        {
            string user = Ui.TempFolder(), common = Ui.TempFolder();
            var target = Path.Combine(Environment.SystemDirectory, "notepad.exe");
            var items = new List<string>();
            for (int i = 0; i < 115; i++)
            {
                var link = Path.Combine(i < 80 ? user : common, $"Item {i:000}.lnk");
                ShellLink.CreateShortcut(link, target);
                items.Add(link);
            }
            return items;
        }

        [Fact]
        public void Sorting_115_items_into_six_fences_keeps_Pickets_responsive()
        {
            Spec.Run(() =>
            {
                var items = ManyItems();
                var hub = new Hub();
                var desktop = hub.Add(Spec.Model("Desktop"));
                desktop.AddItems(items);
                Ui.Pump(3000); // its icons

                var targets = Enumerable.Range(1, 6).Select(i => hub.Add(Spec.Model("Fence " + i, 100 + i * 60))).ToList();
                Ui.Pump(500);

                int threads() { using var p = Process.GetCurrentProcess(); return p.Threads.Count; }
                int before = threads(), peak = before;
                var sampling = true;
                var sampler = new Thread(() => { while (Volatile.Read(ref sampling)) { peak = Math.Max(peak, threads()); Thread.Sleep(15); } }) { IsBackground = true };
                sampler.Start();

                int redraws = 0;
                desktop.ItemsSource.CollectionChanged += (_, e) =>
                {
                    if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset) redraws++;
                };

                var watch = Stopwatch.StartNew();
                for (int i = 0; i < 6; i++)
                    hub.Call("AssignItemsToFence", targets[i], items.Where((_, n) => n % 6 == i).ToList());
                var moving = watch.ElapsedMilliseconds;

                // How long a click would wait now: input runs below normal work on the UI thread.
                bool answered = false;
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Input, () => answered = true);
                Ui.WaitUntil(() => answered, 60000);
                var click = watch.ElapsedMilliseconds - moving;
                Ui.WaitUntil(() => targets.All(t => t.ItemsSource.All(x => x.Icon != null)), 60000);
                var icons = watch.ElapsedMilliseconds;
                Volatile.Write(ref sampling, false);
                sampler.Join();

                _out.WriteLine($"moving {moving} ms, a click waits {click} ms, all icons after {icons} ms, " +
                               $"redraws of the old fence {redraws}, extra threads at the peak {peak - before}");
                Assert.True(targets.Sum(t => t.OwnedItemPaths.Count) == 115 && desktop.OwnedItemPaths.Count == 0, "every item moved");
                Assert.True(redraws <= 6, $"ITEM-138 a fence losing many items at once is redrawn once per move, not {redraws} times");
                Assert.True(peak - before <= 12, $"ITEM-136 icons load on three threads, not {peak - before} more");
            });
        }
    }
}
