using System;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Pickets.Services
{
    /// <summary>
    /// When Windows' own desktop icons are hidden and when they come back (DESK-010 to DESK-018). Lives
    /// on the UI thread and never waits there for Explorer, except when quitting, and then not for long.
    /// The hiding itself is in <see cref="DesktopIcons"/>, run on the Explorer worker.
    /// </summary>
    internal sealed class DesktopIconKeeper
    {
        internal static readonly TimeSpan LookEvery = TimeSpan.FromSeconds(2);
        internal static readonly TimeSpan QuitLimit = TimeSpan.FromSeconds(3);

        private readonly DesktopIcons _icons;
        private readonly SerialWorker _explorer;
        private readonly Action<string, Exception> _log;
        private Action<bool>? _saveNote;
        private DispatcherTimer? _timer;
        private FreezeWatch? _freeze;
        private bool _undecided, _firstTime, _busy;

        public DesktopIconKeeper(DesktopIcons icons, SerialWorker explorer, Action<string, Exception> log)
        {
            _icons = icons;
            _explorer = explorer;
            _log = log;
        }

        /// <summary>True while Pickets hides the icons (or ended without putting them back), false once
        /// they were put back or were never Pickets' to hide; null from versions without this note.</summary>
        public bool? HiddenByPickets { get; private set; }

        /// <summary>The note in config.json, and how to save it.</summary>
        public void Start(bool? hiddenByPickets, Action<bool> saveNote)
        {
            HiddenByPickets = hiddenByPickets;
            _saveNote = saveNote;
        }

        /// <summary>Pickets has the desktop: hide the icons, unless their owner keeps them off anyway.</summary>
        /// <param name="firstTime">It takes the desktop over only now.</param>
        public Task TakeOver(bool firstTime)
        {
            _undecided = true;
            _firstTime = firstTime;
            KeepWatch();
            return Look();
        }

        /// <summary>What the timer does: hide the icons as soon as Explorer can be asked, and again when
        /// it restarts. It runs on the UI thread, so a frozen Pickets doesn't hide them anew.</summary>
        internal async Task Look()
        {
            if (_busy) return;
            _busy = true;
            try
            {
                if (!_undecided)
                {
                    await Ask(() => { _icons.KeepHidden(); return true; });
                    return;
                }
                bool? note = HiddenByPickets;
                bool firstTime = _firstTime;
                var ours = await Ask(() => _icons.Prepare(note, firstTime));
                if (ours == null || !_undecided) return; // no answer yet, or no longer wanted
                _undecided = false;
                SaveNote(ours.Value); // before hiding: whatever happens next, the next start knows
                if (ours.Value) await Ask(() => { _icons.Hide(); return true; });
            }
            finally { _busy = false; }
        }

        /// <summary>"Show desktop icons" / "Toggle Desktop Icons" and the double-click.</summary>
        public async Task Toggle()
        {
            _undecided = false;
            if (_icons.Visible)
            {
                SaveNote(true);
                KeepWatch();
                await Ask(() => { _icons.Hide(); return true; });
            }
            else await Ask(() => _icons.PutBack());
        }

        /// <summary>The desktop is given back (Delete all fences): show the icons Pickets hid.</summary>
        public async Task GiveDesktopBack()
        {
            _undecided = false;
            if (HiddenByPickets == false) return;
            if (await Ask(() => _icons.PutBack()) && !_undecided) SaveNote(false);
        }

        /// <summary>Quitting, in any way that still runs code: show the icons Pickets hid. True once they
        /// show. When Explorer doesn't answer in time, it is left a request it handles when it can.</summary>
        public bool PutBackOnExit(bool takenOver)
        {
            // Quitting before Explorer could be asked the first time: nothing was hidden.
            bool nothingHidden = _undecided && _firstTime && HiddenByPickets != true;
            _undecided = false;
            _timer?.Stop();
            _freeze?.Dispose();
            if (nothingHidden || !(HiddenByPickets ?? takenOver)) return true;
            bool back = false;
            try
            {
                var asked = _explorer.TryRun(() => _icons.PutBack());
                back = asked.Wait(QuitLimit) && asked.Result is { Done: true, Value: true };
            }
            catch (Exception ex) { _log("Desktop icons", ex); }
            if (back) HiddenByPickets = false;
            else _icons.ShowWithoutWaiting();
            return back;
        }

        private void SaveNote(bool hidden)
        {
            if (HiddenByPickets == hidden) return;
            HiddenByPickets = hidden;
            _saveNote?.Invoke(hidden);
        }

        private void KeepWatch()
        {
            if (_timer != null) return;
            _timer = new DispatcherTimer { Interval = LookEvery };
            _timer.Tick += (_, __) => _ = Look();
            _timer.Start();

            var ui = Dispatcher.CurrentDispatcher;
            _freeze = new FreezeWatch(alive => ui.BeginInvoke(DispatcherPriority.Input, alive), Frozen, Unfrozen);
            _freeze.Start();
        }

        // Both on the watch's own thread.
        internal void Frozen()
        {
            if (!_icons.WantsHidden) return;
            _log("Desktop icons", new TimeoutException("Pickets stopped responding, so the desktop icons are shown until it responds again."));
            _icons.ShowWithoutWaiting();
        }

        internal void Unfrozen()
        {
            if (_icons.WantsHidden) _ = Ask(() => { if (_icons.WantsHidden) _icons.Hide(); return true; });
        }

        // The answer, or its default when Explorer gives none in time.
        private async Task<T?> Ask<T>(Func<T> work)
        {
            try
            {
                var (done, value) = await _explorer.TryRun(work);
                return done ? value : default;
            }
            catch (Exception ex)
            {
                _log("Desktop icons", ex);
                return default;
            }
        }
    }
}
