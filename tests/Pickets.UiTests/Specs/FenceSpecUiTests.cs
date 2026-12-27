using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Pickets.Services;
using Xunit;

using Button = System.Windows.Controls.Button;
using RECT = Pickets.Services.FenceSnapper.RECT;

namespace Pickets.UiTests.Specs.Fences
{
    /// <summary>Helpers for the FENCE, TAB and STYLE spec tests that need real fence windows.</summary>
    internal static class SpecUi
    {
        public const int WM_ENTERSIZEMOVE = 0x0231, WM_EXITSIZEMOVE = 0x0232, WM_MOVING = 0x0216, WM_SIZING = 0x0214;
        public const int VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12;

        public static FenceWindow Open(FenceModel model)
        {
            var w = new FenceWindow(model);
            w.Show();
            return w;
        }

        public static FenceModel Fence(string name, double left, double top, double width, double height, bool collapsed = false) =>
            new() { Name = name, Left = left, Top = top, Width = width, Height = height, Collapsed = collapsed };

        public static IntPtr Hwnd(Window w) => new WindowInteropHelper(w).Handle;
        public static Rect Px(Window w) => DesktopHelper.WindowRectPx(Hwnd(w));
        public static double Scale(Window w) => VisualTreeHelper.GetDpi(w).DpiScaleY;
        public static void Settle() => Ui.Pump(700); // placement, the 160 ms animation, the 600 ms save

        public static object? Call(object target, string method, params object?[] args) =>
            target.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.Invoke(target, args);

        public static T? Field<T>(object target, string name) =>
            (T?)target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target);

        public static void Click(MenuItem item) => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));

        public static MenuItem Item(ItemsControl menu, string header) =>
            menu.Items.OfType<MenuItem>().Single(m => m.Header as string == header);

        public static MenuItem ByTag(ItemsControl menu, string tag) =>
            menu.Items.OfType<MenuItem>().Single(m => m.Tag != null && Convert.ToString(m.Tag) == tag);

        public static void RefreshMenu(FenceWindow f) => Call(f, "RefreshMenuChecks");

        /// <summary>The ticked items of a submenu, by tag.</summary>
        public static string[] Ticked(MenuItem menu) =>
            menu.Items.OfType<MenuItem>().Where(m => m.Tag != null && m.IsChecked).Select(m => Convert.ToString(m.Tag) ?? "").ToArray();

        public static List<string> Files(int count, string prefix = "File")
        {
            var dir = Ui.TempFolder();
            var files = Enumerable.Range(1, count).Select(i => Path.Combine(dir, $"{prefix} {i}.txt")).ToList();
            foreach (var f in files) File.WriteAllText(f, "x");
            return files;
        }

        public static IntPtr Send(Window w, int msg, IntPtr wParam, IntPtr lParam) => SendMessage(Hwnd(w), msg, wParam, lParam);

        /// <summary>What Windows sends while the user moves (edge 0) or resizes (edge = WMSZ_*) a fence: the
        /// proposed rect, after the fence had its say (snapping).</summary>
        public static RECT Drag(Window w, RECT proposed, int edge = 0)
        {
            Send(w, WM_ENTERSIZEMOVE, IntPtr.Zero, IntPtr.Zero);
            var ptr = Marshal.AllocHGlobal(Marshal.SizeOf<RECT>());
            try
            {
                Marshal.StructureToPtr(proposed, ptr, false);
                Send(w, edge == 0 ? WM_MOVING : WM_SIZING, new IntPtr(edge), ptr);
                proposed = Marshal.PtrToStructure<RECT>(ptr);
            }
            finally { Marshal.FreeHGlobal(ptr); }
            Send(w, WM_EXITSIZEMOVE, IntPtr.Zero, IntPtr.Zero);
            Ui.Pump(200);
            return proposed;
        }

        /// <summary>A resize by a window edge, the way Windows does it: the sizing messages, and the window
        /// changing size (in pixels) in between.</summary>
        public static void Resize(Window w, int edge, int dWidthPx, int dHeightPx)
        {
            Send(w, WM_ENTERSIZEMOVE, IntPtr.Zero, IntPtr.Zero);
            var proposed = R(Px(w));
            var ptr = Marshal.AllocHGlobal(Marshal.SizeOf<RECT>());
            try
            {
                Marshal.StructureToPtr(proposed, ptr, false);
                Send(w, WM_SIZING, new IntPtr(edge), ptr);
            }
            finally { Marshal.FreeHGlobal(ptr); }
            var r = Px(w);
            SetWindowPos(Hwnd(w), IntPtr.Zero, 0, 0, (int)r.Width + dWidthPx, (int)r.Height + dHeightPx,
                         0x0002 /*NOMOVE*/ | 0x0004 /*NOZORDER*/ | 0x0010 /*NOACTIVATE*/);
            Ui.Pump(150);
            Send(w, WM_EXITSIZEMOVE, IntPtr.Zero, IntPtr.Zero);
            Ui.Pump(200);
        }

        public static RECT R(Rect px, int dx = 0, int dy = 0) => new()
        {
            Left = (int)px.Left + dx,
            Top = (int)px.Top + dy,
            Right = (int)px.Right + dx,
            Bottom = (int)px.Bottom + dy
        };

        /// <summary>Hold keys down for this (UI) thread only: Windows keeps a key state per thread, so
        /// nothing else on the desktop sees them. The left-hand key is held too (WPF asks for those).</summary>
        public static IDisposable Hold(params int[] keys)
        {
            var state = new byte[256];
            GetKeyboardState(state);
            var before = (byte[])state.Clone();
            foreach (var k in keys)
            {
                state[k] |= 0x80;
                int left = k switch { VK_SHIFT => 0xA0, VK_CONTROL => 0xA2, VK_MENU => 0xA4, _ => 0 };
                if (left != 0) state[left] |= 0x80;
            }
            SetKeyboardState(state);
            return new Undo(() => SetKeyboardState(before));
        }

        private sealed class Undo : IDisposable
        {
            private readonly Action _undo;
            public Undo(Action undo) => _undo = undo;
            public void Dispose() => _undo();
        }

        /// <summary>A left edge (DIP) on the primary screen away from the mouse pointer, for a fence the
        /// pointer mustn't be on.</summary>
        public static double AwayFromPointerLeft()
        {
            var p = System.Windows.Forms.Cursor.Position;
            var area = System.Windows.Forms.Screen.PrimaryScreen!.WorkingArea;
            double s = ScreenLayout.ScaleAtPx(area.Left + 1, area.Top + 1);
            return p.X - area.Left > 700 * s || p.Y > area.Bottom || p.X < area.Left ? 100 : 800;
        }

        public static void Key(FenceWindow f, Key key) =>
            Call(f, "Window_PreviewKeyDown", f,
                 new System.Windows.Input.KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(f)!, 0, key)
                 { RoutedEvent = Keyboard.PreviewKeyDownEvent });

        public static IEnumerable<Window> ThreadWindows()
        {
            var found = new List<IntPtr>();
            EnumThreadWindows(GetCurrentThreadId(), (h, _) => { found.Add(h); return true; }, IntPtr.Zero);
            foreach (var h in found)
                if (HwndSource.FromHwnd(h)?.RootVisual is Window w) yield return w;
        }

        public static IEnumerable<T> FindVisual<T>(DependencyObject root) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T t) yield return t;
                foreach (var d in FindVisual<T>(child)) yield return d;
            }
        }

        public static long ExStyle(Window w) => GetWindowLongPtr(Hwnd(w), -20 /*GWL_EXSTYLE*/).ToInt64();

        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool GetKeyboardState(byte[] state);
        [DllImport("user32.dll")] private static extern bool SetKeyboardState(byte[] state);
        [DllImport("user32.dll")] private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        private delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint threadId, EnumProc proc, IntPtr lParam);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    }

    /// <summary>Answers the app's own dialogs (name prompts, messages) as they open, in order, and notes
    /// what each one said.</summary>
    internal sealed class Answers : IDisposable
    {
        public readonly List<(string Title, string Text)> Seen = new();
        private readonly Queue<Action<Window>> _answers;
        private readonly HashSet<Window> _done = new();
        private readonly DispatcherTimer _timer;

        public Answers(params Action<Window>[] answers)
        {
            _answers = new Queue<Action<Window>>(answers);
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            _timer.Tick += (_, __) =>
            {
                foreach (var w in SpecUi.ThreadWindows().ToList())
                {
                    if (w is not (InputDialog or MessageDialog) || !w.IsLoaded || !_done.Add(w)) continue;
                    Seen.Add((w.Title, w is InputDialog i ? i.InputBox.Text : ((MessageDialog)w).MessageText.Text));
                    (_answers.Count > 0 ? _answers.Dequeue() : Cancel)(w);
                }
            };
            _timer.Start();
        }

        public static Action<Window> Type(string text) => w =>
        {
            var d = (InputDialog)w;
            d.InputBox.Text = text;
            d.DialogResult = true;
        };

        public static readonly Action<Window> Cancel = w =>
        {
            if (w is InputDialog d) d.DialogResult = false;
            else Press("Cancel")(w);
        };

        public static Action<Window> Press(string button) => w =>
        {
            var row = ((MessageDialog)w).ButtonRow.Children.OfType<Button>().ToList();
            var b = row.FirstOrDefault(x => x.Content as string == button) ?? row.First();
            b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, b));
        };

        public void Dispose() => _timer.Stop();
    }

    /// <summary>The real Pickets.exe in a sandbox (Services/Sandbox), driven through UI Automation.</summary>
    internal static class Sandboxed
    {
        public static (string Sandbox, string Desktop, string Data) New()
        {
            var sandbox = Ui.TempFolder();
            var desktop = Directory.CreateDirectory(Path.Combine(sandbox, "Desktop")).FullName;
            var data = Directory.CreateDirectory(Path.Combine(sandbox, "AppData")).FullName;
            return (sandbox, desktop, data);
        }

        public static Process Start(string sandbox)
        {
            var start = new ProcessStartInfo(PicketsExe()) { UseShellExecute = false };
            start.Environment["PICKETS_SANDBOX"] = sandbox;
            return Process.Start(start)!;
        }

        public static AutomationElement? FindWindow(int processId, string name)
        {
            var named = new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window),
                new PropertyCondition(AutomationElement.NameProperty, name));
            var tops = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId)).Cast<AutomationElement>().ToList();
            return tops.Where(t => t.Current.Name == name)
                       .Concat(tops.SelectMany(t => t.FindAll(TreeScope.Descendants, named).Cast<AutomationElement>()))
                       .FirstOrDefault();
        }

        public static void Click(AutomationElement window, string button)
        {
            var found = Retry(() => window.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.NameProperty, button))));
            ((InvokePattern)found.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        }

        public static string[] TileNames(AutomationElement fenceWindow, string listName)
        {
            var list = Retry(() => fenceWindow.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.List),
                new PropertyCondition(AutomationElement.NameProperty, listName))));
            return Retry(() =>
            {
                var names = list.FindAll(TreeScope.Children,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem))
                    .Cast<AutomationElement>().Select(e => e.Current.Name).ToArray();
                return names.Length > 0 ? names : null;
            });
        }

        public static AutomationElement WaitForWindow(int processId, string name) =>
            Retry(() => AutomationElement.RootElement.FindFirst(TreeScope.Children, new AndCondition(
                new PropertyCondition(AutomationElement.ProcessIdProperty, processId),
                new PropertyCondition(AutomationElement.NameProperty, name))), timeoutMs: 30000);

        public static T Retry<T>(Func<T?> attempt, int timeoutMs = 10000) where T : class
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try { if (attempt() is T found) return found; }
                catch (ElementNotAvailableException) { /* the UI changed under us; look again */ }
                if (DateTime.UtcNow > until) throw new TimeoutException("Gave up waiting for the UI.");
                Thread.Sleep(200);
            }
        }

        private static string PicketsExe()
        {
            var here = AppContext.BaseDirectory;
            var dir = new DirectoryInfo(here);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            if (dir == null) throw new FileNotFoundException("Couldn't find the repository root from " + here);
            var config = new DirectoryInfo(here.TrimEnd('\\')).Parent!.Name;
            var exe = Path.Combine(dir.FullName, "Pickets", "bin", config, "net8.0-windows", "Pickets.exe");
            if (!File.Exists(exe)) throw new FileNotFoundException("Build Pickets first.", exe);
            return exe;
        }
    }

    public class FenceSpecUiTests
    {
        private static FenceWindow Open(FenceModel m) => SpecUi.Open(m);
        private static FenceModel Fence(string n, double l, double t, double w, double h, bool collapsed = false) => SpecUi.Fence(n, l, t, w, h, collapsed);
        private static Rect Px(Window w) => SpecUi.Px(w);
        private static double Scale(Window w) => SpecUi.Scale(w);
        private static void Settle() => SpecUi.Settle();

        // ---------- Creating, name, menu ----------

        [Fact]
        public void An_empty_fence_says_to_drag_items_in()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Empty", 100, 100, 300, 200));
                Settle();
                // FENCE-005 the hint's text
                Assert.Equal("Drag items here", fence.EmptyHint.Text);
                Assert.True(fence.EmptyHint.IsVisible, "FENCE-005 an empty fence shows the hint");

                fence.AddItems(SpecUi.Files(1));
                Settle();
                Assert.False(fence.EmptyHint.IsVisible, "FENCE-005 the hint goes once there are items");

                var rolled = Open(Fence("Rolled", 500, 100, 300, 200, collapsed: true));
                Settle();
                Assert.False(rolled.EmptyHint.IsVisible, "FENCE-005 no hint while rolled up");
            });
        }

        [Theory]
        [InlineData("Apps", "应用")]
        [InlineData("Documents", "文档")]
        [InlineData("System", "系统")]
        public void Auto_import_labels_follow_conflicts_and_stop_after_rename(string name, string label)
        {
            Ui.Run(() =>
            {
                var previous = Loc.LanguageTag;
                try
                {
                    Loc.Initialize("zh-Hans");
                    var model = new FenceModel { Name = name, AutoImportId = name };
                    model.ItemPaths = SpecUi.Files(1);
                    var layout = new List<FenceModel> { model };
                    var shell = AppSpecUi.Shell(layout, Path.Combine(Ui.TempFolder(), "config.json"));
                    var win = AppSpecUi.Open(shell, model);
                    using (var prompt = new Answers(Answers.Type(label)))
                    {
                        win.PromptRename();
                        // FENCE-014 accepting the displayed label keeps the name and ID
                        Assert.Equal(label, prompt.Seen.Single().Text);
                    }
                    Assert.Equal(name, model.Name);
                    Assert.Equal(label + " 分区", win.Title);
                    Assert.Equal(name, model.AutoImportId);
                    Assert.Equal(label, AutomationProperties.GetName(win.Items));
                    Assert.Equal(label, win.SearchableItems().Single().Where);

                    var other = Fence(label, 410, 100, 300, 200);
                    other.IsMonitor = other.Closed = true;
                    layout.Add(other);
                    var hidden = AppSpecUi.Open(shell, other);
                    Assert.Equal(name, win.TitleText.Text);
                    layout.Remove(other);
                    hidden.Close();
                    // ORG-069 the translated label comes back when the conflict goes away
                    Assert.Equal(label, win.TitleText.Text);

                    using (new Answers(Answers.Type("Mine"))) win.PromptRename();
                    Assert.Equal("Mine", win.TitleText.Text);
                    using (new Answers(Answers.Type(name))) win.PromptRename();
                    Assert.Equal(name, win.TitleText.Text);
                    Assert.Null(model.AutoImportId);
                }
                finally { Loc.Initialize(previous); }
            });
        }

        [Fact]
        public void Desktop_label_tracks_other_fences_without_renaming_the_builtin_fence()
        {
            Ui.Run(() =>
            {
                var previous = Loc.LanguageTag;
                try
                {
                    Loc.Initialize("zh-Hans");
                    var desktop = Fence("Desktop", 100, 100, 300, 200);
                    var custom = Fence("Work", 410, 100, 300, 200);
                    desktop.ItemPaths = SpecUi.Files(1);
                    var layout = new List<FenceModel> { desktop, custom };
                    var shell = AppSpecUi.Shell(layout, Path.Combine(Ui.TempFolder(), "config.json"));
                    var builtIn = AppSpecUi.Open(shell, desktop);
                    var other = AppSpecUi.Open(shell, custom);
                    // DESK-042 the title bar and screen reader use the same label
                    Assert.Equal("桌面", builtIn.TitleText.Text);
                    Assert.Equal("桌面 分区", builtIn.Title);
                    Assert.Equal("桌面", builtIn.SearchableItems().Single().Where);
                    using (var prompt = new Answers(Answers.Type("桌面")))
                    {
                        builtIn.PromptRename();
                        Assert.Equal("桌面", prompt.Seen.Single().Text);
                    }
                    // FENCE-013 accepting the displayed name keeps the saved name
                    Assert.Equal("Desktop", desktop.Name);

                    using (new Answers(Answers.Type("桌面"))) other.PromptRename();
                    // DESK-043 an existing name takes precedence, even after startup
                    Assert.Equal("Desktop", builtIn.TitleText.Text);
                    Assert.Equal("桌面", other.TitleText.Text);
                    using (new Answers(Answers.Type("Work"))) other.PromptRename();
                    Assert.Equal("桌面", builtIn.TitleText.Text);

                    var closed = Fence("桌面", 100, 320, 300, 200);
                    closed.Closed = true;
                    closed.IsMonitor = true;
                    layout.Add(closed);
                    var monitor = AppSpecUi.Open(shell, closed);
                    Assert.Equal("Desktop", builtIn.SearchableItems().Single().Where);
                    layout.Remove(closed);
                    monitor.Close();
                    Assert.Equal("桌面", builtIn.TitleText.Text);
                }
                finally { Loc.Initialize(previous); }
            });
        }

        [Fact]
        public void Rename_asks_for_a_trimmed_new_name_and_refuses_bad_ones()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Work", 100, 100, 300, 200);
                var fence = Open(model);
                int renamed = 0;
                fence.FenceRenamed += (_, __) => renamed++;
                Settle();
                var rename = SpecUi.Item(fence.FenceMenu, "Rename…");

                using (var a = new Answers(Answers.Type("  Projects  ")))
                {
                    SpecUi.Click(rename);
                    // FENCE-010 the prompt is filled in with the current name
                    Assert.Equal(("Rename Fence", "Work"), a.Seen.Single());
                }
                // FENCE-011 the new name is trimmed
                Assert.Equal("Projects", model.Name);
                // FENCE-010 the title bar shows the new name
                Assert.Equal("Projects", fence.TitleText.Text);
                Assert.True(renamed == 1, "FENCE-010 the new name is saved");

                foreach (var answer in new[] { Answers.Type("PROJECTS"), Answers.Type("   "), Answers.Cancel })
                {
                    using var a = new Answers(answer);
                    SpecUi.Click(rename);
                    Assert.Single(a.Seen);
                }
                // FENCE-011 the same name in another case, an empty name and Cancel change nothing
                Assert.Equal("Projects", model.Name);
                Assert.True(renamed == 1, "FENCE-011 nothing to save");

                using (var a = new Answers(Answers.Type("A/B"), Answers.Press("OK")))
                {
                    SpecUi.Click(rename);
                    // FENCE-012 the refusal
                    Assert.Equal(("Invalid Name", "That name contains invalid characters for a folder. Please choose a different name."), a.Seen[1]);
                }
                // FENCE-012 the old name stays
                Assert.Equal("Projects", model.Name);
                Assert.True(renamed == 1, "FENCE-012 nothing is saved");
            });
        }

        [Fact]
        public void F2_renames_the_fence_when_no_single_tile_is_selected()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Work", 100, 100, 300, 200));
                fence.AddItems(SpecUi.Files(2));
                Settle();

                using (var a = new Answers(Answers.Cancel))
                {
                    SpecUi.Key(fence, Key.F2);
                    Assert.True(a.Seen.SingleOrDefault().Title == "Rename Fence", "FENCE-010 F2 with nothing selected renames the fence");
                }
                foreach (var i in fence.ItemsSource) i.IsSelected = true;
                using (var a = new Answers(Answers.Cancel))
                {
                    SpecUi.Key(fence, Key.F2);
                    Assert.True(a.Seen.SingleOrDefault().Title == "Rename Fence", "FENCE-010 F2 with several tiles selected renames the fence");
                }
            });
        }

        [Fact]
        public void The_title_bar_holds_the_fence_menu()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Work", 100, 100, 300, 200));
                Settle();
                Assert.True(fence.TitleBar.Child is Grid g && g.ContextMenu == fence.FenceMenu, "FENCE-020 the title bar's right-click menu is the fence menu");
                Assert.True(SpecUi.FindVisual<Button>(fence.TitleBar).Count(b => b.Content as string == "✎") == 1, "FENCE-020 the title bar has a ✎ button");
            });
        }

        // ---------- Moving and resizing ----------

        [Fact]
        public void Fences_have_resize_grips_and_stay_off_the_taskbar_and_alt_tab()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Work", 100, 100, 300, 200));
                Settle();
                // FENCE-031 6 px grips on every side
                Assert.Equal(new Thickness(6), System.Windows.Shell.WindowChrome.GetWindowChrome(fence).ResizeBorderThickness);
                Assert.False(fence.ShowInTaskbar, "FENCE-035 no taskbar button");
                Assert.True((SpecUi.ExStyle(fence) & 0x80 /*WS_EX_TOOLWINDOW*/) != 0, "FENCE-035 a tool window: not in Alt+Tab");
                Assert.True((SpecUi.ExStyle(fence) & 0x40000 /*WS_EX_APPWINDOW*/) == 0, "FENCE-035 not an app window");
            });
        }

        [Fact]
        public void Position_and_size_are_saved_once_the_fence_settles()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Work", 100, 100, 300, 200);
                var fence = Open(model);
                Settle();
                int saves = 0;
                fence.Changed += (_, __) => saves++;

                fence.Left = 140;
                Ui.Pump(150);
                fence.Left = 160;
                fence.Width = 340;
                Ui.Pump(400);
                Assert.True(saves == 0, "FENCE-032 not saved while still moving (600 ms)");
                Ui.Pump(600);
                Assert.True(saves == 1, $"FENCE-032 saved once for the whole burst ({saves})");
                // FENCE-032 the new left
                Assert.Equal(160, model.Left);
                // FENCE-032 the new width
                Assert.Equal(340, model.Width);
            });
        }

        [Fact]
        public void A_rolled_up_fence_keeps_its_open_height_but_saves_a_new_width()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Work", 100, 100, 300, 200, collapsed: true);
                var fence = Open(model);
                Settle();
                fence.Width = 360;
                Ui.Pump(200);
                // FENCE-033 the width is saved
                Assert.Equal(360, model.Width);
                // FENCE-033 the open height is kept
                Assert.Equal(200, model.Height);
            });
        }

        // ---------- Snapping ----------

        [Fact]
        public void Edges_snap_to_other_fences_with_an_8_px_gap_within_10_px()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var a = Open(Fence("A", 100, 300, 300, 200));
                var b = Open(Fence("B", 700, 300, 300, 200));
                Settle();
                double s = Scale(a);
                int gap = (int)Math.Round(8 * s), reach = (int)Math.Round(10 * s);
                var pa = Px(a);
                var pb = Px(b);
                int line = (int)pa.Right + gap;
                int Left(int proposedLeft) => SpecUi.Drag(b, SpecUi.R(pb, proposedLeft - (int)pb.Left, (int)(pa.Top - pb.Top))).Left;

                // FENCE-041 an edge 10 px off the gap line snaps onto it: the two fences end up 8 px apart
                Assert.Equal(line, Left(line + reach));
                // FENCE-040 11 px off, nothing snaps
                Assert.Equal(line + reach + 1, Left(line + reach + 1));

                var aligned = SpecUi.Drag(b, SpecUi.R(pb, 0, (int)(pa.Top - pb.Top) + 4));
                // FENCE-040 the same edge as another fence: tops line up
                Assert.Equal((int)pa.Top, aligned.Top);

                a.Hide();
                Ui.Pump(100);
                // FENCE-040 a hidden fence is no snap line
                Assert.Equal(line + 3, Left(line + 3));
                a.Show();
                Ui.Pump(100);

                var area = System.Windows.Forms.Screen.FromHandle(SpecUi.Hwnd(b)).WorkingArea;
                // FENCE-040 the work area's edges are snap lines too
                Assert.Equal(area.Left, Left(area.Left + 5));

                using (SpecUi.Hold(SpecUi.VK_MENU))
                {
                    // FENCE-045 with Alt held nothing snaps
                    Assert.Equal(line + 3, Left(line + 3));
                }

                FenceWindow.Options = new AppOptions { SnapToEdges = false };
                // FENCE-045 with both kinds of snapping off nothing snaps
                Assert.Equal(line + 3, Left(line + 3));
            });
        }

        [Fact]
        public void Edges_snap_to_a_20_px_grid_when_it_is_on()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions { SnapToEdges = false, SnapToGrid = true };
                var fence = Open(Fence("Grid", 300, 300, 300, 200));
                Settle();
                int grid = (int)Math.Round(20 * Scale(fence));
                var px = Px(fence);
                int k = (int)(px.Left / grid) + 1;
                const int WMSZ_LEFT = 1;
                var r = SpecUi.R(px);
                r.Left = k * grid + 3;
                // FENCE-044 the dragged left edge snaps 3 px back onto the 20 px grid
                Assert.Equal(k * grid, SpecUi.Drag(fence, r, WMSZ_LEFT).Left);
                r.Left = k * grid + grid / 2 + 1;
                // FENCE-044 or forward onto the nearest grid line
                Assert.Equal((k + 1) * grid, SpecUi.Drag(fence, r, WMSZ_LEFT).Left);
            });
        }

        [Fact]
        public void Fences_moving_along_in_a_stack_are_not_snap_lines()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var top = Open(Fence("Top", 100, 100, 300, 200));
                var below = Open(Fence("Below", 100, 308, 300, 150));
                Settle();
                var start = Px(top);
                // Moved 3 px down, the top fence's bottom is 3 px off the line 8 px above the fence below it.
                var plain = SpecUi.Drag(top, SpecUi.R(start, 60, 3));
                Assert.True(plain.Top == (int)start.Top, "FENCE-041 a plain drag snaps back to the fence below");

                FenceWindow.Options = new AppOptions { DragStacksTogether = true };
                var startBelow = Px(below);
                start = Px(top);
                var withStack = SpecUi.Drag(top, SpecUi.R(start, 60, 3));
                Assert.True(withStack.Top == (int)start.Top + 3, "FENCE-046 the fence moving along isn't a snap line");
                Assert.True(Px(below).Top == startBelow.Top + 3, "FENCE-092 it moved along");
            });
        }

        // ---------- Lock ----------

        [Fact]
        public void Lock_takes_away_the_grips_and_shows_a_padlock()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Work", 100, 100, 300, 200);
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();
                Assert.False(fence.LockGlyph.IsVisible, "FENCE-050 no padlock while unlocked");

                SpecUi.Click(fence.MiLock);
                Assert.True(model.Locked, "FENCE-050 locked");
                Assert.True(saves >= 1, "FENCE-050 saved");
                // FENCE-050 no resize grips
                Assert.Equal(new Thickness(0), System.Windows.Shell.WindowChrome.GetWindowChrome(fence).ResizeBorderThickness);
                Assert.True(fence.LockGlyph.IsVisible, "FENCE-050 the padlock shows");
                // FENCE-050 the padlock's text and tooltip
                Assert.Equal(("🔒", "Locked: can't be moved or resized"), (fence.LockGlyph.Text, fence.LockGlyph.ToolTip as string));
                SpecUi.RefreshMenu(fence);
                Assert.True(fence.MiLock.IsChecked, "FENCE-050 ticked while locked");

                SpecUi.Click(fence.MiLock);
                Assert.False(model.Locked, "FENCE-050 unlocked again");
                // FENCE-050 the grips are back
                Assert.Equal(new Thickness(6), System.Windows.Shell.WindowChrome.GetWindowChrome(fence).ResizeBorderThickness);
                Assert.False(fence.LockGlyph.IsVisible, "FENCE-050 the padlock goes");
            });
        }

        // ---------- Roll up and peek ----------

        [Fact]
        public void Rolling_up_leaves_the_title_bar_and_opening_restores_the_height()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Work", 100, 100, 300, 200);
                var fence = Open(model);
                int saves = 0;
                fence.Changed += (_, __) => saves++;
                Settle();

                fence.ToggleCollapsed();
                Settle();
                Assert.True(model.Collapsed, "FENCE-060 saved as rolled up");
                Assert.True(saves >= 1, "FENCE-060 the change is saved");
                // FENCE-060 just the 44 px title bar
                Assert.Equal(44, fence.ActualHeight, 0);
                Assert.True(fence.Scroller.Visibility == Visibility.Collapsed, "FENCE-060 the body is hidden");
                // FENCE-060 the open height stays saved
                Assert.Equal(200, model.Height);

                fence.ToggleCollapsed();
                Settle();
                Assert.False(model.Collapsed, "FENCE-060 open again");
                // FENCE-060 back to its height
                Assert.Equal(200, fence.ActualHeight, 0);

                var dash = SpecUi.FindVisual<Button>(fence.TitleBar).Single(b => b.Content as string == "–");
                dash.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, dash));
                Settle();
                Assert.True(model.Collapsed, "FENCE-060 the – button rolls it up");

                var low = Open(Fence("Low", 500, 100, 300, 80, collapsed: true));
                Settle();
                low.ToggleCollapsed();
                Settle();
                // FENCE-060 opens to at least 120 px
                Assert.Equal(120, low.ActualHeight, 0);
            });
        }

        [Fact]
        public void A_rolled_up_fence_shows_its_item_count()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                double left = SpecUi.AwayFromPointerLeft();
                var three = Open(Fence("Three", left, 100, 300, 200, collapsed: true));
                three.AddItems(SpecUi.Files(3));
                var one = Open(Fence("One", left, 400, 300, 200, collapsed: true));
                one.AddItems(SpecUi.Files(1));
                Settle();
                // FENCE-062 several items
                Assert.Equal("3 items", three.CountBadge.Text);
                // FENCE-062 one item
                Assert.Equal("1 item", one.CountBadge.Text);
                Assert.True(three.CountBadge.IsVisible, "FENCE-062 the count shows while rolled up");

                three.ToggleCollapsed();
                Settle();
                Assert.False(three.CountBadge.IsVisible, "FENCE-062 no count while open");

                SpecUi.Call(one, "TempExpand", true);
                Ui.Pump(50);
                Assert.False(one.CountBadge.IsVisible, "FENCE-062 no count while peeking");
            });
        }

        [Fact]
        public void The_pointer_on_a_rolled_up_fence_starts_a_350_ms_wait_unless_hover_is_off()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Rolled", SpecUi.AwayFromPointerLeft(), 100, 300, 200, collapsed: true));
                Settle();
                SpecUi.Call(fence, "FenceWindow_MouseEnter", fence, new System.Windows.Input.MouseEventArgs(Mouse.PrimaryDevice, 0));
                var timer = SpecUi.Field<DispatcherTimer>(fence, "_hoverTimer");
                Assert.True(timer is { IsEnabled: true }, "FENCE-063 the pointer starts the wait");
                // FENCE-063 a 350 ms wait
                Assert.Equal(TimeSpan.FromMilliseconds(350), timer!.Interval);
                Ui.Pump(500);
                Assert.True(fence.IsCollapsed && fence.ActualHeight < 50, "FENCE-063 it only peeks if the pointer is still on it");

                FenceWindow.Options = new AppOptions { ExpandCollapsedOnHover = false };
                var off = Open(Fence("Off", SpecUi.AwayFromPointerLeft(), 400, 300, 200, collapsed: true));
                Settle();
                SpecUi.Call(off, "FenceWindow_MouseEnter", off, new System.Windows.Input.MouseEventArgs(Mouse.PrimaryDevice, 0));
                Assert.True(SpecUi.Field<DispatcherTimer>(off, "_hoverTimer") == null, "FENCE-063 with hover off the pointer does nothing");
            });
        }

        [Fact]
        public void A_peeking_fence_opens_without_being_saved_and_rolls_back_up_once_the_pointer_is_off_it()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Peek", SpecUi.AwayFromPointerLeft(), 100, 300, 90, collapsed: true);
                var fence = Open(model);
                Settle();

                SpecUi.Call(fence, "TempExpand", true);
                Ui.Pump(300);
                // FENCE-064 open to its height, at least 120 px
                Assert.Equal(120, fence.ActualHeight, 0);
                Assert.True(model.Collapsed, "FENCE-064 still saved as rolled up");
                var roll = SpecUi.Field<DispatcherTimer>(fence, "_rollTimer")!;
                // FENCE-064 checks every 400 ms
                Assert.Equal(TimeSpan.FromMilliseconds(400), roll.Interval);
                Ui.Pump(800);
                Assert.True(fence.ActualHeight < 50, "FENCE-064 the pointer isn't on it: it rolls back up");

                SpecUi.Call(fence, "TempExpand", true);
                fence.FenceMenu.PlacementTarget = fence.TitleBar;
                fence.FenceMenu.IsOpen = true;
                Ui.Pump(1000);
                // FENCE-064 not while the fence menu is open
                Assert.Equal(120, fence.ActualHeight, 0);
                fence.FenceMenu.IsOpen = false;
                Ui.Pump(800);
                Assert.True(fence.ActualHeight < 50, "FENCE-064 rolls up once the menu closes");

                fence.HoldOpen(true);
                Ui.Pump(1000);
                // FENCE-064 not while search holds it open
                Assert.Equal(120, fence.ActualHeight, 0);
                fence.HoldOpen(false);
                Ui.Pump(800);
                Assert.True(fence.ActualHeight < 50, "FENCE-064 rolls up once released");
            });
        }

        [Fact]
        public void Rolling_up_a_peeking_fence_keeps_it_open_and_pushes_the_stack_down()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var left = SpecUi.AwayFromPointerLeft();
                var model = Fence("Top", left, 100, 300, 200, collapsed: true);
                var top = Open(model);
                var below = Open(Fence("Below", left, 152, 300, 120)); // under the title bar, with the gap
                Settle();
                var before = Px(below);

                SpecUi.Call(top, "TempExpand", true);
                Ui.Pump(300);
                top.ToggleCollapsed();
                Settle();

                Assert.False(model.Collapsed, "FENCE-066 kept open and saved as open");

                Assert.False(below.IsCollapsed, "FENCE-093 with One open fence per stack off, the fence below stays open");
                // FENCE-066 still open
                Assert.Equal(200, top.ActualHeight, 0);
                double shift = (200 - 44) * Scale(top);
                // FENCE-094 the fence below moved down by the open height
                Assert.InRange(Px(below).Top - before.Top, shift - 2, shift + 2);
            });
        }

        [Fact]
        public void Opening_a_kept_fitted_fence_for_good_from_a_peek_fits_its_tiles()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Rolled", SpecUi.AwayFromPointerLeft(), 100, 320, 150, collapsed: true);
                model.AutoHeight = true;
                var fence = Open(model);
                Settle();
                fence.AddItems(SpecUi.Files(12)); // they arrive while it is rolled up: no refit yet
                Settle();

                SpecUi.Call(fence, "TempExpand", true);
                Ui.Pump(300);
                Assert.True(fence.Scroller.ScrollableHeight > 0, "peeking at its old height, the tiles don't fit");
                fence.ToggleCollapsed();
                Settle();
                Assert.False(model.Collapsed, "FENCE-066 opened for good");
                Assert.True(fence.ActualHeight > 150, $"FENCE-072 opening for good from a peek refits the fence ({fence.ActualHeight})");
                // FENCE-072 no scrollbar once it opened
                Assert.Equal(0, fence.Scroller.ScrollableHeight, 0);
            });
        }

        // ---------- Fit to contents ----------

        [Fact]
        public void Fit_to_contents_fits_the_height_to_the_tiles()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Fit", 100, 100, 320, 200));
                fence.AddItems(SpecUi.Files(12));
                Settle();
                Assert.True(fence.Scroller.ScrollableHeight > 0, "the tiles don't fit yet");

                SpecUi.Click(SpecUi.Item(fence.FenceMenu, "Fit to contents"));
                Settle();
                Assert.True(fence.ActualHeight > 200, "FENCE-070 the fence grew");
                // FENCE-070 no scrollbar
                Assert.Equal(0, fence.Scroller.ScrollableHeight, 0);
                Assert.True(fence.Scroller.ViewportHeight - fence.Items.DesiredSize.Height < 8, "FENCE-070 just tall enough");

                var empty = Open(Fence("Empty", 500, 100, 320, 400));
                Settle();
                SpecUi.Click(SpecUi.Item(empty.FenceMenu, "Fit to contents"));
                Settle();
                // FENCE-070 an empty fence keeps its size
                Assert.Equal(400, empty.ActualHeight, 0);

                var rolled = Open(Fence("Rolled", 900, 100, 320, 150, collapsed: true));
                rolled.AddItems(SpecUi.Files(12, "Rolled"));
                Settle();
                SpecUi.Click(SpecUi.Item(rolled.FenceMenu, "Fit to contents"));
                Settle();
                Assert.False(rolled.IsCollapsed, "FENCE-070 a rolled-up fence opens first");
                // FENCE-070 and is fitted
                Assert.Equal(0, rolled.Scroller.ScrollableHeight, 0);
            });
        }

        [Fact]
        public void Fit_to_contents_shrinks_a_fence_with_room_to_spare_and_fitting_twice_changes_nothing()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Roomy", 100, 100, 640, 600));
                fence.AddItems(SpecUi.Files(6));
                Settle();

                SpecUi.Click(SpecUi.Item(fence.FenceMenu, "Fit to contents"));
                Settle();
                Assert.True(fence.ActualHeight < 600, $"FENCE-070 a fence with room to spare gets shorter ({fence.ActualHeight})");
                // FENCE-070 and still shows every tile without a scrollbar
                Assert.Equal(0, fence.Scroller.ScrollableHeight, 0);
                Assert.True(fence.Scroller.ViewportHeight - fence.Items.DesiredSize.Height < 8, "FENCE-070 just tall enough");
                double fitted = fence.ActualHeight;

                SpecUi.Click(SpecUi.Item(fence.FenceMenu, "Fit to contents"));
                Settle();
                // FENCE-070 fitting a fitted fence changes nothing
                Assert.Equal(fitted, fence.ActualHeight, 0);
            });
        }

        [Fact]
        public void Keep_fitted_shrinks_when_the_tiles_need_less_room()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Shrinks", 100, 100, 320, 200);
                model.AutoHeight = true;
                var fence = Open(model);
                fence.AddItems(SpecUi.Files(12));
                Settle();
                double narrow = fence.ActualHeight;

                fence.Width = 640;
                Settle();
                Assert.True(fence.ActualHeight < narrow, $"FENCE-072 wider means fewer rows: the fence shrinks ({narrow} -> {fence.ActualHeight})");
                // FENCE-072 still no scrollbar
                Assert.Equal(0, fence.Scroller.ScrollableHeight, 0);
            });
        }

        [Fact]
        public void Fit_to_contents_stays_between_120_px_and_the_bottom_of_the_screen()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var list = Fence("List", 100, 100, 320, 80);
                list.View = FenceView.List;
                var small = Open(list);
                small.AddItems(SpecUi.Files(1));
                Settle();
                SpecUi.Click(SpecUi.Item(small.FenceMenu, "Fit to contents"));
                Settle();
                // FENCE-070 at least 120 px
                Assert.Equal(120, small.ActualHeight, 0);

                var area = ScreenLayout.WorkAreas().First(a => a.Contains(new Point(510, 110)));
                double top = area.Bottom - 300;
                var tall = Open(Fence("Tall", 500, top, 200, 250));
                tall.AddItems(SpecUi.Files(60));
                Settle();
                SpecUi.Click(SpecUi.Item(tall.FenceMenu, "Fit to contents"));
                Settle();
                // FENCE-070 never past the bottom of the work area
                Assert.Equal(area.Bottom - tall.Top, tall.ActualHeight, 0);
            });
        }

        [Fact]
        public void Fit_to_contents_narrows_a_fence_whose_tiles_fill_less_than_a_row()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var two = Open(Fence("Two", 100, 100, 600, 300));
                two.AddItems(SpecUi.Files(2));
                Settle();
                SpecUi.Click(SpecUi.Item(two.FenceMenu, "Fit to contents"));
                Settle();
                Assert.True(two.ActualWidth < 600 && two.ActualWidth >= 2 * two.TileWidth, $"FENCE-071 narrowed to its two tiles ({two.ActualWidth})");
                // FENCE-071 both tiles on one row
                Assert.Equal(0, two.Scroller.ScrollableHeight, 0);

                var one = Open(Fence("One", 100, 500, 600, 300));
                one.AddItems(SpecUi.Files(1));
                Settle();
                SpecUi.Click(SpecUi.Item(one.FenceMenu, "Fit to contents"));
                Settle();
                // FENCE-071 never under 200 px
                Assert.Equal(200, one.ActualWidth, 0);

                var listModel = Fence("List", 800, 100, 600, 300);
                listModel.View = FenceView.List;
                var list = Open(listModel);
                list.AddItems(SpecUi.Files(1));
                Settle();
                SpecUi.Click(SpecUi.Item(list.FenceMenu, "Fit to contents"));
                Settle();
                // FENCE-071 a list keeps its width
                Assert.Equal(600, list.ActualWidth, 0);
            });
        }

        [Fact]
        public void Keep_fitted_refits_on_width_and_icon_size_but_not_while_rolled_up()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Fitted", 100, 100, 640, 200);
                model.AutoHeight = true;
                var fence = Open(model);
                var files = SpecUi.Files(12);
                fence.AddItems(files);
                Settle();
                // FENCE-072 the items fit
                Assert.Equal(0, fence.Scroller.ScrollableHeight, 0);
                double wide = fence.ActualHeight;

                fence.Width = 320;
                Settle();
                Assert.True(fence.ActualHeight > wide, "FENCE-072 narrower means more rows: the height follows");
                // FENCE-072 still no scrollbar
                Assert.Equal(0, fence.Scroller.ScrollableHeight, 0);
                double narrow = fence.ActualHeight;

                SpecUi.Click(SpecUi.ByTag(fence.IconSizeMenu, "Large"));
                Settle();
                Assert.True(fence.ActualHeight > narrow, "FENCE-072 bigger icons: the height follows");
                // FENCE-072 no scrollbar after the icon size change, unless the fence reached the bottom of the
                // work area, where FENCE-070 stops it (small screens, such as CI's)
                var workArea = ScreenLayout.WorkAreas().First(a => a.Contains(new Point(fence.Left + 10, fence.Top + 10)));
                Assert.True(fence.Scroller.ScrollableHeight < 0.5 || Math.Abs(fence.Top + fence.ActualHeight - workArea.Bottom) < 1,
                            $"FENCE-072 no scrollbar after the icon size change, or stopped at the screen's bottom ({fence.Scroller.ScrollableHeight}, bottom {fence.Top + fence.ActualHeight} of {workArea.Bottom})");

                foreach (var f in files) fence.RemoveItemPath(f);
                Settle();
                // FENCE-072 a fence without items becomes 120 px tall
                Assert.Equal(120, fence.ActualHeight, 0);

                fence.ToggleCollapsed();
                Settle();
                fence.AddItems(SpecUi.Files(12, "More"));
                Settle();
                // FENCE-072 not while rolled up
                Assert.Equal(44, fence.ActualHeight, 0);
            });
        }

        [Fact]
        public void Choosing_a_height_by_hand_ends_keep_fitted()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Fitted", 100, 100, 320, 300);
                model.AutoHeight = true;
                var fence = Open(model);
                fence.AddItems(SpecUi.Files(3));
                Settle();
                int saves = 0;
                fence.Changed += (_, __) => saves++;

                SpecUi.Resize(fence, 2 /*WMSZ_RIGHT*/, 40, 0);
                Assert.True(model.AutoHeight, "FENCE-073 a side edge leaves Keep fitted on");
                SpecUi.Resize(fence, 6 /*WMSZ_BOTTOM*/, 0, 60);
                Assert.False(model.AutoHeight, "FENCE-073 the bottom edge turns it off");
                Assert.True(saves >= 1, "FENCE-073 saved");

                model.AutoHeight = true;
                SpecUi.Resize(fence, 3 /*WMSZ_TOP*/, 0, 30);
                Assert.False(model.AutoHeight, "FENCE-073 the top edge turns it off too");
            });
        }

        [Fact]
        public void Keep_fitted_opens_a_rolled_up_fence()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Rolled", 100, 100, 320, 300, collapsed: true);
                var fence = Open(model);
                Settle();
                SpecUi.Click(fence.MiAutoHeight);
                Settle();
                Assert.True(model.AutoHeight, "FENCE-072 Keep fitted is on");
                Assert.False(model.Collapsed, "FENCE-074 and the fence opened");
                SpecUi.RefreshMenu(fence);
                Assert.True(fence.MiAutoHeight.IsChecked, "FENCE-072 ticked while on");
            });
        }

        /// <summary>How far below <paramref name="upper"/>'s bottom edge <paramref name="lower"/> starts, in pixels.</summary>
        private static double GapPx(Window upper, Window lower) => Px(lower).Top - Px(upper).Bottom;

        private static bool Stacked(Window upper, Window lower) =>
            GapPx(upper, lower) >= -2 && GapPx(upper, lower) <= FenceSnapper.GapDip * Scale(upper) + 2;

        [Fact]
        public void Keep_fitted_on_a_rolled_up_fence_opens_it_and_takes_the_stack_below_along()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var left = SpecUi.AwayFromPointerLeft();
                var model = Fence("Rolled", left, 100, 320, 150, collapsed: true);
                var top = Open(model);
                top.AddItems(SpecUi.Files(12));
                var below = Open(Fence("Below", left, 152, 320, 120)); // under the title bar, with the gap
                Settle();
                Assert.True(Stacked(top, below), "the fence below is stacked under the rolled-up one");

                SpecUi.Click(top.MiAutoHeight);
                Ui.Pump(1500);
                Assert.False(model.Collapsed, "FENCE-074 the fence opened");
                // FENCE-074 and is fitted once open
                Assert.Equal(0, top.Scroller.ScrollableHeight, 0);
                Assert.True(top.ActualHeight > 150, "FENCE-074 fitting made it taller");
                Assert.True(Stacked(top, below), $"FENCE-091 the fence below moved along and sits under the fitted fence ({GapPx(top, below)} px)");
            });
        }

        [Fact]
        public void Fit_to_contents_opens_a_rolled_up_fence_like_its_title_bar_and_takes_the_stack_along()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions { StackOneOpen = true };
                var left = SpecUi.AwayFromPointerLeft();
                var above = Open(Fence("Above", left, 100, 320, 150));
                var model = Fence("Rolled", left, 258, 320, 150, collapsed: true);
                var middle = Open(model);
                middle.AddItems(SpecUi.Files(9));
                var below = Open(Fence("Below", left, 310, 320, 120)); // under the title bar, with the gap
                Settle();
                Assert.True(Stacked(above, middle) && Stacked(middle, below), "three fences in one stack");

                SpecUi.Click(SpecUi.Item(middle.FenceMenu, "Fit to contents"));
                Ui.Pump(1500);
                Assert.False(model.Collapsed, "FENCE-070 a rolled-up fence opens first");
                // FENCE-070 then fits
                Assert.Equal(0, middle.Scroller.ScrollableHeight, 0);
                Assert.True(above.IsCollapsed, "FENCE-093 opening it by Fit to contents rolls up the other fence of its stack");
                Assert.True(Stacked(above, middle), $"FENCE-093 the stack closes up under the rolled-up fence ({GapPx(above, middle)} px)");
                Assert.True(Stacked(middle, below), $"FENCE-091 the fence below moved along and sits under the fitted fence ({GapPx(middle, below)} px)");
            });
        }

        // ---------- Close, reopen, locate ----------

        [Fact]
        public void Close_hides_the_fence_keeps_its_items_and_reopen_shows_it()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var model = Fence("Work", 100, 100, 300, 200);
                var fence = Open(model);
                var files = SpecUi.Files(2);
                fence.AddItems(files);
                Settle();
                foreach (var i in fence.ItemsSource) i.IsSelected = true;
                int saves = 0;
                fence.Changed += (_, __) => saves++;

                SpecUi.Click(SpecUi.Item(fence.FenceMenu, "Close Fence"));
                Ui.Pump(100);
                Assert.True(model.Closed, "FENCE-080 saved as closed");
                Assert.True(saves >= 1, "FENCE-080 the change is saved");
                Assert.False(fence.IsVisible, "FENCE-080 hidden");
                // FENCE-080 it keeps its items
                Assert.Equal(files, model.ItemPaths);
                // FENCE-080 its selection is cleared
                Assert.Equal(0, fence.SelectedCount);

                fence.Reopen();
                Ui.Pump(100);
                Assert.False(model.Closed, "FENCE-083 saved as not closed");
                Assert.True(fence.IsVisible, "FENCE-083 shown again");
            });
        }

        [Fact]
        public void Locate_lifts_the_fence_and_pulses_its_border_for_two_seconds()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Work", 100, 100, 300, 200));
                Settle();
                var brush = fence.RootBorder.BorderBrush;
                fence.Hide();
                fence.Locate();
                Ui.Pump(200);
                Assert.True(fence.IsVisible, "FENCE-086 a hidden fence shows");
                // FENCE-086 a 3 px border
                Assert.Equal(new Thickness(3), fence.RootBorder.BorderThickness);
                Assert.True(fence.RootBorder.BorderBrush is SolidColorBrush b && b.Color.B > b.Color.R, "FENCE-086 a blue border");
                Assert.True((SpecUi.ExStyle(fence) & 0x8 /*WS_EX_TOPMOST*/) != 0, "FENCE-086 above all windows");

                Ui.Pump(2300);
                // FENCE-086 the border goes back after 2 seconds
                Assert.Equal(new Thickness(1), fence.RootBorder.BorderThickness);
                // FENCE-086 its own border again
                Assert.Same(brush, fence.RootBorder.BorderBrush);
                Assert.True((SpecUi.ExStyle(fence) & 0x8) == 0, "FENCE-086 back below the windows");
            });
        }

        [Fact]
        public void Locating_twice_gives_back_the_fences_own_border_which_follows_the_theme()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var fence = Open(Fence("Work", 100, 100, 300, 200));
                Settle();
                var own = fence.RootBorder.BorderBrush;
                fence.Locate();
                Ui.Pump(500);
                var pulse = fence.RootBorder.BorderBrush;
                fence.Locate(); // again while it pulses
                Assert.True(ReferenceEquals(pulse, fence.RootBorder.BorderBrush), "FENCE-086 Locate again while it pulses doesn't start another pulse");
                Ui.Pump(2300);
                // FENCE-086 its own 1 px border after the pulse
                Assert.Equal(new Thickness(1), fence.RootBorder.BorderThickness);
                Assert.True(ReferenceEquals(own, fence.RootBorder.BorderBrush),
                            "FENCE-086 Locate again while it pulses leaves the fence's own border, not the blue one");

                var edge = new SolidColorBrush(Colors.OrangeRed);
                fence.Resources["Fence.Edge"] = edge; // what a theme change does (ApplyTextColors, ApplyContrastColors)
                Assert.True(ReferenceEquals(edge, fence.RootBorder.BorderBrush), "FENCE-086 the border follows the theme again");
            });
        }

        // ---------- Stacks ----------

        [Fact]
        public void Locked_and_hidden_fences_are_not_part_of_a_stack()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var top = Open(Fence("Top", 100, 100, 300, 200));
                var lockedModel = Fence("Locked", 100, 308, 300, 150);
                lockedModel.Locked = true;
                var locked = Open(lockedModel);
                var bottom = Open(Fence("Bottom", 100, 466, 300, 120));
                Settle();
                var before = (Px(locked).Top, Px(bottom).Top);
                top.ToggleCollapsed();
                Settle();
                Assert.True((Px(locked).Top, Px(bottom).Top) == before, "FENCE-090 a locked fence isn't pulled along, and splits the stack");
                top.ToggleCollapsed();
                Settle();

                locked.Hide();
                var top2 = Open(Fence("Top2", 500, 100, 300, 200));
                var hidden = Open(Fence("Hidden", 500, 308, 300, 150));
                var under = Open(Fence("Under", 500, 308, 300, 150));
                Settle();
                hidden.Hide();
                var underBefore = Px(under).Top;
                top2.ToggleCollapsed();
                Settle();
                Assert.True(Px(under).Top < underBefore - 10, "FENCE-090 a shown fence in the same spot is pulled up");
                hidden.Show();
                Ui.Pump(100);
                // FENCE-090 the hidden one wasn't moved (it isn't part of the stack)
                Assert.Equal(underBefore, Px(hidden).Top, 0);
            });
        }

        [Fact]
        public void With_keep_stacks_together_off_nothing_moves_along()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions { MoveStacksTogether = false };
                var top = Open(Fence("Top", 100, 100, 300, 200));
                var below = Open(Fence("Below", 100, 308, 300, 150));
                Settle();
                var before = Px(below);
                top.ToggleCollapsed();
                Settle();
                // FENCE-091 the fence below stays
                Assert.Equal(before, Px(below));

                FenceWindow.Options = new AppOptions { MoveStacksTogether = false, DragStacksTogether = true };
                top.ToggleCollapsed();
                Settle();
                SpecUi.Drag(top, SpecUi.R(Px(top), 60, 40));
                // FENCE-092 with stacks off a drag takes nothing along
                Assert.Equal(before, Px(below));
            });
        }

        [Fact]
        public void Dragging_the_bottom_edge_or_fitting_moves_the_stack_below()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var top = Open(Fence("Top", 100, 100, 300, 200));
                var below = Open(Fence("Below", 100, 308, 300, 150));
                Settle();
                double s = Scale(top);
                var before = Px(below);
                int grow = (int)Math.Round(50 * s);

                SpecUi.Resize(top, 6 /*WMSZ_BOTTOM*/, 0, grow);
                Settle();
                // FENCE-091 pushed down as far as the bottom edge went
                Assert.InRange(Px(below).Top - before.Top, grow - 2, grow + 2);

                top.AddItems(SpecUi.Files(16));
                Settle();
                before = Px(below);
                double height = top.ActualHeight;
                SpecUi.Click(SpecUi.Item(top.FenceMenu, "Fit to contents"));
                Settle();
                double change = (top.ActualHeight - height) * s;
                Assert.True(change > 10, "the fence grew");
                // FENCE-091 fitting pushes the stack down
                Assert.InRange(Px(below).Top - before.Top, change - 2, change + 2);
            });
        }

        [Fact]
        public void Alt_drag_moves_the_whole_stack_and_with_drag_the_whole_stack_just_the_fence()
        {
            Ui.Run(() =>
            {
                FenceWindow.Options = new AppOptions();
                var above = Open(Fence("Above", 100, 100, 300, 150));
                var middle = Open(Fence("Middle", 100, 258, 300, 150));
                var below = Open(Fence("Below", 100, 416, 300, 150));
                var apart = Open(Fence("Apart", 600, 100, 300, 150));
                Settle();
                var start = (Px(above), Px(below), Px(apart));

                using (SpecUi.Hold(SpecUi.VK_MENU))
                    SpecUi.Drag(middle, SpecUi.R(Px(middle), 40, 30));
                Assert.True(Px(above).Left == start.Item1.Left + 40 && Px(above).Top == start.Item1.Top + 30,
                            "FENCE-092 Alt-drag takes the fence above along");
                Assert.True(Px(below).Left == start.Item2.Left + 40 && Px(below).Top == start.Item2.Top + 30,
                            "FENCE-092 Alt-drag takes the fence below along");
                // FENCE-092 a fence outside the stack never moves
                Assert.Equal(start.Item3, Px(apart));

                FenceWindow.Options = new AppOptions { DragStacksTogether = true };
                start = (Px(above), Px(below), Px(apart));
                using (SpecUi.Hold(SpecUi.VK_MENU))
                    SpecUi.Drag(middle, SpecUi.R(Px(middle), 40, 30));
                // FENCE-092 with Drag the whole stack on, Alt-drag moves just the fence
                Assert.Equal(start.Item1, Px(above));
                // FENCE-092 and not the one below
                Assert.Equal(start.Item2, Px(below));
            });
        }

        // ---------- The app itself (sandbox) ----------

        [Fact]
        public void New_fence_gets_the_first_free_number_and_is_saved_right_away()
        {
            var (sandbox, desktop, data) = Sandboxed.New();
            var notes = Path.Combine(desktop, "Notes.txt");
            var old = Path.Combine(desktop, "Old.txt");
            File.WriteAllText(notes, "x");
            File.WriteAllText(old, "x");
            File.WriteAllText(Path.Combine(data, "config.json"), JsonSerializer.Serialize(new
            {
                Fences = new object[]
                {
                    new { Name = "FENCE 1", ItemPaths = new[] { notes }, Left = 120, Top = 120, Width = 400, Height = 240 },
                    new { Name = "Fence 3", ItemPaths = Array.Empty<string>(), Left = 560, Top = 120, Width = 400, Height = 240 },
                    new { Name = "Old", ItemPaths = new[] { old }, Left = 120, Top = 420, Width = 400, Height = 240, Closed = true },
                },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
            }));

            using var app = Sandboxed.Start(sandbox);
            try
            {
                var main = Sandboxed.WaitForWindow(app.Id, "Pickets");
                Sandboxed.WaitForWindow(app.Id, "FENCE 1 fence");
                Assert.True(Sandboxed.FindWindow(app.Id, "Old fence") == null, "FENCE-082 a closed fence stays closed after a restart");

                var newFence = Sandboxed.Retry(() => main.FindAll(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button))
                    .Cast<AutomationElement>().FirstOrDefault(b => b.Current.Name.StartsWith("New fence", StringComparison.Ordinal)));
                var pointer = System.Windows.Forms.Cursor.Position;
                ((InvokePattern)newFence.GetCurrentPattern(InvokePattern.Pattern)).Invoke();

                var made = Sandboxed.WaitForWindow(app.Id, "Fence 2 fence");
                var saved = Sandboxed.Retry(() =>
                {
                    var text = File.ReadAllText(Path.Combine(data, "config.json"));
                    return text.Contains("\"Fence 2\"") ? text : null;
                });
                Assert.True(saved.Contains("\"Fence 2\""), "FENCE-002 saved right away, before Pickets quits");

                var box = made.Current.BoundingRectangle;
                double s = box.Width / 420;
                var area = System.Windows.Forms.Screen.FromPoint(pointer).WorkingArea;
                bool roomForIt = pointer.X - 40 * s >= area.Left && pointer.Y - 16 * s >= area.Top &&
                                 pointer.X - 40 * s + 420 * s <= area.Right && pointer.Y - 16 * s + 260 * s <= area.Bottom;
                if (roomForIt && System.Windows.Forms.Cursor.Position == pointer)
                {
                    // FENCE-003 40 px left of the pointer
                    Assert.InRange(box.Left, pointer.X - 40 * s - 2, pointer.X - 40 * s + 2);
                    // FENCE-003 16 px above it
                    Assert.InRange(box.Top, pointer.Y - 16 * s - 2, pointer.Y - 16 * s + 2);
                }

                ((WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern)).Close();
                Assert.True(app.WaitForExit(20000), "Pickets didn't quit.");

                using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "config.json")));
                var fences = config.RootElement.GetProperty("Fences").EnumerateArray().ToList();
                var fence2 = fences.Single(f => f.GetProperty("Name").GetString() == "Fence 2");
                // FENCE-002 420 wide
                Assert.Equal(420, fence2.GetProperty("Width").GetDouble());
                // FENCE-002 260 high
                Assert.Equal(260, fence2.GetProperty("Height").GetDouble());
                Assert.False(fence2.GetProperty("Collapsed").GetBoolean(), "FENCE-002 open");
                // FENCE-002 empty
                Assert.Equal(0, fence2.GetProperty("ItemPaths").GetArrayLength());

                var oldFence = fences.Single(f => f.GetProperty("Name").GetString() == "Old");
                Assert.True(oldFence.GetProperty("Closed").GetBoolean(), "FENCE-082 still closed");
                // FENCE-082 with its items
                Assert.Equal(new[] { old }, oldFence.GetProperty("ItemPaths").EnumerateArray().Select(p => p.GetString()));
            }
            finally
            {
                if (!app.HasExited) app.Kill();
                Ui.DeleteTempFolders();
            }
        }

        [Fact]
        public void Delete_fence_asks_first_and_gives_the_items_to_the_Desktop_fence()
        {
            var (sandbox, desktop, data) = Sandboxed.New();
            var notes = Path.Combine(desktop, "Notes.txt");
            File.WriteAllText(notes, "x");
            File.WriteAllText(Path.Combine(data, "config.json"), JsonSerializer.Serialize(new
            {
                Fences = new[] { new { Name = "Work", ItemPaths = new[] { notes }, Left = 120, Top = 120, Width = 400, Height = 240 } },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
            }));

            using var app = Sandboxed.Start(sandbox);
            try
            {
                var main = Sandboxed.WaitForWindow(app.Id, "Pickets");
                Sandboxed.WaitForWindow(app.Id, "Work fence");

                AutomationElement DeleteButton() => Sandboxed.Retry(() => main.FindAll(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button))
                    .Cast<AutomationElement>()
                    .FirstOrDefault(b => b.Current.Name == "Delete fence…" || b.Current.HelpText == "Delete fence…"));

                ((InvokePattern)DeleteButton().GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                var ask = Sandboxed.Retry(() => Sandboxed.FindWindow(app.Id, "Delete Fence"));
                var said = string.Join("\n", ask.FindAll(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text))
                    .Cast<AutomationElement>().Select(t => t.Current.Name));
                Assert.True(said.Contains("Delete fence “Work”?"), "FENCE-084 it asks first: " + said);
                Assert.True(said.Contains("Nothing is deleted from your desktop") && said.Contains("move to the “Desktop” fence"),
                            "FENCE-084 it says where the items go: " + said);
                Sandboxed.Click(ask, "Cancel");
                Thread.Sleep(800);
                Assert.True(Sandboxed.FindWindow(app.Id, "Work fence") != null, "FENCE-084 Cancel keeps the fence");

                ((InvokePattern)DeleteButton().GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                Sandboxed.Click(Sandboxed.Retry(() => Sandboxed.FindWindow(app.Id, "Delete Fence")), "OK");
                var desktopFence = Sandboxed.WaitForWindow(app.Id, "Desktop fence");
                // FENCE-085 the items went to the Desktop fence
                Assert.Equal(new[] { "Notes.txt" }, Sandboxed.TileNames(desktopFence, "Desktop"));
                Assert.True(Sandboxed.Retry(() => Sandboxed.FindWindow(app.Id, "Work fence") == null ? "gone" : null) == "gone",
                            "FENCE-085 the fence is gone");
                Assert.True(File.Exists(notes), "FENCE-085 nothing is deleted from disk");

                ((WindowPattern)main.GetCurrentPattern(WindowPattern.Pattern)).Close();
                Assert.True(app.WaitForExit(20000), "Pickets didn't quit.");
                using var config = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "config.json")));
                var fences = config.RootElement.GetProperty("Fences").EnumerateArray().ToList();
                Assert.True(fences.All(f => f.GetProperty("Name").GetString() != "Work"), "FENCE-085 removed from config.json");
                // FENCE-085 the Desktop fence holds the items
                Assert.Equal(new[] { notes }, fences.Single(f => f.GetProperty("Name").GetString() == "Desktop")
                                                     .GetProperty("ItemPaths").EnumerateArray().Select(p => p.GetString()));
            }
            finally
            {
                if (!app.HasExited) app.Kill();
                Ui.DeleteTempFolders();
            }
        }
    }
}
