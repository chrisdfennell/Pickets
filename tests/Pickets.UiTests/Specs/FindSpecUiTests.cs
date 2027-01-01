using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Pickets.Services;
using Xunit;

namespace Pickets.UiTests.ItemFindSpecs
{
    /// <summary>docs/specs/find.md (FIND-): the search across fences, Quick Look and fences in front.
    /// Items that get opened here never exist on disk, so nothing really opens.</summary>
    public class FindSpecUiTests
    {
        private static string Gone(string dir, string name) => Path.Combine(dir, "gone", name);

        private static List<SearchWindow.Result> Results(SearchWindow s) =>
            ((IEnumerable<SearchWindow.Result>?)Spec.Get<ListBox>(s, "Results").ItemsSource ?? Array.Empty<SearchWindow.Result>()).ToList();

        private static void Type(SearchWindow s, string text) => Spec.Get<TextBox>(s, "QueryBox").Text = text;

        private static void Key(SearchWindow s, Window source, Key key) =>
            Spec.Call(s, "SearchWindow_PreviewKeyDown", s, Spec.Key(source, key, Keyboard.PreviewKeyDownEvent));

        // ----- Search -----
        [Fact]
        public void Search_lists_matches_from_every_fence_and_tab_with_where_they_are()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var work = Spec.Tabbed("Work", "Main", "Old");
                var old = Gone(dir, "report-old.txt");
                work.ItemPaths.AddRange(new[] { Gone(dir, "Report.txt"), old, Gone(dir, "notes.txt") });
                work.Tabs[1].ItemPaths.Add(old);
                var w = Spec.Open(work);
                var home = Spec.Model("Home", 600);
                home.ItemPaths.Add(Gone(dir, "My Report.txt"));
                var h = Spec.Open(home);
                h.CloseFence();
                var s = new SearchWindow(new[] { w, h });
                try
                {
                    Type(s, "  REPORT ");
                    var r = Results(s);
                    Assert.True(r.Select(x => x.Item.DisplayName).SequenceEqual(new[] { "report-old.txt", "Report.txt", "My Report.txt" }),
                                "FIND-004 matches from every fence and tab, closed fences included; FIND-006 names starting with the text first: "
                                + string.Join(", ", r.Select(x => x.Item.DisplayName)));
                    Assert.True(r.Select(x => x.FenceName).SequenceEqual(new[] { "Work › Old", "Work › Main", "Home" }), "FIND-005 where each result is");
                    Assert.True(Spec.Get<ListBox>(s, "Results").SelectedIndex == 0, "FIND-007 the first result is selected");
                }
                finally { s.Close(); }
            });
        }

        [Fact]
        public void Results_are_ordered_and_capped_at_fifty()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Mixed");
                m.ItemPaths.AddRange(new[] { "zeta ab.txt", "Abby.txt", "alpha ab.txt", "ab.txt" }.Select(n => Gone(dir, n)));
                var many = Spec.Model("Many", 600);
                many.ItemPaths.AddRange(Enumerable.Range(0, 60).Select(i => Gone(dir, $"q{i:00}.txt")));
                var f = Spec.Open(m);
                var g = Spec.Open(many);
                var s = new SearchWindow(new[] { f, g });
                try
                {
                    Type(s, "AB");
                    Assert.True(Results(s).Select(x => x.Item.DisplayName).SequenceEqual(new[] { "ab.txt", "Abby.txt", "alpha ab.txt", "zeta ab.txt" }),
                                "FIND-006 starting with the text first, then the rest, alphabetically ignoring case: "
                                + string.Join(", ", Results(s).Select(x => x.Item.DisplayName)));
                    Type(s, "q");
                    Assert.True(Results(s).Count == 50, "FIND-006 at most 50 results");
                }
                finally { s.Close(); }
            });
        }

        [Fact]
        public void Up_and_down_choose_a_result_and_wrap_around()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                m.ItemPaths.AddRange(new[] { "a1.txt", "a2.txt", "a3.txt" }.Select(n => Gone(dir, n)));
                var f = Spec.Open(m);
                var s = new SearchWindow(new[] { f });
                try
                {
                    Type(s, "a");
                    var list = Spec.Get<ListBox>(s, "Results");
                    Key(s, f, System.Windows.Input.Key.Down);
                    Assert.True(list.SelectedIndex == 1, "FIND-007 Down moves on");
                    Key(s, f, System.Windows.Input.Key.Up); Key(s, f, System.Windows.Input.Key.Up);
                    Assert.True(list.SelectedIndex == 2, "FIND-007 Up wraps to the last");
                    Key(s, f, System.Windows.Input.Key.Down);
                    Assert.True(list.SelectedIndex == 0, "FIND-007 Down wraps to the first");
                }
                finally { s.Close(); }
            });
        }

        [Fact]
        public void Enter_or_a_click_closes_the_search_and_opens_the_item()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                m.ItemPaths.Add(Gone(dir, "a.txt"));
                var f = Spec.Open(m);
                var s = new SearchWindow(new[] { f });
                bool closed = false;
                s.Closed += (_, __) => closed = true;
                Type(s, "a");
                Key(s, f, System.Windows.Input.Key.Enter);
                Assert.True(closed, "FIND-008 Enter closes the search (and opens the item)");

                var t = new SearchWindow(new[] { f });
                closed = false;
                t.Closed += (_, __) => closed = true;
                Type(t, "a");
                Spec.Call(t, "Results_MouseLeftButtonUp", t, Spec.Mouse(UIElement.MouseLeftButtonUpEvent));
                Assert.True(closed, "FIND-008 a click on a result does the same");
            });
        }

        [Fact]
        public void The_hint_says_what_to_do_or_that_nothing_matches()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                m.ItemPaths.Add(Gone(dir, "a.txt"));
                var f = Spec.Open(m);
                var s = new SearchWindow(new[] { f });
                try
                {
                    var hint = Spec.Get<TextBlock>(s, "Hint");
                    var placeholder = Spec.Get<TextBlock>(s, "Placeholder");
                    Assert.True(placeholder.Visibility == Visibility.Visible && placeholder.Text == "Search fences…", "FIND-009 an empty box shows Search fences…");
                    Assert.True(hint.Text == "↑↓ choose · Enter open · Esc close", "FIND-009 the hint");
                    Type(s, "zzz");
                    Assert.True(hint.Text == "No matches" && placeholder.Visibility == Visibility.Collapsed, "FIND-009 No matches");
                    Assert.True(Spec.Get<ListBox>(s, "Results").Visibility == Visibility.Collapsed, "FIND-009 no results, no list");
                    Type(s, "a");
                    Assert.True(hint.Text == "↑↓ choose · Enter open · Esc close" && Spec.Get<ListBox>(s, "Results").Visibility == Visibility.Visible,
                                "FIND-009 with results the list and the hint are back");
                }
                finally { s.Close(); }
            });
        }

        [Fact]
        public void Tiles_that_do_not_match_fade_and_rolled_up_fences_open()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                m.ItemPaths.AddRange(new[] { Gone(dir, "report.txt"), Gone(dir, "notes.txt") });
                var f = Spec.Open(m);
                var rolled = Spec.Model("Rolled", 600);
                rolled.ItemPaths.Add(Gone(dir, "old report.txt"));
                rolled.Collapsed = true;
                var r = Spec.Open(rolled);
                var mon = Spec.Open(new FenceModel
                {
                    Name = "PC",
                    IsMonitor = true,
                    Left = 100,
                    Top = 450,
                    Width = 300,
                    Height = 200,
                    Tiles = new() { new MonitorTileConfig { Kind = MonitorMetrics.Clock } }
                });
                Spec.Settle();
                Assert.True(Spec.Get<ScrollViewer>(r, "Scroller").Visibility != Visibility.Visible, "the rolled-up fence starts rolled up");
                var s = new SearchWindow(new[] { f, r, mon });
                try
                {
                    Type(s, "report");
                    Spec.Settle();
                    var notes = Spec.Item(f, "notes.txt");
                    Assert.True(notes.IsDimmed && !Spec.Item(f, "report.txt").IsDimmed, "FIND-010 tiles that don't match fade, matches don't");
                    var container = (FrameworkElement)Spec.Get<Pickets.Controls.FenceItemsControl>(f, "Items").ItemContainerGenerator.ContainerFromItem(notes);
                    Assert.True(Spec.Descendants(container).OfType<Border>().Any(b => Math.Abs(b.Opacity - 0.25) < 0.001), "FIND-010 to 25% opacity");
                    Assert.True(Math.Abs(Spec.Get<FrameworkElement>(mon, "MonitorItems").Opacity - 0.25) < 0.001, "FIND-010 a monitor's readings fade to 25%");
                    Assert.True(Spec.Get<ScrollViewer>(r, "Scroller").Visibility == Visibility.Visible, "FIND-011 a rolled-up fence with matches opens");
                    Type(s, "");
                    Assert.True(!notes.IsDimmed && Math.Abs(Spec.Get<FrameworkElement>(mon, "MonitorItems").Opacity - 1) < 0.001, "FIND-010 an empty box fades nothing");
                    Type(s, "notes");
                }
                finally { s.Close(); }
                Assert.True(!Spec.Item(f, "report.txt").IsDimmed, "FIND-012 closing the search takes the fading away");
            });
        }

        [Fact]
        public void Esc_or_clicking_elsewhere_closes_the_search()
        {
            Spec.Run(() =>
            {
                var f = Spec.Open(Spec.Model("Work"));
                var s = new SearchWindow(new[] { f });
                bool closed = false;
                s.Closed += (_, __) => closed = true;
                Key(s, f, System.Windows.Input.Key.Escape);
                Assert.True(closed, "FIND-012 Esc closes the search");

                var t = new SearchWindow(new[] { f });
                closed = false;
                t.Closed += (_, __) => closed = true;
                Spec.Call(t, "OnDeactivated", EventArgs.Empty);
                Assert.True(closed, "FIND-012 losing focus (a click elsewhere) closes it");
            });
        }

        [Fact]
        public void Fences_come_up_while_searching_and_go_back_afterwards()
        {
            Spec.Run(() =>
            {
                var f = Spec.Open(Spec.Model("Work"));
                Spec.Settle();
                Assert.True(!Spec.IsTopmost(f), "a fence starts behind app windows");
                var s = new SearchWindow(new[] { f });
                Assert.True(Spec.IsTopmost(f), "FIND-003 while searching shown fences are above app windows");
                s.Close();
                Assert.True(!Spec.IsTopmost(f), "FIND-003 afterwards they go back");

                FencesInFront.Enter();
                var t = new SearchWindow(new[] { f });
                t.Close();
                Assert.True(Spec.IsTopmost(f), "FIND-003 FIND-041 with fences in front they stay up after the search");
                FencesInFront.Exit();
            });
        }

        [Fact]
        public void The_search_shortcut_opens_one_search_and_none_without_fences()
        {
            Spec.Run(() =>
            {
                var empty = new Hub();
                empty.Call("OpenSearch");
                Assert.True(Spec.Get<SearchWindow?>(empty.W, "_search") == null, "FIND-001 no fences, no search");

                var hub = new Hub();
                hub.Add(Spec.Model("Work"));
                hub.Call("OpenSearch");
                var first = Spec.Get<SearchWindow?>(hub.W, "_search");
                hub.Call("OpenSearch");
                Assert.True(first != null && ReferenceEquals(first, Spec.Get<SearchWindow?>(hub.W, "_search")), "FIND-001 opened once, then brought to the front");
                first!.Close();
                Assert.True(Spec.Get<SearchWindow?>(hub.W, "_search") == null, "FIND-001 once closed the next shortcut opens a new one");
            });
        }

        // ----- Quick Look -----
        private static QuickLookWindow? OpenLook() => Spec.Windows().OfType<QuickLookWindow>().SingleOrDefault(w => w.IsVisible);

        private static string Name(QuickLookWindow q) => Spec.Get<TextBlock>(q, "NameText").Text;

        [Fact]
        public void Space_opens_quick_look_for_the_selected_or_current_tile()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var m = Spec.Model("Work");
                m.ItemPaths.AddRange(new[] { Gone(dir, "a.txt"), Gone(dir, "b.txt") });
                var f = Spec.Open(m);
                Spec.Settle();
                Spec.Set(f, "_cursorIndex", -1); // no keyboard tile yet (as after a reload)

                Spec.Press(f, System.Windows.Input.Key.Space);
                Assert.True(OpenLook() == null, "FIND-020 nothing selected and no current tile: nothing opens");

                Spec.Item(f, "b.txt").IsSelected = true;
                Spec.Press(f, System.Windows.Input.Key.Space, ModifierKeys.Shift);
                Assert.True(OpenLook() == null, "FIND-020 not with Shift held");
                Spec.Press(f, System.Windows.Input.Key.Space);
                var q = OpenLook();
                Assert.True(q != null && Name(q) == "b.txt", "FIND-020 Space opens Quick Look for the selected tile");
                q!.Close();

                f.ClearSelection();
                Spec.Set(f, "_cursorIndex", 0);
                Spec.Press(f, System.Windows.Input.Key.Space);
                q = OpenLook();
                Assert.True(q != null && Name(q) == "a.txt", "FIND-020 or the keyboard's tile");
                q!.Close();

                Spec.Call(f, "Item_QuickLook_Click", Spec.Tile(Spec.Item(f, "b.txt")), new RoutedEventArgs());
                q = OpenLook();
                Assert.True(q != null && Name(q) == "b.txt", "FIND-020 the tile menu's Quick Look");
                q!.Close();
            });
        }

        private static QuickLookWindow Look(params string[] paths) =>
            new(paths.Select(p => new FenceItem { Path = p, DisplayName = Path.GetFileName(p) }).ToList(), 0);

        private static Visibility Shown(QuickLookWindow q, string view) => Spec.Get<UIElement>(q, view).Visibility;

        [Fact]
        public void The_header_shows_name_icon_and_details()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var a = Spec.File(dir, "a.txt");
                var icon = System.Windows.Media.Imaging.BitmapSource.Create(1, 1, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, new byte[4], 4);
                var q = new QuickLookWindow(new List<FenceItem> { new() { Path = a, DisplayName = "My a", Icon = icon } }, 0);
                try
                {
                    Assert.True(Name(q) == "My a", "FIND-022 the name");
                    Assert.True(Spec.Get<System.Windows.Controls.Image>(q, "HeaderIcon").Source == icon, "FIND-022 the icon");
                    Assert.True(Spec.Get<TextBlock>(q, "DetailsText").Text == QuickLookWindow.Details(a), "FIND-022 the details line");
                }
                finally { q.Close(); }
            });
        }

        [Fact]
        public void Each_kind_of_file_gets_its_view()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var png = Path.Combine(dir, "red.png");
                Png.Write(png);
                var q = Look(png);
                Assert.True(Shown(q, "PictureView") == Visibility.Visible && Spec.Get<System.Windows.Controls.Image>(q, "PictureView").Source != null,
                            "FIND-023 a picture is shown large");
                q.Close();

                q = Look(Spec.File(dir, "song.mp3", "not really audio"));
                Assert.True(Shown(q, "MediaView") == Visibility.Visible && Shown(q, "AudioGlyph") == Visibility.Visible &&
                            Spec.Get<MediaElement>(q, "Player").Source != null, "FIND-024 audio plays in the media view with a music note");
                Assert.True(Spec.Get<UIElement>(q, "PlayPause") != null, "FIND-024 with a play/pause button");
                q.Close();

                q = Look(Spec.File(dir, "clip.mp4", "not really video"));
                Assert.True(Shown(q, "MediaView") == Visibility.Visible && Shown(q, "AudioGlyph") == Visibility.Collapsed, "FIND-024 video has no music note");
                q.Close();

                q = Look(Spec.File(dir, "code.cs", "class A { }"));
                Assert.True(Shown(q, "TextView") == Visibility.Visible && Spec.Get<TextBox>(q, "TextView").Text == "class A { }", "FIND-026 code shows its text");
                q.Close();

                var big = Path.Combine(dir, "big.log");
                File.WriteAllText(big, new string('a', 300 * 1024));
                q = Look(big);
                var text = Spec.Get<TextBox>(q, "TextView").Text;
                Assert.True(text.StartsWith(new string('a', 256 * 1024) + "\n\n") && text.EndsWith("… (preview shows the first 256 KB)") &&
                            text.Length == 256 * 1024 + "\n\n… (preview shows the first 256 KB)".Length, "FIND-026 at most the first 256 KB, with a note");
                q.Close();

                q = Look(Spec.File(dir, "data.txt", "ab\0cd"));
                Assert.True(Shown(q, "InfoView") == Visibility.Visible && Shown(q, "TextView") == Visibility.Collapsed, "FIND-026 a zero byte means binary: details view");
                q.Close();

                q = Look(Spec.File(dir, "thing.xyz"));
                Assert.True(Shown(q, "InfoView") == Visibility.Visible &&
                            Spec.Get<TextBlock>(q, "InfoText").Text == "No preview for this kind of file. Press Enter to open it.", "FIND-027 anything else: icon and details");
                Assert.True(Ui.WaitUntil(() => Spec.Get<System.Windows.Controls.Image>(q, "InfoImage").Source is System.Windows.Media.Imaging.BitmapSource { PixelWidth: >= 128 }), "FIND-027 with Windows' biggest icon");
                q.Close();

                q = Look(Gone(dir, "missing.txt"));
                Assert.True(Shown(q, "InfoView") == Visibility.Visible, "FIND-027 a missing file gets the details view");
                q.Close();

                q = new QuickLookWindow(new List<FenceItem> { new() { Path = "shell:::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", DisplayName = "This PC" } }, 0);
                Assert.True(Spec.Get<TextBlock>(q, "InfoText").Text == "Press Enter to open it.", "FIND-027 special items");
                q.Close();
            });
        }

        [Fact]
        public void Arrows_step_through_the_fence_and_stop_at_the_ends()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Spec.Open(Spec.Model("Keys"));
                var q = Look(Spec.File(dir, "a.txt"), Spec.File(dir, "b.txt"), Spec.File(dir, "c.txt"));
                try
                {
                    void K(Key k) => Spec.Call(q, "QuickLook_PreviewKeyDown", q, Spec.Key(f, k, Keyboard.PreviewKeyDownEvent));
                    var prev = Spec.Get<Button>(q, "PrevButton");
                    var next = Spec.Get<Button>(q, "NextButton");
                    Assert.True(!prev.IsEnabled && next.IsEnabled, "FIND-028 at the first item ← is disabled");
                    K(System.Windows.Input.Key.Left);
                    Assert.True(Name(q) == "a.txt", "FIND-028 Left stops at the first");
                    K(System.Windows.Input.Key.Right);
                    Assert.True(Name(q) == "b.txt" && prev.IsEnabled && next.IsEnabled, "FIND-028 Right steps on");
                    K(System.Windows.Input.Key.Down);
                    Assert.True(Name(q) == "c.txt" && !next.IsEnabled, "FIND-028 Down steps on; at the last → is disabled");
                    K(System.Windows.Input.Key.Right);
                    Assert.True(Name(q) == "c.txt", "FIND-028 Right stops at the last");
                    K(System.Windows.Input.Key.Up);
                    Assert.True(Name(q) == "b.txt", "FIND-028 Up steps back");
                    Spec.Call(q, "Prev_Click", q, new RoutedEventArgs());
                    Assert.True(Name(q) == "a.txt", "FIND-028 the ← button");
                    Spec.Call(q, "Next_Click", q, new RoutedEventArgs());
                    Assert.True(Name(q) == "b.txt", "FIND-028 the → button");
                }
                finally { q.Close(); }
            });
        }

        [Fact]
        public void Enter_opens_and_space_esc_or_close_close()
        {
            Spec.Run(() =>
            {
                var dir = Ui.TempFolder();
                var f = Spec.Open(Spec.Model("Keys"));
                bool Closes(Action<QuickLookWindow> how, params string[] paths)
                {
                    var q = Look(paths);
                    bool closed = false;
                    q.Closed += (_, __) => closed = true;
                    how(q);
                    if (!closed) q.Close();
                    return closed;
                }
                void K(QuickLookWindow q, Key k) => Spec.Call(q, "QuickLook_PreviewKeyDown", q, Spec.Key(f, k, Keyboard.PreviewKeyDownEvent));
                var missing = Gone(dir, "a.txt");
                Assert.True(Closes(q => K(q, System.Windows.Input.Key.Enter), missing), "FIND-029 Enter closes Quick Look and opens the item");
                Assert.True(Closes(q => Spec.Call(q, "Open_Click", q, new RoutedEventArgs()), missing), "FIND-029 so does Open");
                Assert.True(Closes(q => K(q, System.Windows.Input.Key.Space), missing), "FIND-029 Space closes it");
                Assert.True(Closes(q => K(q, System.Windows.Input.Key.Escape), missing), "FIND-029 Esc closes it");
                Assert.True(Closes(q => Spec.Call(q, "Close_Click", q, new RoutedEventArgs()), missing), "FIND-029 ✕ closes it");

                var look = Look(Spec.File(dir, "song.mp3", "x"), Spec.File(dir, "b.txt"));
                var player = Spec.Get<MediaElement>(look, "Player");
                Assert.True(player.Source != null, "the song plays");
                K(look, System.Windows.Input.Key.Right);
                Assert.True(player.Source == null, "FIND-029 stepping on stops playback");
                K(look, System.Windows.Input.Key.Left);
                Assert.True(player.Source != null, "the song plays again");
                look.Close();
                Assert.True(player.Source == null, "FIND-029 closing stops playback");
            });
        }

        // ----- Fences in front -----
        [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();

        private static void Foreground(IntPtr hwnd) =>
            Spec.Call(typeof(FencesInFront), "OnForegroundChanged", IntPtr.Zero, 3u, hwnd, 0, 0, 0u, 0u);

        [Fact]
        public void Fences_in_front_lifts_every_shown_fence_and_puts_them_back()
        {
            Spec.Run(() =>
            {
                var a = Spec.Open(Spec.Model("A"));
                var b = Spec.Open(Spec.Model("B", 600));
                Spec.Settle();
                int ended = 0;
                FencesInFront.Enter(() => ended++);
                Assert.True(FencesInFront.IsActive && Spec.IsTopmost(a) && Spec.IsTopmost(b), "FIND-040 every shown fence is lifted above app windows");
                FencesInFront.Toggle();
                Assert.True(!FencesInFront.IsActive && !Spec.IsTopmost(a) && !Spec.IsTopmost(b) && ended == 1, "FIND-040 pressed again it puts them back");

                a.Hide(); b.Hide();
                FencesInFront.Enter(() => ended++);
                Assert.True(!FencesInFront.IsActive && ended == 2, "FIND-040 with no fence shown nothing happens");
            });
        }

        [Fact]
        public void While_in_front_a_clicked_fence_stays_up()
        {
            Spec.Run(() =>
            {
                var a = Spec.Open(Spec.Model("A"));
                Spec.Settle();
                FencesInFront.Enter();
                DesktopHelper.SetTopmost(new WindowInteropHelper(a).Handle, false);
                a.EnsureBottomZOrder(); // what activating (clicking) a fence does
                Assert.True(Spec.IsTopmost(a), "FIND-041 a clicked fence stays above app windows");
                FencesInFront.Exit();
                Assert.True(!Spec.IsTopmost(a), "back behind once it ends");
            });
        }

        [Fact]
        public void Another_programs_window_esc_or_hiding_ends_it()
        {
            Spec.Run(() =>
            {
                var a = Spec.Open(Spec.Model("A"));
                Spec.Settle();
                FencesInFront.Enter();
                Foreground(new WindowInteropHelper(a).Handle);
                Assert.True(FencesInFront.IsActive, "FIND-042 Pickets' own windows keep fences in front");
                var other = GetShellWindow();
                if (other == IntPtr.Zero) other = GetDesktopWindow();
                Foreground(other);
                Assert.True(!FencesInFront.IsActive && !Spec.IsTopmost(a), "FIND-042 another program's window ends it");

                FencesInFront.Enter();
                Spec.Press(a, System.Windows.Input.Key.Escape);
                Assert.True(!FencesInFront.IsActive, "FIND-042 Esc in a fence ends it");

                var hub = new Hub();
                hub.Add(Spec.Model("B", 600));
                FencesInFront.Enter();
                hub.Call("SetFencesHidden", true);
                Assert.True(!FencesInFront.IsActive, "FIND-042 hiding the fences ends it");
            });
        }

        [Fact]
        public void Hidden_fences_come_out_for_it_and_hide_again()
        {
            Spec.Run(() =>
            {
                var hub = new Hub();
                var a = hub.Add(Spec.Model("A"));
                Spec.Settle();
                hub.Call("SetFencesHidden", true);
                Assert.True(!a.IsVisible, "the fences are hidden (Ctrl+Alt+H)");
                hub.Call("ToggleFencesInFront");
                Assert.True(FencesInFront.IsActive && a.IsVisible && Spec.IsTopmost(a), "FIND-043 hidden fences come out, in front");
                hub.Call("ToggleFencesInFront");
                Assert.True(!FencesInFront.IsActive && !a.IsVisible && Spec.Get<bool>(hub.W, "_peeked"), "FIND-043 and hide again when it ends");
            });
        }
    }
}
