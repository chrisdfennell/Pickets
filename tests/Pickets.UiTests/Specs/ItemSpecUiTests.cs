using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Pickets.Controls;
using Pickets.Services;
using Xunit;

namespace Pickets.UiTests.ItemFindSpecs
{
    /// <summary>Helpers for the ITEM and FIND spec tests: real fence windows, keys raised on them,
    /// modifier keys held for this thread only, dialogs answered automatically, and the Pickets
    /// window's item handling without starting the whole app.</summary>
    internal static class Spec
    {
        public const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        public static object? Call(object target, string method, params object?[] args)
        {
            var type = target as Type ?? target.GetType();
            var m = type.GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length);
            try { return m.Invoke(target is Type ? null : target, args); }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                throw;
            }
        }

        public static T Get<T>(object target, string member)
        {
            var type = target as Type ?? target.GetType();
            for (var t = type; t != null; t = t.BaseType)
            {
                var f = t.GetField(member, Any | BindingFlags.DeclaredOnly);
                if (f != null) return (T)f.GetValue(target is Type ? null : target)!;
                var p = t.GetProperty(member, Any | BindingFlags.DeclaredOnly);
                if (p != null) return (T)p.GetValue(target is Type ? null : target)!;
            }
            throw new MissingMemberException(type.Name, member);
        }

        public static void Set(object target, string member, object? value)
        {
            var type = target as Type ?? target.GetType();
            for (var t = type; t != null; t = t.BaseType)
            {
                var f = t.GetField(member, Any | BindingFlags.DeclaredOnly);
                if (f != null) { f.SetValue(target is Type ? null : target, value); return; }
                var p = t.GetProperty(member, Any | BindingFlags.DeclaredOnly);
                if (p != null) { p.SetValue(target is Type ? null : target, value); return; }
            }
            throw new MissingMemberException(type.Name, member);
        }

        /// <summary>Runs a test body on a UI thread with fresh options and no app wiring, and puts
        /// the shared static state back afterwards.</summary>
        public static void Run(Action body) => Ui.Run(() =>
        {
            Reset();
            FenceWindow.Options = new AppOptions();
            try { body(); }
            finally
            {
                if (FencesInFront.IsActive) FencesInFront.Exit();
                foreach (var m in OpenMenus()) m.IsOpen = false;
                System.Windows.Input.Mouse.Capture(null);
                Ui.Pump(200); // let closed menus finish closing while this thread still pumps
                foreach (var w in Windows().Where(w => w is SearchWindow || w is QuickLookWindow || w is MessageDialog || w is InputDialog))
                    try { w.Close(); } catch { /* already closing */ }
                Reset();
            }
        });

        private static void Reset()
        {
            FenceWindow.RequestAssignItems = null;
            FenceWindow.RequestUndoable = null;
            FenceWindow.RequestUndo = null;
            FenceWindow.RequestDeleteSelected = null;
            FenceWindow.RequestOpenSelected = null;
            FenceWindow.RequestRemoveSelected = null;
            FenceWindow.RequestNewFenceWithItems = null;
        }

        public static FenceModel Model(string name, double left = 100, double top = 100, double width = 420, double height = 260) =>
            new() { Name = name, Left = left, Top = top, Width = width, Height = height };

        public static FenceModel Tabbed(string name, params string[] tabs)
        {
            var m = Model(name);
            foreach (var t in tabs) m.Tabs.Add(new FenceTab { Name = t });
            return m;
        }

        public static FenceWindow Open(FenceModel model)
        {
            var w = new FenceWindow(model);
            w.Show();
            return w;
        }

        public static FenceModel ModelOf(FenceWindow f) => Get<FenceModel>(f, "_model");

        public static void Settle() => Ui.Pump(400);

        public static string File(string dir, string name, string text = "x")
        {
            var p = Path.Combine(dir, name);
            System.IO.File.WriteAllText(p, text);
            return p;
        }

        public static string[] Names(FenceWindow f) => f.ItemsSource.Select(i => i.DisplayName).ToArray();
        public static string[] Selected(FenceWindow f) => f.ItemsSource.Where(i => i.IsSelected).Select(i => i.DisplayName).ToArray();
        public static FenceItem Item(FenceWindow f, string name) => f.ItemsSource.First(i => i.DisplayName == name);

        /// <summary>Records undo steps (and runs them), as the Pickets window does.</summary>
        public static List<string> RecordUndo()
        {
            var steps = new List<string>();
            FenceWindow.RequestUndoable = (d, a) => { steps.Add(d); a(); };
            return steps;
        }

        // ----- keys -----
        [DllImport("user32.dll")] private static extern bool GetKeyboardState(byte[] state);
        [DllImport("user32.dll")] private static extern bool SetKeyboardState(byte[] state);

        /// <summary>Holds Ctrl, Shift and/or Alt for this thread only (SetKeyboardState never touches
        /// the real keyboard or other programs), so Keyboard.Modifiers sees them.</summary>
        public static IDisposable Hold(ModifierKeys mods)
        {
            var state = new byte[256];
            GetKeyboardState(state);
            if (mods.HasFlag(ModifierKeys.Control)) { state[0x11] = 0x80; state[0xA2] = 0x80; }
            if (mods.HasFlag(ModifierKeys.Shift)) { state[0x10] = 0x80; state[0xA0] = 0x80; }
            if (mods.HasFlag(ModifierKeys.Alt)) { state[0x12] = 0x80; state[0xA4] = 0x80; }
            SetKeyboardState(state);
            return new Undo(() =>
            {
                foreach (var vk in new[] { 0x10, 0x11, 0x12, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5 }) state[vk] = 0;
                SetKeyboardState(state);
            });
        }

        private sealed class Undo : IDisposable
        {
            private readonly Action _a;
            public Undo(Action a) => _a = a;
            public void Dispose() => _a();
        }

        public static KeyEventArgs Key(Window sourceOf, Key key, RoutedEvent evt) =>
            new(Keyboard.PrimaryDevice, PresentationSource.FromVisual(sourceOf)!, 0, key) { RoutedEvent = evt };

        /// <summary>Raises PreviewKeyDown and then KeyDown for <paramref name="key"/> on the window,
        /// as a key press does. Returns whether it was handled.</summary>
        public static bool Press(Window w, Key key)
        {
            var preview = Key(w, key, Keyboard.PreviewKeyDownEvent);
            w.RaiseEvent(preview);
            if (preview.Handled) return true;
            var down = Key(w, key, Keyboard.KeyDownEvent);
            w.RaiseEvent(down);
            return down.Handled;
        }

        public static bool Press(Window w, Key key, ModifierKeys mods)
        {
            using (Hold(mods)) return Press(w, key);
        }

        // ----- windows open right now (modal dialogs, menus) -----
        public static List<Window> Windows() =>
            PresentationSource.CurrentSources.OfType<HwndSource>().Select(s => s.RootVisual).OfType<Window>().ToList();

        public static List<ContextMenu> OpenMenus() =>
            PresentationSource.CurrentSources.OfType<HwndSource>()
                .Select(s => s.RootVisual).Where(v => v != null)
                .SelectMany(v => Descendants(v!)).OfType<ContextMenu>().Where(m => m.IsOpen).Distinct().ToList();

        public static IEnumerable<DependencyObject> Descendants(DependencyObject root)
        {
            yield return root;
            int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < n; i++)
                foreach (var d in Descendants(System.Windows.Media.VisualTreeHelper.GetChild(root, i)))
                    yield return d;
        }

        public static string[] Headers(ItemsControl menu) =>
            menu.Items.Cast<object>().Select(o => o is MenuItem mi ? Convert.ToString(mi.Header)! : "—").ToArray();

        public static void ClickItem(MenuItem item) => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, item));

        /// <summary>Runs <paramref name="action"/>; every message box or input dialog it shows is handed
        /// to <paramref name="answer"/>, which closes it. Returns the dialogs seen.</summary>
        public static List<Window> Answering(Action action, Action<Window> answer)
        {
            var seen = new List<Window>();
            var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) };
            timer.Tick += (_, __) =>
            {
                foreach (var w in Windows())
                    if ((w is MessageDialog || w is InputDialog) && w.IsVisible && !seen.Contains(w))
                    {
                        seen.Add(w);
                        answer(w);
                    }
            };
            timer.Start();
            try { action(); }
            finally { timer.Stop(); }
            return seen;
        }

        public static string Text(Window dialog) =>
            dialog is MessageDialog m ? Get<TextBlock>(m, "MessageText").Text
            : dialog is InputDialog i ? Get<TextBox>(i, "InputBox").Text : "";

        public static Button[] Buttons(Window dialog) => Get<StackPanel>(dialog, "ButtonRow").Children.OfType<Button>().ToArray();

        /// <summary>Clicks the message box's button with this text (OK, Cancel, Yes, No).</summary>
        public static void Click(Window dialog, string button) =>
            Buttons(dialog).First(b => Equals(b.Content, button))
                .RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        /// <summary>Types <paramref name="value"/> into an input dialog and presses OK (null: Cancel).</summary>
        public static void Enter(Window dialog, string? value)
        {
            if (value != null) Get<TextBox>(dialog, "InputBox").Text = value;
            ((InputDialog)dialog).DialogResult = value != null;
        }

        public static void Ok(Window dialog)
        {
            if (dialog is InputDialog) Enter(dialog, null);
            else dialog.Close();
        }

        public static MouseButtonEventArgs Mouse(RoutedEvent evt, MouseButton button = MouseButton.Left) =>
            new(System.Windows.Input.Mouse.PrimaryDevice, 0, button) { RoutedEvent = evt };

        /// <summary>A stand-in for a tile: an element whose DataContext is the item.</summary>
        public static FrameworkElement Tile(FenceItem item) => new Border { DataContext = item };

        public static System.Windows.DragEventArgs Drag(System.Windows.IDataObject data, DependencyObject target)
        {
            var ctor = typeof(System.Windows.DragEventArgs).GetConstructors(Any).First(c => c.GetParameters().Length == 5);
            var e = (System.Windows.DragEventArgs)ctor.Invoke(new object[]
            {
                data, DragDropKeyStates.None, DragDropEffects.Move | DragDropEffects.Copy | DragDropEffects.Link, target, new Point(0, 0)
            });
            e.RoutedEvent = System.Windows.DragDrop.DropEvent;
            return e;
        }

        public static System.Windows.DataObject FenceTiles(params string[] paths)
        {
            var d = new System.Windows.DataObject();
            d.SetData("Pickets.ItemPaths", paths);
            return d;
        }

        public static System.Windows.DataObject Files(params string[] paths)
        {
            var d = new System.Windows.DataObject();
            d.SetData(System.Windows.DataFormats.FileDrop, paths);
            return d;
        }

        public static void Drop(FenceWindow on, System.Windows.IDataObject data, FenceWindow? from)
        {
            Set(typeof(FenceWindow), "_dragSource", from);
            try { Call(on, "FenceWindow_Drop", on, Drag(data, on)); }
            finally { Set(typeof(FenceWindow), "_dragSource", null); }
        }

        // ----- window styles -----
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
        public static bool IsTopmost(Window w) => (GetWindowLongPtr(new WindowInteropHelper(w).Handle, -20).ToInt64() & 0x8) != 0;
    }

    /// <summary>The Pickets window's item handling (moving between fences, Remove from fence, Delete
    /// across fences, Move to new fence, search, fences in front) without starting the app: a
    /// MainWindow that was never constructed, given just the fields those methods use. Its
    /// settings go to a temp folder, never to the real %AppData%\Pickets.</summary>
    internal sealed class Hub
    {
        public readonly MainWindow W;
        public readonly string ConfigPath;

        public Hub()
        {
            W = (MainWindow)RuntimeHelpers.GetUninitializedObject(typeof(MainWindow));
            Spec.Set(W, "_dispatcher", Dispatcher.CurrentDispatcher);
            Spec.Set(W, "_config", new AppConfig());
            ConfigPath = Path.Combine(Ui.TempFolder(), "config.json");
            Spec.Set(W, "_configPath", ConfigPath);
            Spec.Set(W, "_openWindows", new List<FenceWindow>());
            Spec.Set(W, "_undo", new UndoHistory());
        }

        public List<FenceWindow> Windows => Spec.Get<List<FenceWindow>>(W, "_openWindows");
        public List<FenceModel> Fences => Spec.Get<AppConfig>(W, "_config").Fences;
        public string? NextUndo => Spec.Get<UndoHistory>(W, "_undo").NextDescription;

        public FenceWindow Add(FenceModel m, bool show = true)
        {
            Fences.Add(m);
            var w = new FenceWindow(m);
            Spec.Call(W, "HookFenceWindow", w, m);
            Windows.Add(w);
            if (show) w.Show();
            return w;
        }

        public object? Call(string method, params object?[] args) => Spec.Call(W, method, args);
    }

    public class ItemSpecUiTests
    {
        private static string Desktop(int i) => Sandbox.DesktopRoots[i];

        // ----- Which items a fence shows -----
        [Fact]
        public void A_fence_shows_its_items_once_each_and_skips_blanks()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var a = Spec.File(dir, "a.txt");
                var b = Spec.File(dir, "b.txt");
                var m = Spec.Model("Work");
                m.ItemPaths.AddRange(new[] { a, "  ", b });
                var f = Spec.Open(m);
                Assert.True(Spec.Names(f).SequenceEqual(new[] { "a.txt", "b.txt" }), "ITEM-001 one tile per saved path, blanks skipped");

                int changed = 0;
                f.Changed += (_, __) => changed++;
                f.AddItems(new[] { a.ToUpperInvariant(), "", b });
                Assert.True(changed == 0 && m.ItemPaths.Count == 3, "ITEM-004 paths the fence holds (any case) and blanks aren't added");
                var c = Spec.File(dir, "c.txt");
                f.AddItems(new[] { c });
                Assert.True(changed == 1 && Spec.Names(f).Contains("c.txt"), "ITEM-004 a new item is added, shown and saved");

                Assert.True(f.OwnsPath(c.ToUpperInvariant()), "ITEM-005 the fence recognizes its path whatever its case");
                Assert.True(f.RemoveItemPath(c.ToUpperInvariant()) && !m.ItemPaths.Contains(c) && changed == 2, "ITEM-005 removing takes it off and saves");
                Assert.True(!f.RemoveItemPath(c) && changed == 2, "ITEM-005 removing a path the fence doesn't hold changes nothing");
            });
        }

        [Fact]
        public void New_items_land_on_the_tab_showing_and_leave_every_tab_when_removed()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var a = Spec.File(dir, "a.txt");
                var m = Spec.Tabbed("Work", "Main", "Old");
                m.ItemPaths.Add(a);
                m.ActiveTab = 1;
                var f = Spec.Open(m);
                var b = Spec.File(dir, "b.txt");
                f.AddItems(new[] { b });
                Assert.True(FenceTabs.TabOf(m, b) == 1, "ITEM-004 a new item goes on the tab that is showing");
                Assert.True(Spec.Names(f).SequenceEqual(new[] { "b.txt" }), "ITEM-001 with tabs only the active tab's items show");
                f.RemoveItemPath(b);
                Assert.True(!m.Tabs[1].ItemPaths.Contains(b, StringComparer.OrdinalIgnoreCase), "ITEM-005 a removed item leaves every tab");
            });
        }

        [Fact]
        public void A_system_monitor_never_takes_items()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = new FenceModel
                {
                    Name = "PC",
                    IsMonitor = true,
                    Left = 100,
                    Top = 100,
                    Width = 300,
                    Height = 200,
                    Tiles = new() { new MonitorTileConfig { Kind = MonitorMetrics.Clock } }
                };
                var f = Spec.Open(m);
                f.AddItems(new[] { Spec.File(dir, "a.txt") });
                Assert.True(m.ItemPaths.Count == 0, "ITEM-004 a system monitor never takes items");
            });
        }

        [Fact]
        public void Tiles_show_at_once_and_their_icons_and_details_follow()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Spec.Open(Spec.Model("Work"));
                Assert.True(Spec.Get<TextBlock>(f, "EmptyHint").Visibility == Visibility.Visible &&
                            Spec.Get<TextBlock>(f, "EmptyHint").Text == "Drag items here", "ITEM-007 an empty fence says Drag items here");
                f.AddItems(new[] { Spec.File(dir, "a.txt") });
                var item = f.ItemsSource.Single();
                Assert.True(item.Icon == null && item.Details == "", "ITEM-006 the tile is there before its icon");
                Assert.True(Ui.WaitUntil(() => item.Icon != null && item.Details.Length > 0), "ITEM-006 the icon and details fill in afterwards");
                Assert.True(Spec.Get<TextBlock>(f, "EmptyHint").Visibility != Visibility.Visible, "ITEM-007 the hint goes once there are items");
            });
        }

        // The same picture as the file's icon, and not its thumbnail.
        private static bool ShowsIcon(FenceItem item)
        {
            static byte[] Pixels(System.Windows.Media.ImageSource? image)
            {
                var src = new System.Windows.Media.Imaging.FormatConvertedBitmap((System.Windows.Media.Imaging.BitmapSource)image!, System.Windows.Media.PixelFormats.Bgra32, null, 0);
                var bytes = new byte[src.PixelWidth * src.PixelHeight * 4];
                src.CopyPixels(bytes, src.PixelWidth * 4, 0);
                return bytes;
            }
            return Pixels(item.Icon).SequenceEqual(Pixels(Pickets.Services.IconHelper.GetImageSourceForPath(item.Path)));
        }

        [Fact]
        public void Pictures_show_thumbnails_only_while_thumbnails_are_on()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var png = Path.Combine(dir, "red.png");
                Png.Write(png);
                var f = Spec.Open(Spec.Model("Pics"));
                f.AddItems(new[] { png });
                Assert.True(Ui.WaitUntil(() => f.ItemsSource[0].Icon != null), "the picture got an image");
                Assert.True(!ShowsIcon(f.ItemsSource[0]), "ITEM-130 with thumbnails on a picture shows its thumbnail, not its icon");
                var clip = Path.Combine(dir, "broken.mp4");
                System.IO.File.WriteAllText(clip, "not really a video");
                f.AddItems(new[] { clip });
                var video = Spec.Item(f, "broken.mp4");
                Assert.True(Ui.WaitUntil(() => video.Icon != null) && ShowsIcon(video), "ITEM-131 a video without a thumbnail falls back to its icon");

                FenceWindow.Options = new AppOptions { ShowThumbnails = false };
                f.RefreshItems();
                Assert.True(Ui.WaitUntil(() => f.ItemsSource[0].Icon != null), "the picture got an image");
                Assert.True(ShowsIcon(f.ItemsSource[0]), "ITEM-130 with thumbnails off a picture shows its icon");
            });
        }

        // ----- Sort order -----
        private static (FenceWindow F, FenceModel M) SortFence(string dir)
        {
            var now = DateTime.UtcNow;
            var b = Spec.File(dir, "b.TXT", new string('b', 300));
            var a = Spec.File(dir, "A.doc", new string('a', 100));
            var c = Spec.File(dir, "c.bin", new string('c', 200));
            var d = Directory.CreateDirectory(Path.Combine(dir, "Dir")).FullName;
            System.IO.File.SetLastWriteTimeUtc(b, now.AddDays(-3));
            System.IO.File.SetLastWriteTimeUtc(a, now.AddDays(-1));
            System.IO.File.SetLastWriteTimeUtc(c, now.AddDays(-2));
            Directory.SetLastWriteTimeUtc(d, now.AddDays(-10));
            var m = Spec.Model("Sorted");
            m.ItemPaths.AddRange(new[] { c, d, a, b });
            return (Spec.Open(m), m);
        }

        private static string[] SortedBy(FenceWindow f, string tag)
        {
            Spec.Call(f, "Sort_Click", new MenuItem { Tag = tag }, new RoutedEventArgs());
            return Spec.Names(f);
        }

        [Fact]
        public void Each_sort_puts_the_tiles_in_its_order()
        {
            Spec.Run(() =>
            {
                var (f, m) = SortFence(Ui.TempFolder());
                Assert.True(Spec.Names(f).SequenceEqual(new[] { "A.doc", "b.TXT", "c.bin", "Dir" }), "ITEM-011 Name sorts by name ignoring case (the default)");
                int changed = 0;
                f.Changed += (_, __) => changed++;
                Assert.True(SortedBy(f, "Type").SequenceEqual(new[] { "Dir", "c.bin", "A.doc", "b.TXT" }), "ITEM-012 Type sorts by extension, then name");
                Assert.True(SortedBy(f, "DateModified").SequenceEqual(new[] { "A.doc", "c.bin", "b.TXT", "Dir" }), "ITEM-013 newest first");
                Assert.True(SortedBy(f, "Size").SequenceEqual(new[] { "b.TXT", "c.bin", "A.doc", "Dir" }), "ITEM-014 largest first, folders as 0");
                Assert.True(m.Sort == FenceSort.Size && changed == 3, "ITEM-010 the sort is saved with the fence");
                Spec.Call(f, "RefreshMenuChecks");
                var sizeItem = Spec.Get<MenuItem>(f, "SortMenu").Items.OfType<MenuItem>().Single(i => Equals(i.Tag, "Size"));
                Assert.True(sizeItem.IsChecked, "ITEM-010 the active sort is ticked");
                Assert.True(SortedBy(f, "Manual").SequenceEqual(new[] { "c.bin", "Dir", "A.doc", "b.TXT" }), "ITEM-015 Manual keeps the saved order");
                Assert.True(SortedBy(f, "Name").SequenceEqual(new[] { "A.doc", "b.TXT", "c.bin", "Dir" }), "ITEM-011 back to Name");
            });
        }

        // ----- Custom order -----
        [Fact]
        public void Dragging_tiles_within_a_fence_rearranges_them()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                foreach (var n in new[] { "a", "b", "c", "d", "e" }) m.ItemPaths.Add(Spec.File(dir, n + ".txt"));
                var f = Spec.Open(m);
                var steps = Spec.RecordUndo();
                Spec.Call(f, "ReorderItems", new[] { m.ItemPaths[3], m.ItemPaths[1] }, Spec.Item(f, "a.txt"));
                Assert.True(Spec.Names(f).SequenceEqual(new[] { "b.txt", "d.txt", "a.txt", "c.txt", "e.txt" }),
                            "ITEM-020 the dragged tiles go just before the drop target, in their own order");
                Assert.True(m.Sort == FenceSort.Manual && Path.GetFileName(m.ItemPaths[0]) == "b.txt", "ITEM-020 Manual sort, order saved");
                Assert.True(steps.SequenceEqual(new[] { "Rearrange items" }), "ITEM-023 one undo step named Rearrange items");
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "b.txt", "d.txt" }), "ITEM-023 the moved tiles stay selected");

                Spec.Call(f, "ReorderItems", new[] { m.ItemPaths[2] }, Spec.Item(f, "a.txt"));
                Assert.True(steps.Count == 1 && Spec.Names(f)[2] == "a.txt", "ITEM-022 dropping a tile on itself changes nothing");

                Spec.Drop(f, Spec.FenceTiles(Spec.Item(f, "b.txt").Path), from: f);
                Assert.True(Spec.Names(f).Last() == "b.txt", "ITEM-020 dropped on empty space they go to the end");
            });
        }

        [Fact]
        public void Rearranging_starts_from_what_is_on_screen()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Tabbed("Work", "Main", "Other");
                var big = Spec.File(dir, "a-big.txt", new string('x', 300));
                var mid = Spec.File(dir, "b-mid.txt", new string('x', 200));
                var small = Spec.File(dir, "c-small.txt", new string('x', 100));
                var other = Spec.File(dir, "0-other.txt");
                m.ItemPaths.AddRange(new[] { other, small, mid, big });
                m.Tabs[1].ItemPaths.Add(other);
                m.Sort = FenceSort.Size;
                var f = Spec.Open(m);
                Spec.Call(f, "ReorderItems", new[] { mid }, null);
                Assert.True(m.ItemPaths.SequenceEqual(new[] { big, small, other, mid }),
                            "ITEM-021 the new order starts from the screen's (size) order followed by the other tab's items: "
                            + string.Join(", ", m.ItemPaths.Select(Path.GetFileName)));
            });
        }

        // ----- Selection -----
        private static FenceWindow Abc(string dir, string name = "Work", double left = 100)
        {
            var m = Spec.Model(name, left);
            foreach (var n in new[] { "a", "b", "c" }) m.ItemPaths.Add(Spec.File(dir, name + "-" + n + ".txt"));
            var f = Spec.Open(m);
            Spec.Settle();
            return f;
        }

        private static void Down(FenceWindow f, FenceItem item) =>
            Spec.Call(f, "Item_MouseLeftButtonDown", Spec.Tile(item), Spec.Mouse(UIElement.MouseLeftButtonDownEvent));

        private static void Up(FenceWindow f, FenceItem item) =>
            Spec.Call(f, "Item_MouseLeftButtonUp", Spec.Tile(item), Spec.Mouse(UIElement.MouseLeftButtonUpEvent));

        [Fact]
        public void Clicks_select_one_tile_and_ctrl_clicks_add_and_remove()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Abc(dir);
                var g = Abc(dir, "Home", 600);
                g.ItemsSource[0].IsSelected = true;

                Down(f, f.ItemsSource[0]); Up(f, f.ItemsSource[0]);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-a.txt" }) && g.SelectedCount == 0,
                            "ITEM-030 a click selects only that tile and clears the other fences");

                using (Spec.Hold(ModifierKeys.Control))
                {
                    Down(f, f.ItemsSource[2]); Up(f, f.ItemsSource[2]);
                    Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-a.txt", "Work-c.txt" }), "ITEM-031 Ctrl+click adds a tile");
                    Down(f, f.ItemsSource[0]); Up(f, f.ItemsSource[0]);
                    Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-c.txt" }), "ITEM-031 Ctrl+click takes a selected tile out");
                }
            });
        }

        [Fact]
        public void Pressing_on_part_of_a_selection_keeps_it_until_the_button_comes_up()
        {
            Spec.Run(() =>
            {
                var f = Abc(Ui.TempFolder());
                f.ItemsSource[0].IsSelected = f.ItemsSource[1].IsSelected = true;
                Down(f, f.ItemsSource[1]);
                Assert.True(f.SelectedCount == 2, "ITEM-032 the selection stays while the button is down, ready to drag");
                Up(f, f.ItemsSource[1]);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-b.txt" }), "ITEM-032 a click without a drag leaves only that tile");
            });
        }

        private static Rect Bounds(FenceWindow f, int index)
        {
            var items = Spec.Get<FenceItemsControl>(f, "Items");
            var layer = Spec.Get<Canvas>(f, "MarqueeLayer");
            var c = (FrameworkElement)items.ItemContainerGenerator.ContainerFromIndex(index);
            return c.TransformToVisual(layer).TransformBounds(new Rect(0, 0, c.ActualWidth, c.ActualHeight));
        }

        private static void Band(FenceWindow f, Rect around)
        {
            var scroller = Spec.Get<ScrollViewer>(f, "Scroller");
            var down = Spec.Mouse(UIElement.PreviewMouseLeftButtonDownEvent);
            scroller.RaiseEvent(down);
            try
            {
                Spec.Set(f, "_marqueeStart", new Point(around.Left, around.Top));
                Spec.Call(f, "UpdateMarquee", new Point(around.Right, around.Bottom));
                Spec.Call(f, "SelectWithinMarquee");
            }
            finally { scroller.RaiseEvent(Spec.Mouse(UIElement.PreviewMouseLeftButtonUpEvent)); }
        }

        private static Rect Middle(Rect r) => new(r.X + r.Width / 2 - 2, r.Y + r.Height / 2 - 2, 4, 4);

        [Fact]
        public void A_rubber_band_selects_what_it_touches()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Abc(dir);
                var g = Abc(dir, "Home", 600);
                g.ItemsSource[0].IsSelected = true;
                f.ItemsSource[0].IsSelected = true;

                Band(f, Middle(Bounds(f, 1)));
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-b.txt" }) && g.SelectedCount == 0,
                            "ITEM-033 a band selects the tiles it touches, as a new selection across fences");

                var both = Rect.Union(Middle(Bounds(f, 1)), Middle(Bounds(f, 2)));
                using (Spec.Hold(ModifierKeys.Control)) Band(f, Middle(Bounds(f, 0)));
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-a.txt", "Work-b.txt" }), "ITEM-033 with Ctrl the band adds to the selection");
                Band(f, both);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-b.txt", "Work-c.txt" }), "ITEM-033 a band over two tiles selects both");
            });
        }

        [Fact]
        public void Pressing_a_fences_scrollbar_keeps_the_selection_and_starts_no_rubber_band()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Long", height: 200);
                for (int i = 1; i <= 24; i++) m.ItemPaths.Add(Spec.File(dir, $"Long-{i:00}.txt"));
                var f = Spec.Open(m);
                var g = Abc(dir, "Home", 600);
                var scroller = Spec.Get<ScrollViewer>(f, "Scroller");
                Assert.True(scroller.ScrollableHeight > 0, "the fence scrolls");
                f.ItemsSource[0].IsSelected = true;
                g.ItemsSource[1].IsSelected = true;

                var bar = FindVisual<System.Windows.Controls.Primitives.ScrollBar>(scroller)
                    .First(b => b.Orientation == Orientation.Vertical && b.IsVisible);
                var thumb = FindVisual<System.Windows.Controls.Primitives.Thumb>(bar).First();
                // A rubber band takes the mouse for the scroll area as it starts.
                bool banding = false;
                scroller.AddHandler(Mouse.GotMouseCaptureEvent, new MouseEventHandler((_, e) => banding |= e.OriginalSource == scroller), true);
                // A real press tunnels as PreviewMouseDown; each element on the way raises its own
                // PreviewMouseLeftButtonDown, the scroll area's included.
                thumb.RaiseEvent(Spec.Mouse(UIElement.PreviewMouseDownEvent));
                try
                {
                    Assert.True(f.ItemsSource[0].IsSelected && g.ItemsSource[1].IsSelected,
                                "ITEM-037 pressing the scrollbar keeps the selection in every fence");
                    Assert.False(banding, "ITEM-037 pressing the scrollbar starts no rubber band");
                }
                finally { thumb.RaiseEvent(Spec.Mouse(UIElement.PreviewMouseUpEvent)); }
            });
        }

        private static IEnumerable<T> FindVisual<T>(DependencyObject root) where T : DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T t) yield return t;
                foreach (var d in FindVisual<T>(child)) yield return d;
            }
        }

        [Fact]
        public void Right_clicking_an_unselected_tile_selects_only_it()
        {
            Spec.Run(() =>
            {
                var f = Abc(Ui.TempFolder());
                f.ItemsSource[0].IsSelected = f.ItemsSource[1].IsSelected = true;
                Spec.Call(f, "Item_MouseRightButtonDown", Spec.Tile(f.ItemsSource[1]), Spec.Mouse(UIElement.MouseRightButtonDownEvent, MouseButton.Right));
                Assert.True(f.SelectedCount == 2, "ITEM-034 right-clicking a selected tile keeps the selection");
                Spec.Call(f, "Item_MouseRightButtonDown", Spec.Tile(f.ItemsSource[2]), Spec.Mouse(UIElement.MouseRightButtonDownEvent, MouseButton.Right));
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-c.txt" }), "ITEM-034 right-clicking an unselected tile selects only it");
            });
        }

        [Fact]
        public void A_screen_reader_selects_one_tile()
        {
            Spec.Run(() =>
            {
                var f = Abc(Ui.TempFolder());
                f.ItemsSource[0].IsSelected = true;
                var items = Spec.Get<FenceItemsControl>(f, "Items");
                var tile = (FenceTile)items.ItemContainerGenerator.ContainerFromIndex(2);
                var sel = (ISelectionItemProvider)UIElementAutomationPeer.CreatePeerForElement(tile).GetPattern(PatternInterface.SelectionItem)!;
                sel.Select();
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-c.txt" }), "ITEM-036 Select selects only that tile");
                var second = (ISelectionItemProvider)UIElementAutomationPeer.CreatePeerForElement((FenceTile)items.ItemContainerGenerator.ContainerFromIndex(1))
                    .GetPattern(PatternInterface.SelectionItem)!;
                second.AddToSelection();
                Assert.True(f.SelectedCount == 2, "ITEM-036 AddToSelection adds just that tile");
                sel.RemoveFromSelection();
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Work-b.txt" }), "ITEM-036 RemoveFromSelection takes just that tile out");
            });
        }

        // ----- Drag and drop -----
        [Fact]
        public void The_cursor_says_move_for_tiles_and_copy_for_files()
        {
            Spec.Run(() =>
            {
                var f = Spec.Open(Spec.Model("Work"));
                DragDropEffects Over(System.Windows.IDataObject d)
                {
                    var e = Spec.Drag(d, f);
                    Spec.Call(f, "FenceWindow_DragOver", f, e);
                    return e.Effects;
                }
                Assert.True(Over(Spec.FenceTiles(@"C:\x.txt")) == DragDropEffects.Move, "ITEM-041 tiles from a fence move");
                Assert.True(Over(Spec.Files(@"C:\x.txt")) == DragDropEffects.Copy, "ITEM-041 files from elsewhere copy");
                var text = new System.Windows.DataObject();
                text.SetData(System.Windows.DataFormats.UnicodeText, "hello");
                Assert.True(Over(text) == DragDropEffects.None, "ITEM-041 anything else can't be dropped");
            });
        }

        [Fact]
        public void Tiles_dropped_from_another_fence_move_over()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var hub = new Hub();
                var from = hub.Add(Spec.Model("From"));
                var to = hub.Add(Spec.Model("To", 600));
                var p = Spec.File(dir, "a.txt");
                from.AddItems(new[] { p });
                (FenceWindow, IReadOnlyList<string>)? asked = null;
                FenceWindow.RequestAssignItems = (t, paths) => asked = (t, paths);
                Spec.Drop(to, Spec.FenceTiles(p), from);
                Assert.True(asked?.Item1 == to && asked?.Item2.Single() == p, "ITEM-042 a drop from another fence assigns the tiles to this fence");

                hub.Call("AssignItemsToFence", to, new List<string> { p });
                Assert.True(to.OwnsPath(p) && !from.OwnsPath(p), "ITEM-042 they leave the other fence");
                Assert.True(System.IO.File.ReadAllText(hub.ConfigPath).Contains("a.txt"), "ITEM-042 the change is saved");
            });
        }

        [Fact]
        public void Tiles_from_a_portal_count_as_files_from_elsewhere()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var p = Spec.File(dir, "a.txt");
                var portal = Spec.Open(new FenceModel { Name = "Folder", IsPortal = true, FolderPath = dir, Left = 600, Top = 100, Width = 300, Height = 200 });
                var f = Spec.Open(Spec.Model("Work"));
                bool assigned = false;
                FenceWindow.RequestAssignItems = (_, __) => assigned = true;
                var data = Spec.FenceTiles(p);
                data.SetData(System.Windows.DataFormats.FileDrop, new[] { p });
                Spec.Drop(f, data, portal);
                var menu = Spec.Get<ContextMenu?>(f, "_dropMenu");
                Assert.True(!assigned && menu != null, "ITEM-042 portal tiles get the menu for files from elsewhere");
                menu!.IsOpen = false;
            });
        }

        [Fact]
        public void Files_already_on_the_desktop_join_the_fence_as_they_are()
        {
            Spec.Run(() =>
            {
                var f = Spec.Open(Spec.Model("Work"));
                // Paths on the real desktop folders that don't exist: nothing on disk is touched.
                var mine = Path.Combine(Desktop(0), "pickets-spec-" + Guid.NewGuid().ToString("N") + ".txt");
                var paths = new List<string> { mine, "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}" };
                if (Sandbox.DesktopRoots.Length > 1 && !string.IsNullOrEmpty(Desktop(1)))
                    paths.Add(Path.Combine(Desktop(1), "pickets-spec-" + Guid.NewGuid().ToString("N") + ".txt"));
                IReadOnlyList<string>? asked = null;
                FenceWindow.RequestAssignItems = (_, p) => asked = p;
                Spec.Drop(f, Spec.Files(paths.ToArray()), null);
                Assert.True(asked != null && asked.SequenceEqual(paths), "ITEM-043 desktop items (either desktop folder, special items) join as they are");
                Assert.True(Spec.Get<ContextMenu?>(f, "_dropMenu") == null, "ITEM-043 no question asked for them");
            });
        }

        [Fact]
        public void Files_from_elsewhere_ask_whether_to_move_them_or_link_them()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Spec.Open(Spec.Model("Work"));
                bool assigned = false;
                FenceWindow.RequestAssignItems = (_, __) => assigned = true;
                Spec.Drop(f, Spec.Files(Spec.File(dir, "a.txt")), null);
                var menu = Spec.Get<ContextMenu>(f, "_dropMenu");
                Assert.True(Spec.Headers(menu).SequenceEqual(new[] { "Move “a.txt” to the desktop", "Create a shortcut on the desktop", "—", "Cancel" }),
                            "ITEM-044 one file: Move “name” to the desktop (curly quotes), Create a shortcut, Cancel");
                Assert.True(!assigned, "ITEM-044 nothing happens before the user picks");
                menu.IsOpen = false;
                Spec.Drop(f, Spec.Files(Spec.File(dir, "b.txt"), Spec.File(dir, "c.txt")), null);
                menu = Spec.Get<ContextMenu>(f, "_dropMenu");
                Assert.True(Spec.Headers(menu)[0] == "Move 2 files to the desktop", "ITEM-044 several files: Move N files to the desktop");
                Assert.True(!Spec.Headers(menu).Any(h => h.StartsWith("Folders", StringComparison.Ordinal)), "ITEM-049 only files: no folder line");
                menu.IsOpen = false;
            });
        }

        [Fact]
        public void A_drop_with_folders_says_they_cant_be_moved()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Spec.Open(Spec.Model("Work"));
                FenceWindow.RequestAssignItems = (_, __) => { };
                var folder = Directory.CreateDirectory(Path.Combine(dir, "Photos")).FullName;
                const string note = "Folders can't be moved onto the desktop: use Create a shortcut";

                Spec.Drop(f, Spec.Files(Spec.File(dir, "a.txt"), folder), null);
                var menu = Spec.Get<ContextMenu>(f, "_dropMenu");
                Assert.True(Spec.Headers(menu).SequenceEqual(new[] { "Move “a.txt” to the desktop", note, "Create a shortcut on the desktop", "—", "Cancel" }),
                            "ITEM-049 a file and a folder: Move names the file, the folder line follows (" + string.Join(" | ", Spec.Headers(menu)) + ")");
                var line = menu.Items.OfType<MenuItem>().Single(m => Convert.ToString(m.Header) == note);
                Assert.True(!line.IsEnabled, "ITEM-049 the folder line is grayed out");
                menu.IsOpen = false;

                var other = Directory.CreateDirectory(Path.Combine(dir, "Music")).FullName;
                Spec.Drop(f, Spec.Files(folder, other), null);
                menu = Spec.Get<ContextMenu>(f, "_dropMenu");
                Assert.True(Spec.Headers(menu).SequenceEqual(new[] { note, "Create a shortcut on the desktop", "—", "Cancel" }),
                            "ITEM-049 only folders: no Move entry (" + string.Join(" | ", Spec.Headers(menu)) + ")");
                menu.IsOpen = false;

                Spec.Drop(f, Spec.Files(Spec.File(dir, "b.txt"), Spec.File(dir, "c.txt"), folder), null);
                menu = Spec.Get<ContextMenu>(f, "_dropMenu");
                Assert.True(Spec.Headers(menu)[0] == "Move 2 files to the desktop", "ITEM-044 the Move entry counts only the files");
                menu.IsOpen = false;
            });
        }

        [Fact]
        public void Moving_dropped_files_onto_the_desktop_never_overwrites()
        {
            Spec.Run(() =>
            {
                var from = Ui.TempFolder();
                var desktop = Ui.TempFolder();
                var f = Spec.Open(Spec.Model("Work"));
                IReadOnlyList<string>? asked = null;
                FenceWindow.RequestAssignItems = (_, p) => asked = p;
                var notes = Spec.File(from, "Notes.txt", "new");
                Spec.File(desktop, "Notes.txt", "old");
                var folder = Directory.CreateDirectory(Path.Combine(from, "Folder")).FullName;
                var missing = Path.Combine(from, "missing.txt");
                Spec.Call(f, "CompleteOffDesktopDrop", new List<string> { missing, notes, folder }, desktop, false);

                var moved = Path.Combine(desktop, "Notes (2).txt");
                Assert.True(System.IO.File.ReadAllText(moved) == "new" && !System.IO.File.Exists(notes), "ITEM-045 the file is moved onto the desktop");
                Assert.True(System.IO.File.ReadAllText(Path.Combine(desktop, "Notes.txt")) == "old", "ITEM-047 the desktop's own file is kept, the drop gets a free name");
                Assert.True(Directory.Exists(folder), "ITEM-045 folders aren't moved");
                Assert.True(asked != null && asked.SequenceEqual(new[] { moved }), "ITEM-045 the moved file joins the fence");
                Assert.True(asked!.Count == 1, "ITEM-048 the item that couldn't be moved is skipped, the others still go");
            });
        }

        [Fact]
        public void Linking_dropped_items_makes_shortcuts_on_the_desktop()
        {
            Spec.Run(() =>
            {
                var from = Ui.TempFolder();
                var desktop = Ui.TempFolder();
                var f = Spec.Open(Spec.Model("Work"));
                IReadOnlyList<string>? asked = null;
                FenceWindow.RequestAssignItems = (_, p) => asked = p;
                var notes = Spec.File(from, "Notes.txt");
                var folder = Directory.CreateDirectory(Path.Combine(from, "Projects")).FullName;
                Spec.File(desktop, "Notes.lnk", "taken");
                Spec.Call(f, "CompleteOffDesktopDrop", new List<string> { notes, folder }, desktop, true);

                var link = Path.Combine(desktop, "Notes (2).lnk");
                var folderLink = Path.Combine(desktop, "Projects.lnk");
                Assert.True(string.Equals(ShellLink.GetShortcutTarget(link), notes, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(notes),
                            "ITEM-046 a shortcut to the item, which stays where it is");
                Assert.True(string.Equals(ShellLink.GetShortcutTarget(folderLink), folder, StringComparison.OrdinalIgnoreCase), "ITEM-046 folders get a shortcut too");
                Assert.True(System.IO.File.ReadAllText(Path.Combine(desktop, "Notes.lnk")) == "taken", "ITEM-047 an existing shortcut is never overwritten");
                Assert.True(asked != null && asked.SequenceEqual(new[] { link, folderLink }), "ITEM-046 the shortcuts join the fence");
            });
        }

        // ----- Move to fence -----
        [Fact]
        public void Move_to_fence_lists_tabs_then_other_fences_then_new_fence()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var p = Spec.File(dir, "a.txt");
                var srcModel = Spec.Tabbed("Src", "Main", "Second");
                srcModel.ItemPaths.Add(p);
                var src = Spec.Open(srcModel);
                var beta = Spec.Open(Spec.Model("beta", 600));
                var alpha = Spec.Open(Spec.Model("Alpha", 600, 400));
                alpha.CloseFence();
                var gamma = Spec.Open(Spec.Tabbed("Gamma", "X", "Y"));
                Spec.Open(new FenceModel { Name = "Folder", IsPortal = true, FolderPath = dir, Left = 900, Top = 100, Width = 300, Height = 200 });
                Spec.Open(new FenceModel
                {
                    Name = "PC",
                    IsMonitor = true,
                    Left = 900,
                    Top = 400,
                    Width = 300,
                    Height = 200,
                    Tiles = new() { new MonitorTileConfig { Kind = MonitorMetrics.Clock } }
                });
                var steps = Spec.RecordUndo();
                IReadOnlyList<string>? newFence = null;
                FenceWindow.RequestNewFenceWithItems = (_, paths) => newFence = paths;

                ContextMenu Show()
                {
                    foreach (var open in Spec.OpenMenus()) open.IsOpen = false;
                    Spec.Call(src, "ShowMoveToMenu", new List<string> { p });
                    Ui.Pump(100);
                    return Spec.OpenMenus().Single();
                }

                var menu = Show();
                Assert.True(Spec.Headers(menu).SequenceEqual(new[] { "This fence › Second", "—", "Alpha (closed)", "beta", "Gamma", "—", "New fence…" }),
                            "ITEM-050 other tabs, other ordinary fences by name (closed marked), then New fence…: " + string.Join(" | ", Spec.Headers(menu)));
                var gammaItem = menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Gamma"));
                Assert.True(Spec.Headers(gammaItem).SequenceEqual(new[] { "X", "Y" }), "ITEM-050 a fence with tabs offers its tabs");

                Spec.ClickItem(menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "beta")));
                Assert.True(beta.OwnsPath(p) && steps.Last() == "Move 1 item to “beta”", "ITEM-051 picking a fence moves the items there, one undo step");

                menu = Show();
                Spec.ClickItem(menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Gamma")).Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Y")));
                Assert.True(gamma.OwnsPath(p) && FenceTabs.TabOf(Spec.ModelOf(gamma), p) == 1 && steps.Last() == "Move 1 item to “Y”",
                            "ITEM-051 picking a tab moves the items onto that tab");

                menu = Show();
                Spec.ClickItem(menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "This fence › Second")));
                Assert.True(FenceTabs.TabOf(srcModel, p) == 1, "ITEM-051 another tab of this fence");

                menu = Show();
                Spec.ClickItem(menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "New fence…")));
                Assert.True(newFence != null && newFence.SequenceEqual(new[] { p }), "ITEM-052 New fence… hands the items to a new fence");
                menu.IsOpen = false;
            });
        }

        [Fact]
        public void Move_to_new_fence_takes_the_selection_or_the_clicked_tile()
        {
            Spec.Run(() =>
            {
                var f = Abc(Ui.TempFolder());
                IReadOnlyList<string>? asked = null;
                FenceWindow.RequestNewFenceWithItems = (_, paths) => asked = paths;
                f.ItemsSource[0].IsSelected = f.ItemsSource[1].IsSelected = true;
                Spec.Call(f, "Item_MoveToNewFence_Click", Spec.Tile(f.ItemsSource[1]), new RoutedEventArgs());
                Assert.True(asked!.Count == 2, "ITEM-052 the whole selection goes");
                Spec.Call(f, "Item_MoveToNewFence_Click", Spec.Tile(f.ItemsSource[2]), new RoutedEventArgs());
                Assert.True(asked!.SequenceEqual(new[] { f.ItemsSource[2].Path }), "ITEM-052 an unselected right-clicked tile goes on its own");
            });
        }

        [Fact]
        public void A_new_fence_for_moved_items_sits_right_beside_the_old_one()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var hub = new Hub();
                var source = hub.Add(Spec.Model("Source", 100, 120, 420, 260));
                hub.Fences.Add(new FenceModel { Name = "fence 1" });
                var p = Spec.File(dir, "a.txt");
                source.AddItems(new[] { p });
                Spec.Settle();
                var dialogs = Spec.Answering(() => hub.Call("CreateFenceWithItems", source, new List<string> { p }), d => Spec.Enter(d, null));

                var made = hub.Windows.Single(w => w.FenceName == "Fence 2");
                Assert.True(made.FenceName == "Fence 2", "ITEM-053 named Fence N with the first free number (ignoring case)");
                Assert.True(Math.Abs(made.Left - (source.Left + source.ActualWidth + 16)) < 1.5 && Math.Abs(made.Top - source.Top) < 1.5,
                            $"ITEM-053 16 px right of the source, same top ({made.Left},{made.Top} vs {source.Left}+{source.ActualWidth},{source.Top})");
                Assert.True(Math.Abs(made.Width - 380) < 1.5 && Math.Abs(made.Height - 240) < 1.5, "ITEM-053 380 x 240");
                Assert.True(made.OwnsPath(p) && !source.OwnsPath(p), "ITEM-053 the items move into it");
                Assert.True(dialogs.Count == 1 && dialogs[0].Title == "Rename Fence", "ITEM-053 it asks for a name at once");
                Assert.True(hub.NextUndo == "Move 1 item to a new fence", "ITEM-053 one undo step");

                var q = Spec.File(dir, "b.txt");
                var r = Spec.File(dir, "c.txt");
                source.AddItems(new[] { q, r });
                Spec.Answering(() => hub.Call("CreateFenceWithItems", source, new List<string> { q, r }), d => Spec.Enter(d, null));
                Assert.True(hub.NextUndo == "Move 2 items to a new fence", "ITEM-053 the undo step counts the items");
            });
        }

        // ----- Remove from fence -----
        [Fact]
        public void Remove_from_fence_is_for_ordinary_fences_other_than_the_desktop_fence()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Abc(dir);
                var desk = Abc(dir, "desktop", 600);
                var portal = Spec.Open(new FenceModel { Name = "Folder", IsPortal = true, FolderPath = dir, Left = 100, Top = 450, Width = 300, Height = 200 });
                Spec.Settle();
                Assert.True(!f.CanRemoveSelected, "ITEM-060 only with a selection");
                f.ItemsSource[0].IsSelected = true;
                desk.ItemsSource[0].IsSelected = true;
                portal.ItemsSource[0].IsSelected = true;
                Assert.True(f.CanRemoveSelected, "ITEM-060 an ordinary fence with a selection");
                Assert.True(!desk.CanRemoveSelected, "ITEM-060 never the Desktop fence (any case)");
                Assert.True(!portal.CanRemoveSelected, "ITEM-060 never a portal");

                Visibility[] Opened(FenceWindow w)
                {
                    var menu = (ContextMenu)w.FindResource("ItemMenu");
                    Spec.Call(w, "ItemMenu_Opened", menu, new RoutedEventArgs());
                    return new[] { "MoveToFence", "MoveToNewFence", "RemoveFromFence" }
                        .Select(t => menu.Items.OfType<MenuItem>().Single(i => Equals(i.Tag, t)).Visibility).ToArray();
                }
                Assert.True(Opened(f).All(v => v == Visibility.Visible), "ITEM-072 an ordinary fence offers all three");
                Assert.True(Opened(desk).SequenceEqual(new[] { Visibility.Visible, Visibility.Visible, Visibility.Collapsed }),
                            "ITEM-060 the Desktop fence's own menu has no Remove from fence");
                Assert.True(Opened(portal).All(v => v == Visibility.Collapsed), "ITEM-072 a portal's own menu has no Move or Remove");

                bool removed = false;
                FenceWindow.RequestRemoveSelected = () => removed = true;
                Spec.Call(f, "Item_RemoveFromFence_Click", Spec.Tile(f.ItemsSource[2]), new RoutedEventArgs());
                Assert.True(removed && Spec.Selected(f).SequenceEqual(new[] { "Work-c.txt" }), "ITEM-060 Remove from fence acts on the clicked tile");
            });
        }

        [Fact]
        public void Removed_items_go_back_to_the_desktop_fence()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var hub = new Hub();
                var a = hub.Add(Spec.Model("A"));
                var desk = hub.Add(Spec.Model("Desktop", 600));
                var hidden = hub.Add(Spec.Model("Hidden", 100, 450));
                var pa = Spec.File(dir, "a.txt");
                var pd = Spec.File(dir, "d.txt");
                var ph = Spec.File(dir, "h.txt");
                a.AddItems(new[] { pa }); desk.AddItems(new[] { pd }); hidden.AddItems(new[] { ph });
                a.ItemsSource[0].IsSelected = desk.ItemsSource[0].IsSelected = hidden.ItemsSource[0].IsSelected = true;
                hidden.Hide();

                hub.Call("RemoveSelectedFromFences");
                Assert.True(desk.OwnsPath(pa) && !a.OwnsPath(pa), "ITEM-061 the selection goes back to the Desktop fence");
                Assert.True(desk.OwnsPath(pd) && hidden.OwnsPath(ph), "ITEM-061 only shown, non-Desktop fences give items back");
                Assert.True(System.IO.File.Exists(pa), "ITEM-061 nothing on disk changes");
                Assert.True(hub.NextUndo == "Remove from fence", "ITEM-061 one undo step");

                var hub2 = new Hub();
                var b = hub2.Add(Spec.Model("B", 100, 100));
                var pb = Spec.File(dir, "b.txt");
                b.AddItems(new[] { pb });
                b.ItemsSource[0].IsSelected = true;
                hub2.Call("RemoveSelectedFromFences");
                var made = hub2.Windows.Single(w => w.FenceName == "Desktop");
                Assert.True(made.OwnsPath(pb) && made.IsVisible, "ITEM-061 the Desktop fence is created when there is none");
            });
        }

        // ----- Pickets' own menu -----
        [Fact]
        public void Special_items_get_picketss_own_menu()
        {
            Spec.Run(() =>
            {
                var m = Spec.Model("Work");
                m.ItemPaths.Add("shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");
                var f = Spec.Open(m);
                var item = f.ItemsSource.Single();
                var tile = Spec.Tile(item);
                var menu = (ContextMenu)f.FindResource("ItemMenu");
                tile.ContextMenu = menu;
                Spec.Call(f, "Item_MouseRightButtonUp", tile, Spec.Mouse(UIElement.MouseRightButtonUpEvent, MouseButton.Right));
                Assert.True(menu.IsOpen && menu.DataContext == item, "ITEM-071 a special item opens Pickets' own menu for it");
                Assert.True(Spec.Headers(menu).SequenceEqual(new[] { "Open", "Quick Look", "Open file location", "—", "Move to fence…", "Move to new fence", "Remove from fence", "Delete (Recycle Bin)" }),
                            "ITEM-071 the own menu's entries");
                Assert.True(menu.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Quick Look")).InputGestureText == "Space", "ITEM-071 Quick Look shows Space");
                menu.IsOpen = false;
            });
        }

        // ----- Rename -----
        [Fact]
        public void F2_renames_the_real_file_and_it_stays_in_place()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                var target = Spec.File(dir, "target.txt");
                var tool = Path.Combine(dir, "Tool.lnk");
                ShellLink.CreateShortcut(tool, target);
                var a = Spec.File(dir, "a.txt");
                var z = Spec.File(dir, "z.txt");
                m.ItemPaths.AddRange(new[] { z, tool, a });
                m.Sort = FenceSort.Manual;
                var f = Spec.Open(m);
                int changed = 0;
                f.Changed += (_, __) => changed++;
                Spec.Item(f, "Tool").IsSelected = true;

                string? shown = null, prompt = null, title = null;
                var dialogs = Spec.Answering(() => Spec.Press(f, Key.F2), d =>
                {
                    shown = Spec.Text(d); title = d.Title; prompt = Spec.Get<TextBlock>(d, "PromptText").Text;
                    Spec.Enter(d, "Gadget");
                });
                Assert.True(title == "Rename" && prompt == "New name:", "ITEM-081 the Rename dialog");
                Assert.True(shown == "Tool", "ITEM-081 a shortcut's name shows without .lnk");
                var gadget = Path.Combine(dir, "Gadget.lnk");
                Assert.True(System.IO.File.Exists(gadget) && !System.IO.File.Exists(tool), "ITEM-080 F2 renames the real file, ITEM-081 keeping .lnk");
                Assert.True(m.ItemPaths.SequenceEqual(new[] { z, gadget, a }) && Spec.Names(f)[1] == "Gadget", "ITEM-084 same fence, same position, new path");
                Assert.True(changed >= 1, "ITEM-084 the fence is saved");

                Spec.Item(f, "a.txt").IsSelected = true;
                Spec.Item(f, "Gadget").IsSelected = false;
                dialogs = Spec.Answering(() => Spec.Press(f, Key.F2), d => { shown = Spec.Text(d); Spec.Enter(d, null); });
                Assert.True(shown == "a.txt", "ITEM-081 other files show their extension");

                Spec.Item(f, "z.txt").IsSelected = true;
                dialogs = Spec.Answering(() => Spec.Press(f, Key.F2), d => { title = d.Title; Spec.Enter(d, null); });
                Assert.True(title == "Rename Fence", "ITEM-080 with several tiles selected F2 renames the fence");
            });
        }

        private static List<Window> Rename(FenceWindow f, FenceItem item, string name, out string? message)
        {
            string? said = null;
            var seen = Spec.Answering(() => Spec.Call(f, "RenameItem", item), d =>
            {
                if (d is InputDialog) Spec.Enter(d, name);
                else { said = Spec.Text(d); d.Close(); }
            });
            message = said;
            return seen;
        }

        [Fact]
        public void Bad_names_and_taken_names_rename_nothing()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var a = Spec.File(dir, "a.txt");
                var b = Spec.File(dir, "b.txt");
                var m = Spec.Model("Work");
                m.ItemPaths.AddRange(new[] { a, b });
                var f = Spec.Open(m);

                var seen = Rename(f, Spec.Item(f, "a.txt"), "   ", out var msg);
                Assert.True(seen.Count == 1 && System.IO.File.Exists(a), "ITEM-082 an empty name renames nothing");
                seen = Rename(f, Spec.Item(f, "a.txt"), "a.txt", out msg);
                Assert.True(seen.Count == 1 && System.IO.File.Exists(a), "ITEM-082 the same name renames nothing");
                Rename(f, Spec.Item(f, "a.txt"), "a/b.txt", out msg);
                Assert.True(msg != null && msg.StartsWith("A name can't contain any of these characters") && System.IO.File.Exists(a),
                            "ITEM-082 a name with a forbidden character is refused");
                Rename(f, Spec.Item(f, "a.txt"), "b.txt", out msg);
                Assert.True(msg == "There's already an item called “b.txt” there." && System.IO.File.Exists(a), "ITEM-083 a taken name is refused");
                seen = Rename(f, Spec.Item(f, "a.txt"), "A.txt", out msg);
                Assert.True(msg == null && Directory.GetFiles(dir).Select(Path.GetFileName).Contains("A.txt"), "ITEM-083 a change of case is renamed");
            });
        }

        [Fact]
        public void A_failed_rename_keeps_the_old_path()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var a = Spec.File(dir, "a.txt");
                var m = Spec.Model("Work");
                m.ItemPaths.Add(a);
                var f = Spec.Open(m);
                string? msg;
                using (new FileStream(a, FileMode.Open, FileAccess.Read, FileShare.None))
                    Rename(f, Spec.Item(f, "a.txt"), "b.txt", out msg);
                Assert.True(msg != null && msg.StartsWith("The item couldn't be renamed:\n"), "ITEM-085 the reason is shown");
                Assert.True(m.ItemPaths.SequenceEqual(new[] { a }) && System.IO.File.Exists(a), "ITEM-085 the fence keeps the old path");
            });
        }

        [Fact]
        public void Special_items_and_tabs_on_rename()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Tabbed("Work", "Main", "Other");
                var a = Spec.File(dir, "a.txt");
                m.ItemPaths.AddRange(new[] { "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", a });
                m.Tabs[1].ItemPaths.Add(a);
                var f = Spec.Open(m);
                var seen = Rename(f, f.ItemsSource.Single(), "Computer", out _);
                Assert.True(seen.Count == 0, "ITEM-086 special items can't be renamed");

                var b = Path.Combine(dir, "b.txt");
                Assert.True(f.ReplaceItemPath(a.ToUpperInvariant(), b) && m.Tabs[1].ItemPaths.Single() == b && m.ItemPaths[1] == b,
                            "ITEM-084 a renamed item keeps its position and its tab");
                Assert.True(!f.ReplaceItemPath(a, b), "ITEM-084 a path the fence doesn't hold isn't replaced");
            });
        }

        // ----- Delete -----
        [Fact]
        public void Delete_asks_once_and_says_real_files_go()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                m.ItemPaths.Add(Path.Combine(dir, "gone", "a.txt")); // never on disk: nothing is ever recycled here
                var f = Spec.Open(m);
                f.ItemsSource[0].IsSelected = true;
                string? text = null; string? defaultButton = null;
                Spec.Answering(() => Spec.Press(f, Key.Delete), d =>
                {
                    text = Spec.Text(d);
                    defaultButton = Spec.Buttons(d).Single(x => x.IsDefault).Content as string;
                    Spec.Click(d, "No");
                });
                Assert.True(text != null && text.StartsWith("Move the selected item to the Recycle Bin?\n\n" +
                            "This deletes the actual file(s) or folder(s) from your computer, not just from the fence."), "ITEM-090 the confirmation");
                Assert.True(text!.Contains("To only take items out of a fence, right-click and choose “Remove from fence” instead."), "ITEM-091 the Remove hint");
                Assert.True(defaultButton == "No", "ITEM-090 No is the default");
                Assert.True(f.ItemsSource.Count == 1, "ITEM-090 No deletes nothing");
            });
        }

        [Fact]
        public void Delete_takes_the_selection_of_every_shown_fence()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var hub = new Hub();
                var a = hub.Add(Spec.Model("A"));
                var b = hub.Add(Spec.Model("B", 600));
                var hidden = hub.Add(Spec.Model("Hidden", 100, 450));
                var gone = Path.Combine(dir, "gone", "a.txt");                  // already gone: counts as deleted
                var pc = "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";       // only leaves the fence
                var keep = Path.Combine(dir, "gone", "h.txt");
                a.AddItems(new[] { gone }); b.AddItems(new[] { pc }); hidden.AddItems(new[] { keep });
                a.ItemsSource[0].IsSelected = b.ItemsSource[0].IsSelected = hidden.ItemsSource[0].IsSelected = true;
                hidden.Hide();
                string? text = null;
                Spec.Answering(() => hub.Call("DeleteAllSelected"), d => { text = Spec.Text(d); Spec.Click(d, "Yes"); });
                Assert.True(text != null && text.StartsWith("Move 2 selected items to the Recycle Bin?"), "ITEM-090 one confirmation counting every shown fence");
                Assert.True(!a.OwnsPath(gone) && a.ItemsSource.Count == 0, "ITEM-093 an item already gone counts as deleted and leaves the fence");
                Assert.True(!b.OwnsPath(pc), "ITEM-093 a special item leaves the fence");
                Assert.True(hidden.OwnsPath(keep), "ITEM-090 a hidden fence's selection isn't deleted");
            });
        }

        [Fact]
        public void The_remove_hint_is_left_out_where_remove_does_not_apply()
        {
            Spec.Run(() =>
            {
                var hub = new Hub();
                var desk = hub.Add(Spec.Model("Desktop"));
                desk.AddItems(new[] { "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}" });
                desk.ItemsSource[0].IsSelected = true;
                string? text = null;
                Spec.Answering(() => hub.Call("DeleteAllSelected"), d => { text = Spec.Text(d); Spec.Click(d, "No"); });
                Assert.True(text != null && !text.Contains("Remove from fence"), "ITEM-091 no Remove hint when only the Desktop fence has a selection");
            });
        }

        [Fact]
        public void Items_that_cannot_be_deleted_stay_and_are_listed()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var locked = Spec.File(dir, "locked.txt");
                var m = Spec.Model("Work");
                m.ItemPaths.Add(locked);
                var f = Spec.Open(m);
                f.ItemsSource[0].IsSelected = true;
                List<string> failed;
                using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None))
                    failed = f.DeleteSelectedItemsNoConfirm();
                Assert.True(failed.SequenceEqual(new[] { locked }) && f.OwnsPath(locked) && f.ItemsSource.Count == 1, "ITEM-094 an item that can't be deleted stays");

                var many = Enumerable.Range(1, 12).Select(i => Path.Combine(dir, $"f{i}.txt")).ToList();
                string? text = null;
                Spec.Answering(() => FenceWindow.ReportDeleteFailures(many), d => { text = Spec.Text(d); d.Close(); });
                Assert.True(text != null && text.StartsWith("These items couldn't be deleted (they may be in use, need admin rights, or the delete was canceled):\n\n"),
                            "ITEM-094 failures are listed under the message, in American English");
                Assert.True(text!.Split('\n').Count(l => l.StartsWith("• ")) == 10 && text.EndsWith("\n…and 2 more"), "ITEM-094 at most 10 names, then …and N more");
                var none = Spec.Answering(() => FenceWindow.ReportDeleteFailures(new List<string>()), d => d.Close());
                Assert.True(none.Count == 0, "ITEM-094 nothing to report, nothing shown");
            });
        }

        // ----- Open all, Close all -----
        [Fact]
        public void Open_all_and_close_all_are_offered_in_ordinary_fences_with_items()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Abc(dir);
                var empty = Spec.Open(Spec.Model("Empty", 600));
                var tabbed = Spec.Tabbed("Tabs", "Main", "Other");
                tabbed.ItemPaths.Add(Spec.File(dir, "t.txt"));
                var t = Spec.Open(tabbed);
                var portal = Spec.Open(new FenceModel { Name = "Folder", IsPortal = true, FolderPath = dir, Left = 100, Top = 450, Width = 300, Height = 200 });
                Spec.Settle();
                (Visibility, string, Visibility, string) Menu(FenceWindow w)
                {
                    Spec.Call(w, "RefreshMenuChecks");
                    var o = Spec.Get<MenuItem>(w, "MiOpenAll"); var c = Spec.Get<MenuItem>(w, "MiCloseAll");
                    return (o.Visibility, (string)o.Header, c.Visibility, (string)c.Header);
                }
                Assert.True(Menu(f) == (Visibility.Visible, "Open all", Visibility.Visible, "Close all"), "ITEM-103 ITEM-104 offered in an ordinary fence with items");
                Assert.True(Menu(empty).Item1 == Visibility.Collapsed && Menu(empty).Item3 == Visibility.Collapsed, "ITEM-103 ITEM-104 not in an empty fence");
                Assert.True(Menu(portal).Item1 == Visibility.Collapsed && Menu(portal).Item3 == Visibility.Collapsed, "ITEM-103 ITEM-104 not in a portal");
                Assert.True(Menu(t).Item2 == "Open all in “Main”" && Menu(t).Item4 == "Close all in “Main”", "ITEM-103 ITEM-104 with tabs they name the tab");
            });
        }

        private static bool TriesToAsk(Action action)
        {
            // Pickets' message boxes with a question or information icon need the app's theme, which
            // these in-process tests don't load: trying to show one fails right there, which tells us
            // it was shown. Their wording is checked by hand (see the manual requirements).
            try { action(); return false; }
            catch (ResourceReferenceKeyNotFoundException e) when (e.StackTrace!.Contains("ThemedMessageBox")) { return true; }
        }

        [Fact]
        public void Open_all_asks_first_above_eight_items()
        {
            Spec.Run(() =>
            {
                var dir = Path.Combine(Ui.TempFolder(), "gone"); // nothing here exists, so nothing really opens
                var nine = Spec.Model("Nine");
                nine.ItemPaths.AddRange(Enumerable.Range(1, 9).Select(i => Path.Combine(dir, $"{i}.txt")));
                var f = Spec.Open(nine);
                Assert.True(TriesToAsk(() => Spec.Call(f, "OpenAll_Click", f, new RoutedEventArgs())), "ITEM-103 more than 8 items: it asks first");

                var eight = Spec.Model("Eight", 600);
                eight.ItemPaths.AddRange(Enumerable.Range(1, 8).Select(i => Path.Combine(dir, $"{i}.txt")));
                var g = Spec.Open(eight);
                Assert.True(!TriesToAsk(() => Spec.Call(g, "OpenAll_Click", g, new RoutedEventArgs())), "ITEM-103 8 items open without asking");
            });
        }

        [Fact]
        public void Close_all_with_no_apps_running_closes_nothing_and_says_so()
        {
            Spec.Run(() =>
            {
                var f = Abc(Ui.TempFolder());
                Assert.True(TriesToAsk(() => Spec.Call(f, "CloseAll_Click", f, new RoutedEventArgs())), "ITEM-106 nothing running: it says so");
                Assert.True(f.ItemsSource.Count == 3, "ITEM-106 and closes nothing");
            });
        }

        // ----- Keyboard -----
        private static FenceWindow Ten(string dir, out int cols)
        {
            var m = Spec.Model("Keys", 100, 100, 420, 400);
            foreach (var i in Enumerable.Range(0, 10)) m.ItemPaths.Add(Spec.File(dir, $"item{i}.txt"));
            var f = Spec.Open(m);
            Spec.Settle();
            cols = Math.Max(1, (int)(Spec.Get<ScrollViewer>(f, "Scroller").ViewportWidth / f.TileWidth));
            return f;
        }

        private static int Current(FenceWindow f) => Spec.Get<int>(f, "_cursorIndex");

        [Fact]
        public void Arrow_keys_move_through_the_fence()
        {
            Spec.Run(() =>
            {
                var f = Ten(Ui.TempFolder(), out int cols);
                Assert.True(cols >= 2 && cols < 10, "the test fence has several columns");
                Spec.Set(f, "_cursorIndex", -1); // no current tile yet (as after a reload)
                Spec.Press(f, Key.Down);
                Assert.True(Current(f) == 0 && Spec.Selected(f).SequenceEqual(new[] { "item0.txt" }), "ITEM-110 with no current tile an arrow goes to the first");
                Spec.Press(f, Key.Right);
                Assert.True(Current(f) == 1, "ITEM-110 Right moves on one");
                Spec.Press(f, Key.Down);
                Assert.True(Current(f) == 1 + cols, "ITEM-110 Down moves a row");
                Spec.Press(f, Key.Up);
                Assert.True(Current(f) == 1, "ITEM-110 Up moves a row back");
                Spec.Press(f, Key.Left); Spec.Press(f, Key.Left);
                Assert.True(Current(f) == 0, "ITEM-110 Left stops at the first");
                Spec.Press(f, Key.Up);
                Assert.True(Current(f) == 0, "ITEM-110 Up stops at the first");
                Spec.Press(f, Key.End);
                Assert.True(Current(f) == 9 && Spec.Selected(f).SequenceEqual(new[] { "item9.txt" }), "ITEM-111 End goes to the last");
                Spec.Press(f, Key.Right); Spec.Press(f, Key.Down);
                Assert.True(Current(f) == 9, "ITEM-110 Right and Down stop at the last");
                Spec.Press(f, Key.Home);
                Assert.True(Current(f) == 0, "ITEM-111 Home goes to the first");

                Spec.Call(f, "View_Click", new MenuItem { Tag = "List" }, new RoutedEventArgs());
                Spec.Settle();
                Spec.Press(f, Key.Down);
                Assert.True(Current(f) == 1, "ITEM-110 in list view a row is one tile");
            });
        }

        [Fact]
        public void Activating_a_fence_with_nothing_selected_makes_no_tile_current()
        {
            Spec.Run(() =>
            {
                var f = Ten(Ui.TempFolder(), out int cols);
                Spec.Set(f, "_cursorIndex", -1);
                f.FocusCurrentTile();
                Assert.True(Current(f) == -1, "ITEM-118 with nothing selected no tile becomes current");
                Assert.True(f.IsKeyboardFocusWithin, "ITEM-118 keyboard focus is in the fence");
                Assert.True(f.SelectedCount == 0, "ITEM-118 nothing gets selected");
                Spec.Press(f, Key.Space);
                Assert.True(!Spec.Windows().OfType<QuickLookWindow>().Any(w => w.IsVisible),
                            "ITEM-118 Space opens nothing when activating made no tile current");
                Spec.Press(f, Key.Down);
                Assert.True(Current(f) == 0, "ITEM-118 the first arrow goes to the first tile, not the second row");

                Spec.Set(f, "_cursorIndex", -1);
                foreach (var i in f.ItemsSource) i.IsSelected = false;
                f.ItemsSource[3].IsSelected = true;
                f.FocusCurrentTile();
                Assert.True(Current(f) == 3, "ITEM-118 with a tile selected, it becomes current");
            });
        }

        [Fact]
        public void Keys_select_the_tile_they_move_to_and_shift_adds()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Ten(dir, out _);
                var other = Abc(dir, "Other", 600);
                other.ItemsSource[0].IsSelected = true;
                Spec.Press(f, Key.Home);
                Assert.True(f.SelectedCount == 1 && other.SelectedCount == 0, "ITEM-113 the tile moved to is the only selection, in every fence");
                Spec.Press(f, Key.Right, ModifierKeys.Shift);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "item0.txt", "item1.txt" }), "ITEM-113 Shift adds to the selection");
                Spec.Press(f, Key.Right, ModifierKeys.Control);
                Spec.Press(f, Key.Right, ModifierKeys.Alt);
                Assert.True(Current(f) == 1, "ITEM-117 with Ctrl or Alt arrows don't move");
                Spec.Press(f, Key.A, ModifierKeys.Control);
                Assert.True(f.SelectedCount == 10, "ITEM-114 Ctrl+A selects every tile");
                Spec.Press(f, Key.Escape);
                Assert.True(f.SelectedCount == 0, "ITEM-115 Esc clears the selection");
                other.ItemsSource[1].IsSelected = true;
                Spec.Press(f, Key.Escape);
                Assert.True(other.SelectedCount == 0, "ITEM-115 in every fence");
            });
        }

        [Fact]
        public void Typing_a_letter_jumps_to_the_next_name_starting_with_it()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Letters");
                foreach (var n in new[] { "1st.txt", "apple.txt", "Avocado.txt", "banana.txt" }) m.ItemPaths.Add(Spec.File(dir, n));
                var f = Spec.Open(m);
                Spec.Press(f, Key.A);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "apple.txt" }), "ITEM-112 A goes to the first name starting with a");
                Spec.Press(f, Key.A);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "Avocado.txt" }), "ITEM-112 again: the next one, ignoring case");
                Spec.Press(f, Key.A);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "apple.txt" }), "ITEM-112 wrapping around");
                Spec.Press(f, Key.D1);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "1st.txt" }), "ITEM-112 digits too");
                Spec.Press(f, Key.Z);
                Assert.True(Spec.Selected(f).SequenceEqual(new[] { "1st.txt" }) && Current(f) == 0, "ITEM-112 no match: nothing changes");
            });
        }

        [Fact]
        public void Delete_and_enter_act_on_every_fence_but_not_in_a_monitor()
        {
            Spec.Run(() =>
            {
                var f = Abc(Ui.TempFolder());
                int deletes = 0, opens = 0;
                FenceWindow.RequestDeleteSelected = () => deletes++;
                FenceWindow.RequestOpenSelected = () => opens++;
                Spec.Press(f, Key.Delete);
                Assert.True(deletes == 1, "ITEM-116 Delete starts the delete across fences");
                Spec.Press(f, Key.Enter);
                Assert.True(opens == 1, "ITEM-100 Enter opens the selection of every shown fence");

                var mon = Spec.Open(new FenceModel
                {
                    Name = "PC",
                    IsMonitor = true,
                    Left = 600,
                    Top = 100,
                    Width = 300,
                    Height = 200,
                    Tiles = new() { new MonitorTileConfig { Kind = MonitorMetrics.Clock } }
                });
                Spec.Settle();
                Spec.Press(mon, Key.Delete); Spec.Press(mon, Key.Enter);
                Assert.True(deletes == 1 && opens == 1, "ITEM-116 a system monitor has no items to delete or open");
            });
        }

        // ----- Details -----
        [Fact]
        public void Hovering_a_tile_shows_its_details()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var a = Spec.File(dir, "a.txt");
                var m = Spec.Model("Work");
                m.ItemPaths.AddRange(new[] { a, "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}" });
                var f = Spec.Open(m);
                Spec.Settle();
                var tile = Spec.Tile(Spec.Item(f, "a.txt"));
                Spec.Call(f, "Item_ToolTipOpening", tile, null);
                Assert.True((string)tile.ToolTip == "a.txt\n" + QuickLookWindow.Details(a).Replace(" · ", "\n"), "ITEM-120 name, then each detail on its own line");
                var pc = Spec.Tile(Spec.Item(f, "This PC"));
                Spec.Call(f, "Item_ToolTipOpening", pc, null);
                Assert.True((string)pc.ToolTip == "This PC\nWindows item", "ITEM-120 special items say Windows item");

                var container = (FrameworkElement)Spec.Get<FenceItemsControl>(f, "Items").ItemContainerGenerator.ContainerFromIndex(0);
                Assert.True(Spec.Descendants(container).OfType<Border>().Any(b => ToolTipService.GetShowDuration(b) == 60000), "ITEM-120 the tooltip stays up to 60 seconds");
            });
        }

        [Fact]
        public void List_rows_show_size_and_date()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                m.ItemPaths.Add(Spec.File(dir, "a.txt", "12345"));
                m.View = FenceView.List;
                var f = Spec.Open(m);
                var item = f.ItemsSource.Single();
                Assert.True(Ui.WaitUntil(() => item.Details.Length > 0), "the details arrive");
                Assert.True(item.Details.StartsWith("5 bytes · "), "ITEM-121 a file's row shows its size and time: " + item.Details);
                var container = (FrameworkElement)Spec.Get<FenceItemsControl>(f, "Items").ItemContainerGenerator.ContainerFromIndex(0);
                Assert.True(Spec.Descendants(container).OfType<TextBlock>().Any(t => t.Text == item.Details), "ITEM-121 the row shows the details");
            });
        }

        // ----- System items -----
        [Fact]
        public void Add_system_shortcuts_adds_the_four_system_items()
        {
            Spec.Run(() =>
            {
                var f = Spec.Open(Spec.Model("Work"));
                IReadOnlyList<string>? asked = null;
                FenceWindow.RequestAssignItems = (_, p) => asked = p;
                Assert.True(TriesToAsk(() => Spec.Call(f, "AddSystemShortcuts_Click", f, new RoutedEventArgs())), "ITEM-140 it says what it added");
                Assert.True(asked != null && asked.Select(DesktopItems.LabelFor).SequenceEqual(new[] { "This PC", "Control Panel", "Network", "Recycle Bin" }),
                            "ITEM-140 This PC, Control Panel, Network and Recycle Bin");
            });
        }

        [Fact]
        public void In_a_portal_system_shortcuts_are_files_in_its_folder()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var portal = Spec.Open(new FenceModel { Name = "Folder", IsPortal = true, FolderPath = dir, Left = 100, Top = 100, Width = 300, Height = 200 });
                Assert.True(TriesToAsk(() => Spec.Call(portal, "AddSystemShortcuts_Click", portal, new RoutedEventArgs())), "ITEM-141 it says how many it added");
                Assert.True(System.IO.File.Exists(Path.Combine(dir, "This PC.lnk")), "ITEM-141 the shortcuts are files in the portal's folder");

                // Browsing a subfolder: they go to the folder the portal is showing.
                var sub = Directory.CreateDirectory(Path.Combine(dir, "Sub")).FullName;
                Spec.Call(portal, "NavigatePortal", sub);
                Assert.True(TriesToAsk(() => Spec.Call(portal, "AddSystemShortcuts_Click", portal, new RoutedEventArgs())), "ITEM-141 it says how many it added");
                Assert.True(System.IO.File.Exists(Path.Combine(sub, "This PC.lnk")), "ITEM-141 in a subfolder the shortcuts go to the folder shown");

                // An unavailable portal: grayed out, and nothing is created when it runs anyway.
                var gone = Path.Combine(Ui.TempFolder(), "Unplugged");
                var lost = Spec.Open(new FenceModel { Name = "Lost", IsPortal = true, FolderPath = gone, Left = 450, Top = 100, Width = 300, Height = 200 });
                lost.RefreshMenuChecks();
                Assert.False(lost.MiSystemShortcuts.IsEnabled, "PORTAL-024 Add System Shortcuts is grayed out on an unavailable portal");
                portal.RefreshMenuChecks();
                Assert.True(portal.MiSystemShortcuts.IsEnabled, "PORTAL-024 ... and only there");
                Assert.True(TriesToAsk(() => Spec.Call(lost, "AddSystemShortcuts_Click", lost, new RoutedEventArgs())), "PORTAL-024 run anyway, it says so");
                Assert.False(Directory.Exists(gone), "PORTAL-024 the missing folder is never created");
            });
        }

        // ----- Renames outside Pickets (the real app, in a sandbox) -----
        [Fact]
        public void A_file_renamed_in_explorer_stays_in_its_fence()
        {
            var sandbox = Ui.TempFolder();
            var desktop = Directory.CreateDirectory(Path.Combine(sandbox, "Desktop")).FullName;
            var data = Directory.CreateDirectory(Path.Combine(sandbox, "AppData")).FullName;
            var notes = Path.Combine(desktop, "Notes.txt");
            System.IO.File.WriteAllText(notes, "x");
            System.IO.File.WriteAllText(Path.Combine(data, "config.json"), JsonSerializer.Serialize(new
            {
                Fences = new[] { new { Name = "Work", ItemPaths = new[] { notes }, Left = 120, Top = 120, Width = 400, Height = 240 } },
                Options = new { CheckForUpdates = false, DesktopTakenOver = true },
            }));
            var start = new ProcessStartInfo(App.Exe()) { UseShellExecute = false };
            start.Environment["PICKETS_SANDBOX"] = sandbox;
            using var app = Process.Start(start)!;
            try
            {
                var work = App.WaitForWindow(app.Id, "Work fence");
                Assert.Equal(new[] { "Notes.txt" }, App.TileNames(work, "Work"));
                System.IO.File.Move(notes, Path.Combine(desktop, "Ideas.txt"));
                Thread.Sleep(3500); // past the 2-second settle
                Assert.True(App.TileNames(work, "Work").SequenceEqual(new[] { "Ideas.txt" }), "ITEM-087 the renamed file stays in its fence under its new name");
                Assert.True(App.FindWindow(app.Id, "Desktop fence") == null, "ITEM-087 it didn't go to the Desktop fence");

                System.IO.File.Move(Path.Combine(desktop, "Ideas.txt"), Path.Combine(desktop, "IDEAS.txt")); // only the case changes
                Thread.Sleep(3500);
                Assert.True(App.TileNames(work, "Work").SequenceEqual(new[] { "IDEAS.txt" }),
                            "DESK-062 a rename that only changes the case is followed too (" + string.Join(", ", App.TileNames(work, "Work")) + ")");
            }
            finally
            {
                if (!app.HasExited) app.Kill();
                Ui.DeleteTempFolders();
            }
        }
    }

    /// <summary>Pickets.exe started in a sandbox and read through UI Automation (as in SmokeTests).</summary>
    internal static class App
    {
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

        private static T Retry<T>(Func<T?> attempt, int timeoutMs = 10000, [CallerArgumentExpression("attempt")] string? what = null) where T : class
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                try { if (attempt() is T found) return found; }
                catch (ElementNotAvailableException) { /* the UI changed under us; look again */ }
                if (DateTime.UtcNow > until) throw new TimeoutException("Gave up waiting for the UI: " + what);
                Thread.Sleep(200);
            }
        }

        public static string Exe()
        {
            var here = AppContext.BaseDirectory;
            var dir = new DirectoryInfo(here);
            while (dir != null && !System.IO.File.Exists(Path.Combine(dir.FullName, "Pickets.sln"))) dir = dir.Parent;
            if (dir == null) throw new FileNotFoundException("Couldn't find the repository root from " + here);
            var config = new DirectoryInfo(here.TrimEnd('\\')).Parent!.Name;
            var exe = Path.Combine(dir.FullName, "Pickets", "bin", config, "net8.0-windows", "Pickets.exe");
            if (!System.IO.File.Exists(exe)) throw new FileNotFoundException("Build Pickets first.", exe);
            return exe;
        }
    }

    /// <summary>A small PNG for thumbnail and Quick Look tests.</summary>
    internal static class Png
    {
        public static void Write(string path, int size = 64)
        {
            var px = new byte[size * size * 4];
            for (int i = 0; i < px.Length; i += 4) { px[i] = 40; px[i + 1] = 40; px[i + 2] = 200; px[i + 3] = 255; }
            var bmp = System.Windows.Media.Imaging.BitmapSource.Create(size, size, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, px, size * 4);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using var fs = System.IO.File.Create(path);
            enc.Save(fs);
        }
    }
}
