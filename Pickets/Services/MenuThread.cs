using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Pickets.Services
{
    /// <summary>
    /// The thread Windows' item menu lives on. Building that menu runs other programs' plug-ins inside
    /// Pickets (issue #48), and one that waits for its own service for good would otherwise take every
    /// fence with it. Here it only takes this thread: whoever asked hears so after
    /// <see cref="_patience"/>, and until the plug-in is back nobody waits for it again.
    /// </summary>
    internal sealed class MenuThread
    {
        internal enum Outcome
        {
            /// <summary>The menu opened.</summary>
            Shown,
            /// <summary>It can't be built, or not in time: show another one.</summary>
            NotShown,
            /// <summary>A newer menu was asked for meanwhile: show nothing.</summary>
            Dropped
        }

        private sealed class Request
        {
            private readonly TaskCompletionSource<Outcome> _outcome = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public Task<Outcome> Outcome => _outcome.Task;
            public bool Settle(Outcome outcome) => _outcome.TrySetResult(outcome);
            public volatile bool Finished;
        }

        private readonly TimeSpan _patience;
        private readonly Lazy<Task<Dispatcher>> _dispatcher;
        private Request? _last;
        private volatile Request? _stuck;

        public MenuThread(TimeSpan patience, Action? onStart = null)
        {
            _patience = patience;
            _dispatcher = new(() =>
            {
                var started = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
                var thread = new Thread(() =>
                {
                    onStart?.Invoke();
                    started.SetResult(Dispatcher.CurrentDispatcher);
                    Dispatcher.Run(); // windows a menu entry opens (Properties) need their messages
                })
                { IsBackground = true, Name = "Pickets menu" };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                return started.Task;
            });
        }

        /// <summary>A menu took too long, raised once each time on a thread-pool thread.</summary>
        public event Action? GaveUp;

        /// <summary>Runs <paramref name="work"/> on the menu thread. It calls the function it gets right
        /// before the menu opens, and opens nothing when that says false: too late, or not wanted any more.</summary>
        public async Task<Outcome> Show(Action<Func<bool>> work)
        {
            var request = new Request();
            Interlocked.Exchange(ref _last, request)?.Settle(Outcome.Dropped);
            if (_stuck is { Finished: false }) return Outcome.NotShown;

            _ = Start();
            if (await Task.WhenAny(request.Outcome, Task.Delay(_patience)).ConfigureAwait(false) != request.Outcome
                && request.Settle(Outcome.NotShown))
            {
                _stuck = request;
                GaveUp?.Invoke();
            }
            return await request.Outcome.ConfigureAwait(false);

            async Task Start()
            {
                var dispatcher = await _dispatcher.Value.ConfigureAwait(false);
                _ = dispatcher.BeginInvoke(() =>
                {
                    try { if (!request.Outcome.IsCompleted) work(() => request.Settle(Outcome.Shown)); }
                    catch (Exception ex) { (System.Windows.Application.Current as App)?.SafeLog("Shell context menu", ex); }
                    finally
                    {
                        request.Finished = true;
                        request.Settle(Outcome.NotShown);
                    }
                });
            }
        }
    }
}
