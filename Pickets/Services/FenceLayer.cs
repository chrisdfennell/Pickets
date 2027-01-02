using System;
using System.Collections.Generic;
using System.Linq;

namespace Pickets.Services
{
    /// <summary>What kind of window is in front. None: Windows is between two windows.</summary>
    internal enum FrontWindow { None, App, Desktop, Fence }

    /// <summary>What <see cref="FenceLayer"/> reads and moves; a test pretends one.</summary>
    internal interface IFenceScreen
    {
        FrontWindow Front();
        /// <summary>Every shown fence, top first.</summary>
        IReadOnlyList<IntPtr> Fences();
        bool IsOnTop(IntPtr fence);
        /// <summary>The user wants this one above app windows: fences in front, the search, finding a fence.</summary>
        bool IsAskedFor(IntPtr fence);
        bool DesktopIsAbove(ICollection<IntPtr> fences);
        /// <summary>An app window is above the desktop window: the desktop isn't (or no longer) shown.</summary>
        bool AppIsAboveDesktop();
        /// <summary>This fence, not on top, is above an app window all the same.</summary>
        bool IsAboveApp(IntPtr fence);
        void PutOnTop(IntPtr fence);
        void PutBack(IntPtr fence);
        void Log(string what, Exception? error);
    }

    /// <summary>
    /// The one place that decides whether fences are above app windows, from what is on the screen now and
    /// not from what was done before, and applies it to every shown fence. A fence that isn't where it
    /// belongs, for whatever reason, is moved at the next look.
    /// </summary>
    internal sealed class FenceLayer
    {
        /// <summary>Looks after a change (DESK-102), and how many may fail before it's logged (DESK-109).</summary>
        public const int Looks = 8;

        private readonly IFenceScreen _screen;
        private bool _looking, _logged;
        private int _failed;

        public FenceLayer(IFenceScreen screen) => _screen = screen;

        /// <summary>Fences are up because the desktop is shown (Win+D).</summary>
        public bool Lifted { get; private set; }

        public void Reset() => Lifted = false;

        /// <summary>Decides and applies. True when nothing had to be moved; false: look again soon.</summary>
        public bool Look()
        {
            if (_looking) return false; // moving a window can bring us back here
            _looking = true;
            try
            {
                Decide();
                bool right = Apply();
                // An app that came forward while the fences went up.
                if (Lifted && _screen.Front() == FrontWindow.App)
                {
                    Decide();
                    Apply();
                    right = false;
                }
                return right;
            }
            catch (Exception ex)
            {
                Failed("Checking which fences are above app windows", ex);
                return false;
            }
            finally { _looking = false; }
        }

        private void Decide()
        {
            var front = _screen.Front();
            if (front == FrontWindow.App) Lifted = false;
            // The windows are back, but none of them came to the front (DESK-117).
            else if (Lifted) Lifted = !_screen.AppIsAboveDesktop();
            else if (front != FrontWindow.None)
            {
                // One already on top is above the shown desktop anyway and says nothing about it.
                var low = _screen.Fences().Where(f => !_screen.IsOnTop(f)).ToList();
                Lifted = low.Count > 0 && _screen.DesktopIsAbove(low) && !_screen.AppIsAboveDesktop();
            }
        }

        private bool BelongsOnTop(IntPtr fence) => Lifted || _screen.IsAskedFor(fence);

        /// <summary>Moves the shown fences that aren't where they belong and checks that it took. True when
        /// there were none.</summary>
        public bool Apply()
        {
            var fences = _screen.Fences();
            var wrong = fences.Where(IsWrong).ToList();
            if (wrong.Count == 0) { _failed = 0; _logged = false; return true; }

            // Up lowest first and back highest first: they keep their order.
            foreach (var f in wrong.Where(BelongsOnTop).Reverse()) Try(() => _screen.PutOnTop(f));
            foreach (var f in wrong.Where(f => !BelongsOnTop(f))) Try(() => _screen.PutBack(f));

            int left = wrong.Count(IsWrong);
            if (left == 0) _failed = 0;
            else if (++_failed >= Looks)
                Failed($"{left} of {fences.Count} fences couldn't be put {(Lifted ? "above the shown desktop" : "in their place behind or above app windows")}", null);
            return false;
        }

        private bool IsWrong(IntPtr fence)
        {
            bool up = BelongsOnTop(fence);
            return _screen.IsOnTop(fence) != up || (!up && _screen.IsAboveApp(fence));
        }

        /// <summary>One fence that was just shown or clicked, which Windows raised.</summary>
        public void Place(IntPtr fence)
        {
            if (fence == IntPtr.Zero) return; // no window yet, or not anymore
            if (!BelongsOnTop(fence)) Try(() => _screen.PutBack(fence));
            else if (!_screen.IsOnTop(fence)) Try(() => _screen.PutOnTop(fence));
        }

        /// <summary>Lifts these windows (top first), keeping their order.</summary>
        public void Lift(IEnumerable<IntPtr> windows)
        {
            Lifted = true;
            foreach (var w in windows.Reverse()) Try(() => _screen.PutOnTop(w));
        }

        // One fence that fails must not leave the others where they are.
        private void Try(Action move)
        {
            try { move(); }
            catch (Exception ex) { Failed("Moving a fence above or behind app windows", ex); }
        }

        private void Failed(string what, Exception? error)
        {
            if (_logged) return; // once, until all is well again
            _logged = true;
            _screen.Log(what, error);
        }
    }
}
