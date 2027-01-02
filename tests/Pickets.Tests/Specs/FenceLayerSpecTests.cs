using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Pickets.Services;
using Xunit;

namespace Pickets.Tests.Specs
{
    /// <summary>docs/specs/desktop.md (DESK-): when fences are above app windows. The decision runs against a
    /// pretend screen; the two z-order traps of Windows are checked on tiny windows of our own, off screen.</summary>
    public class FenceLayerSpecTests
    {
        private static readonly IntPtr A = new(1), B = new(2), C = new(3), D = new(4);

        /// <summary>A pretend screen with four fences, all in the desktop layer.</summary>
        private sealed class FakeScreen : IFenceScreen
        {
            public List<IntPtr> Order = new() { A, B, C, D }; // top first
            public HashSet<IntPtr> OnTop = new(), Asked = new();
            public FrontWindow InFront = FrontWindow.App;
            public bool DesktopShown;
            public bool AppAboveDesktop;
            public HashSet<IntPtr> AboveApp = new();
            public List<IntPtr> Moves = new();
            public List<string> Log = new();
            public Action<IntPtr>? BeforeMove;      // throw here: the move fails
            public Func<IntPtr, bool>? MoveSticks;  // false: Windows says yes, nothing happens

            public FrontWindow Front() => InFront;
            public IReadOnlyList<IntPtr> Fences() => Order.ToList();
            public bool IsOnTop(IntPtr fence) => OnTop.Contains(fence);
            public bool IsAskedFor(IntPtr fence) => Asked.Contains(fence);
            public bool DesktopIsAbove(ICollection<IntPtr> fences) => DesktopShown && !fences.Any(OnTop.Contains);
            public bool AppIsAboveDesktop() => AppAboveDesktop;
            public bool IsAboveApp(IntPtr fence) => AboveApp.Contains(fence);
            public void PutOnTop(IntPtr fence) => Move(fence, () => OnTop.Add(fence));
            public void PutBack(IntPtr fence) => Move(fence, () => { OnTop.Remove(fence); AboveApp.Remove(fence); });
            void IFenceScreen.Log(string what, Exception? error) => Log.Add(what);

            private void Move(IntPtr fence, Action move)
            {
                BeforeMove?.Invoke(fence);
                Moves.Add(fence);
                if (MoveSticks?.Invoke(fence) != false) move();
            }
        }

        private static (FakeScreen, FenceLayer) Lifted()
        {
            var s = new FakeScreen { InFront = FrontWindow.Desktop, DesktopShown = true };
            var layer = new FenceLayer(s);
            layer.Look();
            Assert.True(layer.Lifted && s.OnTop.Count == 4, "DESK-108 Show desktop lifts every shown fence");
            Assert.Equal(new[] { D, C, B, A }, s.Moves); // DESK-103 lowest first, so they keep their order
            s.Moves.Clear();
            return (s, layer);
        }

        [Fact]
        public void An_app_in_front_puts_every_fence_back()
        {
            var (s, layer) = Lifted();
            s.InFront = FrontWindow.Fence;
            Assert.True(layer.Look() && s.OnTop.Count == 4 && s.Moves.Count == 0, "DESK-104 clicking a fence keeps them up, untouched");
            s.InFront = FrontWindow.App;
            layer.Look();
            Assert.True(!layer.Lifted && s.OnTop.Count == 0, "DESK-107 an app in front: no fence above it");
            s.Moves.Clear();
            Assert.True(layer.Look() && s.Moves.Count == 0, "DESK-107 nothing is moved when all is well");
        }

        [Fact]
        public void One_fence_that_fails_does_not_leave_the_others_up_and_is_tried_again()
        {
            var (s, layer) = Lifted();
            s.InFront = FrontWindow.App;
            s.BeforeMove = h => { if (h == B) throw new InvalidOperationException("boom"); };
            Assert.False(layer.Look(), "DESK-107 not done yet: look again");
            Assert.Equal(new[] { B }, s.OnTop); // DESK-107 the others went back all the same
            Assert.True(s.Log.Count == 1, "DESK-109 the failure is logged");
            layer.Look();
            Assert.True(s.Log.Count == 1, "DESK-109 once, not at every look");
            s.BeforeMove = null;
            layer.Look();
            Assert.True(s.OnTop.Count == 0, "DESK-107 the next look puts the last one back");
        }

        [Fact]
        public void A_move_that_does_not_stick_is_noticed()
        {
            var (s, layer) = Lifted();
            s.InFront = FrontWindow.App;
            s.MoveSticks = h => h == D;
            for (int i = 1; i < FenceLayer.Looks; i++) Assert.False(layer.Look(), "DESK-107 still on top: look again");
            Assert.True(s.Log.Count == 0, "DESK-109 a moment's delay isn't an error");
            layer.Look();
            layer.Look();
            Assert.True(s.Log.Count == 1 && s.Log[0].Contains("3 of 4"), "DESK-109 one entry after 8 looks, saying how many");
            s.MoveSticks = null;
            layer.Look();
            Assert.True(s.OnTop.Count == 0 && layer.Look(), "DESK-107 put back as soon as Windows lets it");
        }

        [Fact]
        public void Strays_go_back_even_when_nothing_was_lifted()
        {
            var s = new FakeScreen { OnTop = { A, B, C } }; // three on top, one not, and nobody knows why
            var layer = new FenceLayer(s);
            layer.Look();
            Assert.True(s.OnTop.Count == 0, "DESK-107 whatever went wrong before, an app in front puts them back");
        }

        [Fact]
        public void Lifting_is_all_or_none()
        {
            var s = new FakeScreen { OnTop = { A }, InFront = FrontWindow.Desktop, DesktopShown = true };
            var layer = new FenceLayer(s);
            layer.Look();
            Assert.True(layer.Lifted && s.OnTop.Count == 4, "DESK-108 a stray one on top doesn't keep the others under the shown desktop");

            s.OnTop.Remove(C);
            layer.Look();
            Assert.True(s.OnTop.Count == 4, "DESK-108 one that dropped is lifted again");

            s = new FakeScreen { OnTop = { A }, InFront = FrontWindow.Desktop };
            layer = new FenceLayer(s);
            layer.Look();
            Assert.True(!layer.Lifted && s.OnTop.Count == 0, "DESK-101 DESK-108 a plain click on the desktop: none is up");
        }

        [Fact]
        public void An_app_that_comes_forward_during_the_lift_wins()
        {
            var s = new FakeScreen { InFront = FrontWindow.Desktop, DesktopShown = true };
            s.BeforeMove = h => { if (h == B) s.InFront = FrontWindow.App; };
            var layer = new FenceLayer(s);
            layer.Look();
            Assert.True(!layer.Lifted && s.OnTop.Count == 0, "DESK-107 no fence stays above the app that came forward meanwhile");
        }

        [Fact]
        public void No_window_in_front_changes_nothing()
        {
            var (s, layer) = Lifted();
            s.InFront = FrontWindow.None; // Windows is between two windows
            layer.Look();
            Assert.True(layer.Lifted && s.OnTop.Count == 4 && s.Moves.Count == 0, "DESK-104 only another window puts them back");
        }

        /// <summary>Click the far corner of the taskbar, click it again. The steps are those measured on
        /// Windows 11 (specs/069-show-desktop-corner/plan.md).</summary>
        [Fact]
        public void Show_desktop_clicked_twice_leaves_the_fences_behind_the_windows_that_come_back()
        {
            var s = new FakeScreen { InFront = FrontWindow.App };
            var layer = new FenceLayer(s);
            for (int round = 1; round <= 2; round++)
            {
                // First click: the taskbar is in front for a moment, then the desktop goes above everything.
                layer.Look();
                s.InFront = FrontWindow.Desktop;
                s.DesktopShown = true;
                layer.Look();
                Assert.True(layer.Lifted && s.OnTop.Count == 4, "DESK-100 DESK-108 first click: every fence shows");

                // Second click: the taskbar is in front again and stays there. The desktop is still shown.
                s.InFront = FrontWindow.App;
                layer.Look();
                Assert.True(!layer.Lifted && s.OnTop.Count == 0, "DESK-104 second click: the fences go down");

                // Then the windows come back where they were in the order, which can be under the fences.
                s.DesktopShown = false;
                s.AboveApp.UnionWith(s.Order);
                Assert.False(layer.Look(), "DESK-116 a fence was above a window that came back: look again");
                Assert.True(s.AboveApp.Count == 0 && s.OnTop.Count == 0, "DESK-116 second click: no fence is above a window that came back");
                s.Moves.Clear();
                Assert.True(layer.Look() && s.Moves.Count == 0, "DESK-116 and nothing moves after that");
            }
        }

        [Theory]
        [InlineData(FrontWindow.Desktop)]
        [InlineData(FrontWindow.None)]
        [InlineData(FrontWindow.Fence)]
        internal void Windows_that_come_back_without_coming_to_the_front_put_the_fences_back(FrontWindow front)
        {
            var (s, layer) = Lifted();
            s.InFront = front;
            s.DesktopShown = false;
            s.AppAboveDesktop = true;
            layer.Look();
            Assert.True(!layer.Lifted && s.OnTop.Count == 0, "DESK-117 an app window above the desktop: it isn't shown anymore");
            s.Moves.Clear();
            Assert.True(layer.Look() && s.Moves.Count == 0, "DESK-117 down stays down: no flicker");
        }

        [Fact]
        public void Nothing_is_lifted_while_a_window_is_still_above_the_desktop()
        {
            var s = new FakeScreen { InFront = FrontWindow.Desktop, DesktopShown = true, AppAboveDesktop = true };
            var layer = new FenceLayer(s);
            layer.Look();
            Assert.True(!layer.Lifted && s.Moves.Count == 0, "DESK-117 never up and down again");
            s.AppAboveDesktop = false; // Windows is done minimizing
            layer.Look();
            Assert.True(layer.Lifted && s.OnTop.Count == 4, "DESK-108 lifted once the desktop is above all of them");
        }

        [Fact]
        public void Fences_the_user_asked_for_stay_above_the_windows_that_come_back()
        {
            var (s, layer) = Lifted();
            s.Asked.Add(A);
            s.AppAboveDesktop = true;
            s.AboveApp.UnionWith(s.Order);
            layer.Look();
            Assert.Equal(new[] { A }, s.OnTop); // DESK-107 asked for stays up, DESK-117 the others go down
        }

        [Fact]
        public void Fences_the_user_asked_for_stay_up()
        {
            var s = new FakeScreen { Asked = { A, B, C, D } };
            var layer = new FenceLayer(s);
            layer.Apply();
            layer.Look();
            Assert.True(s.OnTop.Count == 4 && !layer.Lifted, "DESK-107 asked for (Ctrl+Alt+Space, search): up with an app in front");
            s.Asked.Clear();
            layer.Apply();
            Assert.True(s.OnTop.Count == 0, "DESK-107 and back once that ends");

            s.Moves.Clear();
            layer.Place(IntPtr.Zero);
            Assert.True(s.Moves.Count == 0, "DESK-109 a fence without a window is no failure");
        }

        [Fact]
        public void A_look_during_a_look_does_nothing()
        {
            var (s, layer) = Lifted();
            s.InFront = FrontWindow.App;
            s.BeforeMove = _ => { s.InFront = FrontWindow.Desktop; Assert.False(layer.Look()); s.InFront = FrontWindow.App; };
            layer.Look();
            Assert.True(!layer.Lifted && s.OnTop.Count == 0, "DESK-108 never half done: no lift starts while they go back");
        }

        // ----- Real windows: how Windows itself puts a fence on top -----

        [Fact]
        public void Going_back_while_the_shown_desktop_is_still_on_top_does_not_keep_a_fence_up()
        {
            using var w = new TinyWindows();
            IntPtr desktop = w.New(), fence = w.New();
            DesktopHelper.SetTopmost(desktop, true);
            DesktopHelper.SetTopmost(fence, true);
            DesktopHelper.SendToDesktopLayer(fence, desktop);
            Assert.False(DesktopHelper.IsTopmost(fence), "DESK-115 not on top just because the desktop still is");

            DesktopHelper.SetTopmost(desktop, false);
            DesktopHelper.SetTopmost(fence, true);
            DesktopHelper.SendToDesktopLayer(fence, desktop);
            Assert.False(DesktopHelper.IsTopmost(fence), "DESK-115 nor when the desktop is back down");
        }

        [Fact]
        public void Going_back_while_the_desktop_is_shown_goes_below_the_minimized_apps()
        {
            using var w = new TinyWindows();
            IntPtr app = w.New(), desktop = w.New(), high = w.New(), low = w.New();
            // The desktop is shown: above the app, and not always on top itself (Windows 11).
            foreach (var h in new[] { app, desktop, low, high }) DesktopHelper.SetTopmost(h, true);
            foreach (var h in new[] { app, desktop }) DesktopHelper.SetTopmost(h, false);
            Assert.Equal(new[] { high, low, desktop, app }, w.Order());

            DesktopHelper.SendToDesktopLayer(high, desktop);
            DesktopHelper.SendToDesktopLayer(low, desktop);
            // DESK-116 below the app, which is brought back in its place; DESK-103 in the same order
            Assert.Equal(new[] { desktop, app, high, low }, w.Order());
            Assert.False(DesktopHelper.IsTopmost(high) || DesktopHelper.IsTopmost(low), "DESK-115 and not on top");
        }

        [Fact]
        public void A_clicked_fence_does_not_go_on_top_with_its_neighbor()
        {
            using var w = new TinyWindows();
            IntPtr high = w.New(), stray = w.New(), clicked = w.New();
            DesktopHelper.SetTopmost(stray, true);
            DesktopHelper.SetTopmost(high, true); // above the stray one, on top too
            DesktopHelper.RaiseAbove(clicked, new[] { stray });
            Assert.False(DesktopHelper.IsTopmost(clicked), "DESK-115 a neighbor stuck on top doesn't take the clicked fence along");

            DesktopHelper.SetTopmost(clicked, true);
            DesktopHelper.RaiseAbove(clicked, new[] { stray });
            Assert.True(DesktopHelper.IsTopmost(clicked), "DESK-104 lifted ones stay lifted when clicked");
        }

        private sealed class TinyWindows : IDisposable
        {
            private readonly List<IntPtr> _all = new();

            public IntPtr New()
            {
                // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW, WS_POPUP | WS_VISIBLE, far off screen
                var h = CreateWindowEx(0x08000080, "STATIC", "", 0x90000000, -31000, -31000, 8, 8, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                Assert.True(h != IntPtr.Zero, "a window of our own");
                _all.Add(h);
                return h;
            }

            /// <summary>Ours, top first.</summary>
            public List<IntPtr> Order()
            {
                var list = new List<IntPtr>();
                for (var h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero; h = GetWindow(h, 2))
                    if (_all.Contains(h)) list.Add(h);
                return list;
            }

            public void Dispose() { foreach (var h in _all) DestroyWindow(h); }

            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            private static extern IntPtr CreateWindowEx(int ex, string cls, string name, uint style, int x, int y, int w, int h,
                                                        IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
            [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hWnd);
            [DllImport("user32.dll")] private static extern IntPtr GetTopWindow(IntPtr hWnd);
            [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hWnd, uint cmd);
        }
    }
}
