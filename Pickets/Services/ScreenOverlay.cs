using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;

namespace Pickets.Services
{
    /// <summary>
    /// A click-through window over every monitor that draws one rectangle given in screen
    /// pixels (the desktop lasso and the right-drag "new fence" box). One window can only have
    /// one scale, so it's sized in screen pixels and converts with its own scale; nothing is
    /// stretched, so the box lines up on every monitor even when they're scaled differently.
    /// A window that covers a monitor counts as a full-screen app to Windows, which then drops that
    /// monitor's taskbar to the bottom (and the tray icons move), so the overlay says it isn't one,
    /// and an on-top overlay goes just below the taskbars (DESK-123).
    /// </summary>
    internal sealed class ScreenOverlay : Window
    {
        // Which windows are taskbars (every monitor's); a test adds a stand-in.
        internal static Func<IntPtr, bool> IsTaskbar = h => ClassOf(h) is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";

        private readonly Canvas _canvas = new();
        internal readonly System.Windows.Shapes.Rectangle _rect = new();

        public ScreenOverlay(Brush stroke, double strokeThickness, Brush fill, double cornerRadius, bool topmost)
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = topmost;
            IsHitTestVisible = false; // never block clicks

            _rect.Stroke = stroke;
            _rect.StrokeThickness = strokeThickness;
            _rect.Fill = fill;
            _rect.RadiusX = _rect.RadiusY = cornerRadius;
            _rect.Visibility = Visibility.Collapsed; // until the first update
            _canvas.Children.Add(_rect);
            Content = _canvas;

            SourceInitialized += (_, __) =>
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                // The shell's opt-out from full-screen detection (see ITaskbarList2::MarkFullscreenWindow);
                // set before the window shows.
                SetProp(hwnd, NotFullScreen, new IntPtr(1));
                var v = VirtualScreenPx();
                SetWindowPos(hwnd, IntPtr.Zero,
                             (int)v.X, (int)v.Y, (int)v.Width, (int)v.Height, SWP_NOZORDER | SWP_NOACTIVATE);
            };
            Closing += (_, __) => RemoveProp(new WindowInteropHelper(this).Handle, NotFullScreen);
        }

        public new void Show()
        {
            base.Show();
            if (Topmost) GoBelowTaskbars(); // showing puts a topmost window above them
        }

        /// <summary>
        /// Puts the overlay just below the always-on-top taskbars, so it stays on top of the desktop and the
        /// fences. Fences lifted above a taskbar (Show desktop, DESK-100) go just below the overlay, in order.
        /// </summary>
        private void GoBelowTaskbars()
        {
            var order = new List<IntPtr>(); // top first
            for (var h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero && order.Count < 10000; h = GetWindow(h, GW_HWNDNEXT))
                order.Add(h);
            int bar = order.FindLastIndex(h => IsTaskbar(h) && IsWindowVisible(h) &&
                                               (GetWindowLongPtr(h, GWL_EXSTYLE).ToInt64() & WS_EX_TOPMOST) != 0);
            if (bar < 0) return; // no taskbar on top: nothing to stay under

            var fences = FenceWindow.AllFences.Select(f => new WindowInteropHelper(f).Handle).ToHashSet();
            var after = order[bar];
            foreach (var h in order.Take(bar).Where(fences.Contains).Prepend(new WindowInteropHelper(this).Handle))
            {
                SetWindowPos(h, after, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
                after = h;
            }
        }

        /// <summary>Draw the rectangle at <paramref name="px"/> (screen pixels).</summary>
        public void UpdateRectPx(Rect px)
        {
            if (px.Width < 0 || px.Height < 0) return;
            var v = VirtualScreenPx();
            double s = VisualTreeHelper.GetDpi(this).DpiScaleX;
            Canvas.SetLeft(_rect, (px.X - v.X) / s);
            Canvas.SetTop(_rect, (px.Y - v.Y) / s);
            _rect.Width = px.Width / s;
            _rect.Height = px.Height / s;
            _rect.Visibility = Visibility.Visible;
        }

        private static string ClassOf(IntPtr hwnd)
        {
            var name = new System.Text.StringBuilder(64);
            return GetClassName(hwnd, name, name.Capacity) > 0 ? name.ToString() : "";
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder name, int max);

        private static Rect VirtualScreenPx() => new(
            GetSystemMetrics(SM_XVIRTUALSCREEN), GetSystemMetrics(SM_YVIRTUALSCREEN),
            GetSystemMetrics(SM_CXVIRTUALSCREEN), GetSystemMetrics(SM_CYVIRTUALSCREEN));

        private const int SM_XVIRTUALSCREEN = 76, SM_YVIRTUALSCREEN = 77, SM_CXVIRTUALSCREEN = 78, SM_CYVIRTUALSCREEN = 79;
        private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010,
                           SWP_NOOWNERZORDER = 0x0200;
        private const uint GW_HWNDNEXT = 2;
        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TOPMOST = 0x00000008;
        private const string NotFullScreen = "NonRudeHWND";

        [DllImport("user32.dll")] private static extern IntPtr GetTopWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hWnd, uint cmd);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SetProp(IntPtr hWnd, string name, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr RemoveProp(IntPtr hWnd, string name);

        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    }
}
