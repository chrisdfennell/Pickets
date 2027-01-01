using System;
using System.Threading;

namespace Pickets.Services
{
    /// <summary>
    /// Notices from its own thread that Pickets' windows have stopped responding, so the desktop icons
    /// can come back even though nobody can click anything in Pickets (issue #48). It asks the UI
    /// thread for a sign of life and counts the looks without one, not the time, so a PC that slept in
    /// between isn't taken for a freeze.
    /// </summary>
    internal sealed class FreezeWatch : IDisposable
    {
        internal const int LooksUntilFrozen = 6; // every 5 seconds: 30 seconds
        internal static readonly TimeSpan LookEvery = TimeSpan.FromSeconds(5);

        private readonly Action<Action> _askUi;
        private readonly Action _frozen, _back;
        private readonly object _gate = new();
        private System.Threading.Timer? _timer;
        private volatile bool _answered = true;
        private int _missed;
        private bool _isFrozen;

        /// <param name="askUi">Queues an action on the UI thread, behind the clicks and keys waiting there.</param>
        public FreezeWatch(Action<Action> askUi, Action frozen, Action back)
        {
            _askUi = askUi;
            _frozen = frozen;
            _back = back;
        }

        public void Start() => _timer ??= new System.Threading.Timer(_ => Look(), null, LookEvery, LookEvery);

        internal void Look()
        {
            lock (_gate)
            {
                if (_answered)
                {
                    _missed = 0;
                    if (_isFrozen)
                    {
                        _isFrozen = false;
                        _back();
                    }
                    _answered = false;
                    _askUi(() => _answered = true);
                }
                else if (++_missed == LooksUntilFrozen)
                {
                    _isFrozen = true;
                    _frozen();
                }
            }
        }

        public void Dispose()
        {
            _timer?.Dispose();
            _timer = null;
        }
    }
}
