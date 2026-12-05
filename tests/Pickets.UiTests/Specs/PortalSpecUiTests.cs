using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Xunit;

namespace Pickets.UiTests.Specs
{
    /// <summary>docs/specs/portals.md: real portal windows in this process (folders, browsing,
    /// unavailable folders, drops, the filter dialog, menus), and the app in a sandbox for the
    /// Home list and deleting a portal.</summary>
    public class PortalSpecUiTests
    {
        private static FenceModel Portal(string folder, string name = "Docs") =>
            new() { Name = name, IsPortal = true, FolderPath = folder, Left = 100, Top = 100, Width = 360, Height = 260 };

        private static FenceWindow Open(FenceModel model)
        {
            FenceWindow.Options = new AppOptions();
            var w = new FenceWindow(model);
            w.Show();
            Ui.Pump(300);
            return w;
        }

        private static string[] Names(FenceWindow w) => w.ItemsSource.Select(i => Path.GetFileName(i.Path)).ToArray();

        private static string Title(FenceWindow w) => w.TitleText.Text;

        private static string Tip(FenceWindow w) => w.TitleText.ToolTip as string ?? "";

        private static string Touch(string folder, string name, DateTime? written = null)
        {
            var p = Path.Combine(folder, name);
            File.WriteAllText(p, name);
            if (written is DateTime t) File.SetLastWriteTime(p, t);
            return p;
        }

        private static void Open(FenceWindow w, string tile)
        {
            foreach (var i in w.ItemsSource) i.IsSelected = Path.GetFileName(i.Path) == tile;
            w.OpenSelectedItems();
            Ui.Pump(100);
        }

        private static void Key(FenceWindow w, Key key)
        {
            w.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(w), 0, key)
            { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            Ui.Pump(100);
        }

        private static string[] Crumbs(FenceWindow w) =>
            w.Crumbs.Children.Cast<UIElement>().Select(c => c is Button b ? ((TextBlock)b.Content).Text : ((TextBlock)c).Text).ToArray();

        private static void Drop(FenceWindow w, params string[] paths)
        {
            var data = new DataObject(DataFormats.FileDrop, paths);
            var ctor = typeof(DragEventArgs).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single(c => c.GetParameters().Length == 5);
            var args = (DragEventArgs)ctor.Invoke(new object[] { data, DragDropKeyStates.None, DragDropEffects.Copy, w, new Point(50, 80) });
            args.RoutedEvent = DragDrop.DropEvent;
            w.RaiseEvent(args);
            Ui.Pump(100);
        }

        [Fact]
        public void A_portal_shows_folders_first_and_leaves_out_tmp_files()
        {
            Ui.Run(() =>
            {
                var folder = Ui.TempFolder();
                Touch(folder, "b.txt");
                Touch(folder, "a.txt");
                Touch(folder, "~lock.TMP");
                Directory.CreateDirectory(Path.Combine(folder, "Zed"));
                File.WriteAllText(Path.Combine(folder, "big.txt"), new string('x', 5000));
                var model = Portal(folder);
                var w = Open(model);

                Assert.True(Names(w).SequenceEqual(new[] { "Zed", "a.txt", "b.txt", "big.txt" }),
                            "PORTAL-010 folders first, then files by name, no .tmp: " + string.Join(", ", Names(w)));
                Assert.True(Title(w) == "🗁 Docs", "PORTAL-010 the title: " + Title(w));
                Assert.True(Tip(w) == folder, "PORTAL-010 the tooltip is the folder's path: " + Tip(w));

                model.Sort = FenceSort.Size;
                w.ReloadItems();
                Assert.True(Names(w)[0] == "Zed" && Names(w)[1] == "big.txt", "PORTAL-010 folders first by size too: " + string.Join(", ", Names(w)));
            });
        }

        [Fact]
        public void A_portal_follows_the_folder()
        {
            Ui.Run(() =>
            {
                var folder = Ui.TempFolder();
                var old = Touch(folder, "old.txt", DateTime.Now.AddDays(-2));
                Touch(folder, "new.txt", DateTime.Now.AddDays(-1));
                var model = Portal(folder);
                var w = Open(model);

                // Sorted by name, a change inside a file doesn't reload.
                File.AppendAllText(old, "more");
                Ui.Pump(800);
                Assert.True(w._reloadTimer == null, "PORTAL-011 an edit doesn't reload a portal sorted by name");

                Touch(folder, "added.txt");
                Assert.True(Ui.WaitUntil(() => Names(w).Contains("added.txt")), "PORTAL-011 a new file shows up");
                Assert.True(w._reloadTimer?.Interval == TimeSpan.FromMilliseconds(300), "PORTAL-011 300 ms after the last change");
                File.Delete(Path.Combine(folder, "added.txt"));
                Assert.True(Ui.WaitUntil(() => !Names(w).Contains("added.txt")), "PORTAL-011 a deleted file goes away");
                File.Move(Path.Combine(folder, "new.txt"), Path.Combine(folder, "renamed.txt"));
                Assert.True(Ui.WaitUntil(() => Names(w).Contains("renamed.txt") && !Names(w).Contains("new.txt")), "PORTAL-011 a rename shows");

                model.Sort = FenceSort.DateModified;
                File.SetLastWriteTime(old, DateTime.Now.AddDays(-3));
                w.ReloadItems();
                Assert.True(Names(w).SequenceEqual(new[] { "renamed.txt", "old.txt" }), "PORTAL-011 newest first");
                File.AppendAllText(old, "edited");
                Assert.True(Ui.WaitUntil(() => Names(w).SequenceEqual(new[] { "old.txt", "renamed.txt" })),
                            "PORTAL-011 sorted by date, an edit moves the file to the top");
            });
        }

        [Fact]
        public void A_watcher_that_missed_changes_catches_up()
        {
            Ui.Run(() =>
            {
                var folder = Ui.TempFolder();
                Touch(folder, "old.txt");
                var w = Open(Portal(folder));
                var watcher = (FileSystemWatcher)typeof(FenceWindow).GetField("_watcher", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(w)!;
                Assert.True(watcher.InternalBufferSize == 64 * 1024, "PORTAL-015 the portal's watcher has a 64 KB buffer");

                // Changes the watcher never saw, then its report that it overflowed.
                watcher.EnableRaisingEvents = false;
                Touch(folder, "missed.txt");
                Ui.Pump(300);
                typeof(FileSystemWatcher).GetMethod("OnError", BindingFlags.NonPublic | BindingFlags.Instance)!
                    .Invoke(watcher, new object[] { new ErrorEventArgs(new InternalBufferOverflowException()) });
                Assert.True(Ui.WaitUntil(() => Names(w).Contains("missed.txt")), "PORTAL-015 the portal reloads and shows what it missed");
                Assert.True(!Title(w).EndsWith("(unavailable)"), "PORTAL-015 the folder is still there: not unavailable");
                Touch(folder, "after.txt");
                Assert.True(Ui.WaitUntil(() => Names(w).Contains("after.txt")), "PORTAL-015 it watches again: later changes show");
            });
        }

        [Fact]
        public void An_empty_portal_says_why()
        {
            Ui.Run(() =>
            {
                var folder = Ui.TempFolder();
                var model = Portal(folder);
                var w = Open(model);
                Assert.True(w.EmptyHint.Text == "This folder is empty" && w.EmptyHint.Visibility == Visibility.Visible,
                            "PORTAL-012 an empty folder: " + w.EmptyHint.Text);

                Touch(folder, "notes.txt");
                model.PortalFilter = ".pdf";
                w.ReloadItems();
                Ui.Pump(100);
                Assert.True(w.EmptyHint.Text == "Nothing matches the filter" && w.EmptyHint.Visibility == Visibility.Visible,
                            "PORTAL-012 a filter that hides everything: " + w.EmptyHint.Text);

                var gone = Open(Portal(Path.Combine(folder, "missing"), "Gone"));
                Assert.True(gone.EmptyHint.Visibility != Visibility.Visible, "PORTAL-012 an unavailable portal shows no hint");
            });
        }

        [Fact]
        public void A_limit_shows_only_the_first_items()
        {
            Ui.Run(() =>
            {
                var folder = Ui.TempFolder();
                foreach (var n in new[] { "c.txt", "a.txt", "e.txt", "b.txt", "d.txt" }) Touch(folder, n);
                var model = Portal(folder);
                model.PortalMaxItems = 2;
                var w = Open(model);
                Assert.True(Names(w).SequenceEqual(new[] { "a.txt", "b.txt" }), "PORTAL-013 the first two after sorting: " + string.Join(", ", Names(w)));
                model.PortalMaxItems = 0;
                w.ReloadItems();
                Assert.True(Names(w).Length == 5, "PORTAL-013 0 is no limit");
            });
        }

        [Fact]
        public void A_missing_folder_shows_as_unavailable_and_is_never_created()
        {
            Ui.Run(() =>
            {
                var folder = Path.Combine(Ui.TempFolder(), "Share");
                var w = Open(Portal(folder, "Share"));
                Ui.Pump(500);
                Assert.True(Title(w) == "🗁 Share (unavailable)", "PORTAL-020 the title: " + Title(w));
                Assert.True(Tip(w) == $"This folder can't be reached:\n{folder}\n\nIt shows up again by itself once the drive is connected (or the folder is back).",
                            "PORTAL-020 the tooltip: " + Tip(w));
                Assert.True(w.ItemsSource.Count == 0 && !Directory.Exists(folder), "PORTAL-020 no tiles, and the folder isn't created");
            });
        }

        private static void DeleteWhileWatched(string folder)
        {
            Assert.True(Ui.WaitUntil(() =>
            {
                try { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
                catch (IOException) { /* a watcher still holds it; the portal lets go once it notices */ }
                catch (UnauthorizedAccessException) { }
                return !Directory.Exists(folder);
            }, 10000), "couldn't delete " + folder);
        }

        [Fact]
        public void A_vanished_folder_comes_back_where_it_was_or_at_the_portal_folder()
        {
            Ui.Run(() =>
            {
                FenceWindow.ReconnectIntervalMs = 200;
                try
                {
                    var root = Path.Combine(Ui.TempFolder(), "Root");
                    var sub = Directory.CreateDirectory(Path.Combine(root, "Sub")).FullName;
                    Touch(sub, "inside.txt");
                    Touch(root, "top.txt");
                    var w = Open(Portal(root, "Root"));
                    Open(w, "Sub");
                    Assert.True(Names(w).SequenceEqual(new[] { "inside.txt" }), "PORTAL-030 browsed into Sub");

                    DeleteWhileWatched(root);
                    Assert.True(Ui.WaitUntil(() => Title(w).EndsWith(" (unavailable)")), "PORTAL-022 the folder went away: " + Title(w));

                    Directory.CreateDirectory(sub);
                    Touch(sub, "back.txt");
                    Assert.True(Ui.WaitUntil(() => !Title(w).EndsWith("(unavailable)") && Names(w).SequenceEqual(new[] { "back.txt" })),
                                "PORTAL-021 back at the subfolder it showed: " + string.Join(", ", Names(w)));

                    DeleteWhileWatched(root);
                    Assert.True(Ui.WaitUntil(() => Title(w).EndsWith(" (unavailable)")), "PORTAL-022 gone again");
                    Directory.CreateDirectory(root);
                    Touch(root, "top.txt");
                    Assert.True(Ui.WaitUntil(() => !Title(w).EndsWith("(unavailable)") && Names(w).SequenceEqual(new[] { "top.txt" })),
                                "PORTAL-021 the subfolder is gone: back at the portal's own folder");
                    Assert.True(w.BreadcrumbBar.Visibility == Visibility.Collapsed, "PORTAL-021 at its own folder again");
                }
                finally { FenceWindow.ReconnectIntervalMs = 5000; }
            });
        }

        [Fact]
        public void Browsing_into_subfolders_with_breadcrumbs_and_back()
        {
            Ui.Run(() =>
            {
                var root = Ui.TempFolder();
                var a = Directory.CreateDirectory(Path.Combine(root, "A")).FullName;
                var b = Directory.CreateDirectory(Path.Combine(a, "B")).FullName;
                Touch(root, "top.txt");
                Touch(a, "in-a.txt");
                Touch(b, "in-b.txt");
                var model = Portal(root, "Box");
                var w = Open(model);
                Assert.True(w.BreadcrumbBar.Visibility == Visibility.Collapsed, "PORTAL-032 no bar at the portal's own folder");

                Open(w, "A");
                Assert.True(Names(w).SequenceEqual(new[] { "B", "in-a.txt" }), "PORTAL-030 opening a folder shows it inside the portal");
                w.ToggleCollapsed();
                Ui.Pump(700);
                Assert.True(w.BreadcrumbBar.Visibility == Visibility.Collapsed, "PORTAL-032 hidden while rolled up");
                w.ToggleCollapsed();
                Ui.Pump(700);
                Assert.True(w.BreadcrumbBar.Visibility == Visibility.Visible, "PORTAL-032 back when opened again");
                Assert.True(model.FolderPath == root, "PORTAL-030 the folder shown isn't saved");
                Open(w, "B");
                Assert.True(w.BreadcrumbBar.Visibility == Visibility.Visible, "PORTAL-032 the bar shows below the portal's folder");
                Assert.True(Crumbs(w).SequenceEqual(new[] { "Box", "›", "A", "›", "B" }), "PORTAL-032 name, then each folder: " + string.Join(" ", Crumbs(w)));
                var buttons = w.Crumbs.Children.OfType<Button>().ToList();
                Assert.True(buttons[2].FontWeight == FontWeights.SemiBold && buttons[1].FontWeight == FontWeights.Normal,
                            "PORTAL-032 the folder shown is bold");

                OrgPortalUi.Click(buttons[2]);
                Assert.True(Names(w).SequenceEqual(new[] { "in-b.txt" }), "PORTAL-032 the last crumb goes nowhere");
                OrgPortalUi.Click(buttons[1]);
                Assert.True(Names(w).SequenceEqual(new[] { "B", "in-a.txt" }), "PORTAL-032 clicking a crumb shows that folder");
                OrgPortalUi.Click(w.Crumbs.Children.OfType<Button>().First());
                Assert.True(Names(w).SequenceEqual(new[] { "A", "top.txt" }) && w.BreadcrumbBar.Visibility == Visibility.Collapsed,
                            "PORTAL-032 the portal's name goes back to its folder");

                Open(w, "A");
                Open(w, "B");
                OrgPortalUi.Click((Button)w.BreadcrumbBar.Children[0]);
                Assert.True(Names(w).SequenceEqual(new[] { "B", "in-a.txt" }), "PORTAL-033 the back button goes up one folder");
                Key(w, System.Windows.Input.Key.Back);
                Assert.True(Names(w).SequenceEqual(new[] { "A", "top.txt" }), "PORTAL-033 Backspace goes up one folder");
                Key(w, System.Windows.Input.Key.Back);
                Assert.True(Names(w).SequenceEqual(new[] { "A", "top.txt" }), "PORTAL-033 never above the portal's own folder");

                var again = Open(model);
                Assert.True(Names(again).SequenceEqual(new[] { "A", "top.txt" }), "PORTAL-030 a portal reopens at its own folder");
            });
        }

        [Fact]
        public void Dropping_a_folder_offers_to_show_it_and_the_name_follows()
        {
            Ui.Run(() =>
            {
                var parent = Ui.TempFolder();
                var oldFolder = Directory.CreateDirectory(Path.Combine(parent, "Reports")).FullName;
                var newFolder = Directory.CreateDirectory(Path.Combine(parent, "Invoices")).FullName;
                Touch(newFolder, "inv.txt");
                var model = Portal(oldFolder, "REPORTS");
                var w = Open(model);
                int saved = 0;
                w.FenceRenamed += (_, __) => saved++;

                Drop(w, newFolder);
                var items = OrgPortalUi.WaitForMenu("Show “Invoices” in this portal");
                Assert.True(items.Select(i => (string)i.Header).SequenceEqual(new[] { "Show “Invoices” in this portal", "Cancel" }),
                            "PORTAL-043 the drop menu");
                OrgPortalUi.Click(items[0]);
                OrgPortalUi.CloseMenus();
                Assert.True(model.FolderPath == newFolder && Names(w).SequenceEqual(new[] { "inv.txt" }), "PORTAL-042 PORTAL-043 it shows the new folder");
                Assert.True(model.Name == "Invoices" && Title(w) == "🗁 Invoices", "PORTAL-042 still named after its folder (any case): it follows");
                Assert.True(saved == 1, "PORTAL-042 saved");

                model.Name = "My stuff";
                Drop(w, oldFolder);
                OrgPortalUi.Click(OrgPortalUi.WaitForMenu("Show “Reports” in this portal")[0]);
                OrgPortalUi.CloseMenus();
                Assert.True(model.FolderPath == oldFolder && model.Name == "My stuff", "PORTAL-042 a renamed portal keeps its name");

                var doomed = Directory.CreateDirectory(Path.Combine(parent, "Doomed")).FullName;
                Drop(w, doomed);
                var menu = OrgPortalUi.WaitForMenu("Show “Doomed” in this portal");
                Directory.Delete(doomed);
                OrgPortalUi.Click(menu[0]);
                OrgPortalUi.CloseMenus();
                Assert.True(model.FolderPath == oldFolder, "PORTAL-042 a folder that doesn't exist changes nothing");

                var lost = Open(Portal(Path.Combine(parent, "Missing"), "Lost"));
                Assert.EndsWith("(unavailable)", Title(lost));
                Drop(lost, newFolder);
                OrgPortalUi.Click(OrgPortalUi.WaitForMenu("Show “Invoices” in this portal")[0]);
                OrgPortalUi.CloseMenus();
                Assert.True(Title(lost) == "🗁 Lost" && Names(lost).SequenceEqual(new[] { "inv.txt" }), "PORTAL-042 an unavailable portal too");
            });
        }

        [Fact]
        public void Dropped_files_are_copied_in_but_never_over_a_file()
        {
            Ui.Run(() =>
            {
                var source = Ui.TempFolder();
                var target = Ui.TempFolder();
                var a = Touch(source, "a.txt");
                var b = Touch(source, "b.txt");
                var folder = Directory.CreateDirectory(Path.Combine(source, "Sub")).FullName;
                File.WriteAllText(Path.Combine(target, "b.txt"), "old");
                var w = Open(Portal(target));

                Drop(w, a, b, folder);
                Assert.True(File.Exists(Path.Combine(target, "a.txt")) && File.Exists(a), "PORTAL-044 a file is copied in");
                Assert.True(File.ReadAllText(Path.Combine(target, "b.txt")) == "old", "PORTAL-044 an existing file is never overwritten");
                Assert.True(!Directory.Exists(Path.Combine(target, "Sub")), "PORTAL-044 a folder dropped with other items is skipped");
                Assert.True(File.Exists(Path.Combine(target, "b (2).txt")) && File.ReadAllText(Path.Combine(target, "b (2).txt")) == File.ReadAllText(b),
                            "PORTAL-044 a name that is taken gets the first free name");
                Drop(w, b);
                Assert.True(File.Exists(Path.Combine(target, "b (3).txt")), "PORTAL-044 and the next one after that");
                Assert.True(File.ReadAllText(Path.Combine(target, "b.txt")) == "old" && File.Exists(b), "PORTAL-044 the existing file and the original stay as they were");
                Assert.True(Names(w).SequenceEqual(new[] { "a.txt", "b (2).txt", "b (3).txt", "b.txt" }), "PORTAL-044 the portal shows the copies (" + string.Join(", ", Names(w)) + ")");

                // The portal's own files dropped back on it, and a drag that started in this portal.
                var own = Path.Combine(target, "a.txt");
                Assert.True(DragOverEffects(w, own) == DragDropEffects.None, "PORTAL-045 its own files show no copy cursor");
                Drop(w, own);
                Assert.True(Names(w).SequenceEqual(new[] { "a.txt", "b (2).txt", "b (3).txt", "b.txt" }), "PORTAL-045 its own file isn't copied onto its folder (" + string.Join(", ", Names(w)) + ")");
                var dragSource = typeof(FenceWindow).GetField("_dragSource", BindingFlags.NonPublic | BindingFlags.Static)!;
                dragSource.SetValue(null, w);
                try
                {
                    Assert.True(DragOverEffects(w, a) == DragDropEffects.None, "PORTAL-045 a drag inside the same portal shows no copy cursor");
                    Drop(w, a);
                }
                finally { dragSource.SetValue(null, null); }
                Assert.True(!File.Exists(Path.Combine(target, "a (2).txt")), "PORTAL-045 a drag released in its own portal copies nothing");
                Assert.True(DragOverEffects(w, a) == DragDropEffects.Copy, "PORTAL-045 files from elsewhere still show the copy cursor");
            });
        }

        private static DragDropEffects DragOverEffects(FenceWindow w, params string[] paths)
        {
            var data = new DataObject(DataFormats.FileDrop, paths);
            var ctor = typeof(DragEventArgs).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single(c => c.GetParameters().Length == 5);
            var args = (DragEventArgs)ctor.Invoke(new object[] { data, DragDropKeyStates.None, DragDropEffects.Copy | DragDropEffects.Move, w, new Point(50, 80) });
            args.RoutedEvent = DragDrop.DragOverEvent;
            w.RaiseEvent(args);
            return args.Effects;
        }

        private static void OpenFilter(FenceWindow w, Action<PortalFilterDialog> script)
        {
            OrgPortalUi.WhenShown(script);
            w.MiPortalFilter.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, w.MiPortalFilter));
            Ui.Pump(200);
            OrgPortalUi.ThrowPending();
        }

        private static Button DialogButton(Window d, string content) =>
            OrgPortalUi.Descendants<Button>(d).First(b => Equals(b.Content, content));

        [Fact]
        public void The_filter_dialog_edits_and_saves_the_filter()
        {
            Ui.Run(() =>
            {
                var folder = Ui.TempFolder();
                Touch(folder, "fresh.pdf");
                Touch(folder, "old.pdf", DateTime.Now.AddDays(-60));
                Touch(folder, "fresh.txt");
                Directory.CreateDirectory(Path.Combine(folder, "Sub"));
                var model = Portal(folder);
                model.PortalFilter = "*.txt";
                model.PortalMaxAgeDays = 7;
                var w = Open(model);
                int changed = 0;
                w.Changed += (_, __) => changed++;
                Assert.True(Names(w).SequenceEqual(new[] { "fresh.txt" }), "PORTAL-052 only matching files, no folders");
                Assert.True(w._ageTimer is { IsEnabled: true } t && t.Interval == TimeSpan.FromMinutes(15),
                            "PORTAL-054 an age limit rechecks every 15 minutes");

                OpenFilter(w, d =>
                {
                    Assert.True(d.Title == "Filter portal", "PORTAL-060 the dialog's title");
                    Assert.True(d.PatternsBox.Text == "*.txt" && d.AgeText.Text == "Last 7 days", "PORTAL-060 it shows the portal's filter");
                    OrgPortalUi.Click(d.AgeButton);
                    var items = OrgPortalUi.WaitForMenu("Any time");
                    Assert.True(items.Select(i => (string)i.Header).SequenceEqual(new[]
                        { "Any time", "Last 24 hours", "Last 7 days", "Last 30 days", "Last 90 days", "Last year" }),
                        "PORTAL-061 the choices in order");
                    Assert.True(items.Single(i => i.IsChecked).Header as string == "Last 7 days", "PORTAL-061 the current one is checked");
                    OrgPortalUi.Click(items.Single(i => (string)i.Header == "Last 30 days"));
                    OrgPortalUi.CloseMenus();
                    Assert.True(d.AgeText.Text == "Last 30 days", "PORTAL-061 picking a choice");
                    d.PatternsBox.Text = "  .pdf  ";
                    OrgPortalUi.Click(DialogButton(d, "Save"));
                });
                Assert.True(model.PortalFilter == ".pdf" && model.PortalMaxAgeDays == 30, "PORTAL-063 saved, the names trimmed");
                Assert.True(changed == 1, "PORTAL-063 and written to config.json");
                Assert.True(Names(w).SequenceEqual(new[] { "fresh.pdf" }), "PORTAL-053 PORTAL-063 applied at once: the 60-day-old PDF is hidden");
                Assert.True(Tip(w) == folder + "\nShowing: *.pdf · Last 30 days", "PORTAL-056 the tooltip: " + Tip(w));

                OpenFilter(w, d =>
                {
                    d.PatternsBox.Text = "something";
                    d.DialogResult = false; // Cancel
                });
                Assert.True(model.PortalFilter == ".pdf" && model.PortalMaxAgeDays == 30 && changed == 1, "PORTAL-063 Cancel changes nothing");

                OpenFilter(w, d =>
                {
                    OrgPortalUi.Click(DialogButton(d, "Show everything"));
                    Assert.True(d.PatternsBox.Text == "" && d.AgeText.Text == "Any time", "PORTAL-062 Show everything empties both");
                    OrgPortalUi.Click(DialogButton(d, "Save"));
                });
                Assert.True(model.PortalFilter == null && model.PortalMaxAgeDays == null, "PORTAL-063 no filter is saved as none");
                Assert.True(Names(w).SequenceEqual(new[] { "Sub", "fresh.pdf", "fresh.txt", "old.pdf" }), "PORTAL-055 everything shows again");
                Assert.True(Tip(w) == folder && w._ageTimer is { IsEnabled: false }, "PORTAL-056 PORTAL-054 no filter in the tooltip, no rechecks");

                model.PortalMaxAgeDays = 0;
                OpenFilter(w, d =>
                {
                    Assert.True(d.AgeText.Text == "Any time", "PORTAL-061 0 days reads Any time");
                    d.PatternsBox.Text = "   ";
                    OrgPortalUi.Click(DialogButton(d, "Save"));
                });
                Assert.True(model.PortalFilter == null && model.PortalMaxAgeDays == null, "PORTAL-063 blank names and 0 days are saved as none");

                model.PortalMaxAgeDays = 14;
                OpenFilter(w, d =>
                {
                    Assert.True(d.AgeText.Text == "Last 14 days", "PORTAL-061 another number of days");
                    d.DialogResult = false;
                });
            });
        }

        [Fact]
        public void A_portal_menu_has_its_own_entries_and_none_for_desktop_items()
        {
            Ui.Run(() =>
            {
                var folder = Ui.TempFolder();
                var file = Touch(folder, "a.txt");
                var portal = Open(Portal(folder));
                var fence = Open(new FenceModel { Name = "Work", ItemPaths = { file }, Left = 500, Top = 100, Width = 300, Height = 200 });

                void OpenMenu(FenceWindow w)
                {
                    var edit = OrgPortalUi.Descendants<Button>(w).First(b => System.Windows.Automation.AutomationProperties.GetName(b) == "Fence menu");
                    OrgPortalUi.Click(edit);
                    Ui.Pump(200);
                    w.FenceMenu.IsOpen = false;
                    Ui.Pump(100);
                }

                OpenMenu(portal);
                Assert.True(portal.MiChangeFolder.Visibility == Visibility.Visible && portal.MiPortalFilter.Visibility == Visibility.Visible,
                            "PORTAL-040 Change folder… and Filter… on a portal");
                Assert.True(portal.MiAddTab.Visibility == Visibility.Collapsed, "PORTAL-070 no Add tab… on a portal");
                Assert.True(portal.ItemsSource.Count == 1 && portal.MiOpenAll.Visibility == Visibility.Collapsed &&
                            portal.MiCloseAll.Visibility == Visibility.Collapsed, "PORTAL-071 no Open all or Close all on a portal");
                OpenMenu(fence);
                Assert.True(fence.MiChangeFolder.Visibility == Visibility.Collapsed && fence.MiPortalFilter.Visibility == Visibility.Collapsed,
                            "PORTAL-040 not on a fence");
                Assert.True(fence.MiOpenAll.Visibility == Visibility.Visible, "PORTAL-071 (a fence with items has Open all)");

                ContextMenu ItemMenu(FenceWindow w)
                {
                    var menu = (ContextMenu)w.FindResource("ItemMenu");
                    menu.RaiseEvent(new RoutedEventArgs(ContextMenu.OpenedEvent, menu));
                    return menu;
                }
                string[] Hidden(ContextMenu m) => m.Items.OfType<MenuItem>().Where(i => i.Visibility != Visibility.Visible).Select(i => (string)i.Header).ToArray();
                Assert.True(Hidden(ItemMenu(portal)).SequenceEqual(new[] { "Move to fence…", "Move to new fence", "Remove from fence" }),
                            "PORTAL-071 a portal tile's menu has no Move to fence…, Move to new fence or Remove from fence: " + string.Join(", ", Hidden(ItemMenu(portal))));
                Assert.True(Hidden(ItemMenu(fence)).Length == 0, "PORTAL-071 (a fence tile's menu has them)");

                portal.ItemsSource[0].IsSelected = true;
                Assert.False(portal.CanRemoveSelected, "PORTAL-071 nothing to remove from a portal");
                var other = Touch(Ui.TempFolder(), "b.txt");
                portal.TakeItems(new[] { other });
                Assert.True(Names(portal).SequenceEqual(new[] { "a.txt" }) && portal.ItemCount == 1, "PORTAL-071 a portal takes no items");
            });
        }

        // ---------- the app in a sandbox ----------

        [Fact]
        public void Home_describes_portals_and_deleting_one_keeps_its_folder()
        {
            var (sandbox, _, data) = OrgPortalUi.NewSandbox();
            var box = Ui.TempFolder();
            File.WriteAllText(Path.Combine(box, "one.txt"), "x");
            var crate = Ui.TempFolder();
            File.WriteAllText(Path.Combine(crate, "a.txt"), "x");
            File.WriteAllText(Path.Combine(crate, "b.txt"), "x");
            OrgPortalUi.WriteConfig(data, new
            {
                Fences = new object[]
                {
                    new { Name = "Box", IsPortal = true, FolderPath = box, Left = 100, Top = 100, Width = 300, Height = 200 },
                    new { Name = "Crate", IsPortal = true, FolderPath = crate, Left = 500, Top = 100, Width = 300, Height = 200 },
                },
                Options = new { CheckForUpdates = false },
            });

            using var app = OrgPortalUi.Start(sandbox);
            try
            {
                var main = OrgPortalUi.WaitForWindow(app.Id, "Pickets");
                OrgPortalUi.WaitForWindow(app.Id, "Box folder portal");
                var text = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text);
                bool Shows(string s) => main.FindAll(TreeScope.Descendants, text).Cast<AutomationElement>().Any(e => e.Current.Name == s);
                Assert.True(SpinUntil(() => Shows($"Folder portal · 1 item · {box}")), "PORTAL-014 one item");
                Assert.True(Shows($"Folder portal · 2 items · {crate}"), "PORTAL-014 two items");

                var deletes = OrgPortalUi.Retry(() =>
                {
                    var all = main.FindAll(TreeScope.Descendants, new AndCondition(
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                        new PropertyCondition(AutomationElement.NameProperty, "Delete fence…"))).Cast<AutomationElement>().ToList();
                    return all.Count == 2 ? all : null;
                });
                ((InvokePattern)deletes[0].GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                var ask = OrgPortalUi.Retry(() => OrgPortalUi.FindMessage(app.Id, "Remove the portal"), 15000);
                var asked = ask.Current.HelpText.Replace("\r\n", "\n");
                var (gone, kept, folder) = asked.Contains("“Box”") ? ("Box", "Crate", box) : ("Crate", "Box", crate);
                Assert.True(ask.Current.Name == "Remove Portal" &&
                            asked == $"Remove the portal “{gone}”?\n\nThis only removes the fence. Your folder is not deleted:\n{folder}",
                            "PORTAL-073 the question: " + asked);
                OrgPortalUi.Click(ask, "OK");
                Assert.True(SpinUntil(() => OrgPortalUi.FindWindow(app.Id, gone + " folder portal") == null), "PORTAL-073 the portal is gone");

                var saved = OrgPortalUi.QuitAndReadConfig(app, data);
                Assert.True(saved.GetProperty("Fences").EnumerateArray().Select(f => f.GetProperty("Name").GetString()).SequenceEqual(new[] { kept }),
                            "PORTAL-073 removed from config.json");
                Assert.True(Directory.GetFiles(folder).Length > 0, "PORTAL-073 the folder and its contents stay");
            }
            finally { OrgPortalUi.Kill(app); }
        }

        private static bool SpinUntil(Func<bool> ok, int ms = 15000)
        {
            var until = DateTime.UtcNow.AddMilliseconds(ms);
            while (DateTime.UtcNow < until)
            {
                try { if (ok()) return true; }
                catch (ElementNotAvailableException) { /* changed under us */ }
                Thread.Sleep(250);
            }
            return false;
        }
    }
}
